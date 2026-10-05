using System.Data.Common;
using MiniORM.Providers;
using MiniORM.Schema;
using Npgsql;

namespace MiniORM.PostgreSQL;

public class PostgreSqlProvider : ISqlProvider
{
    public string Name => "PostgreSQL";
    public string ParameterPrefix => ":";

    public DbConnection CreateConnection(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new ArgumentException("Connection string cannot be empty.", nameof(connectionString));
        }

        return new NpgsqlConnection(connectionString);
    }

    public DbParameter CreateParameter(string name, object? value)
    {
        return new NpgsqlParameter(name, value ?? DBNull.Value);
    }

    public string QuoteIdentifier(string identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier))
        {
            throw new Exceptions.QueryException("SQL identifier cannot be empty.");
        }

        var parts = identifier.Split('.');
        foreach (var part in parts)
        {
            ValidateIdentifier(part);
        }

        return string.Join(".", parts.Select(p => $"\"{p.Trim('"')}\""));
    }

    private static void ValidateIdentifier(string identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier))
        {
            throw new Exceptions.QueryException("SQL identifier part cannot be empty.");
        }

        if (identifier.Contains("\"") || identifier.Contains(";") || identifier.Contains("--"))
        {
            throw new Exceptions.QueryException($"SQL identifier '{identifier}' contains invalid characters.");
        }
    }

    public string GenerateSelect(string table, string columns, string? whereClause = null, string? orderBy = null, int? skip = null, int? take = null)
    {
        var sql = $"SELECT {columns} FROM {QuoteIdentifier(table)}";

        if (!string.IsNullOrWhiteSpace(whereClause))
        {
            sql += $" WHERE {whereClause}";
        }

        if (!string.IsNullOrWhiteSpace(orderBy))
        {
            sql += $" ORDER BY {orderBy}";
        }

        if (take.HasValue)
        {
            sql += skip.HasValue
                ? $" LIMIT {take.Value} OFFSET {skip.Value}"
                : $" LIMIT {take.Value}";
        }
        else if (skip.HasValue)
        {
            sql += $" OFFSET {skip.Value}";
        }

        return sql;
    }

    public string GenerateInsert(string table, IReadOnlyList<string> columns, IReadOnlyList<string> parameterNames)
    {
        var columnList = string.Join(", ", columns.Select(QuoteIdentifier));
        var paramList = string.Join(", ", parameterNames);
        return $"INSERT INTO {QuoteIdentifier(table)} ({columnList}) VALUES ({paramList}) RETURNING {QuoteIdentifier("id")}";
    }

    public string GenerateUpdate(string table, IReadOnlyList<string> columns, IReadOnlyList<string> parameterNames, string keyColumn, string keyParameterName)
    {
        var assignments = columns.Select((col, i) => $"{QuoteIdentifier(col)} = {parameterNames[i]}");
        return $"UPDATE {QuoteIdentifier(table)} SET {string.Join(", ", assignments)} WHERE {QuoteIdentifier(keyColumn)} = {keyParameterName}";
    }

    public string GenerateDelete(string table, string keyColumn, string keyParameterName)
    {
        return $"DELETE FROM {QuoteIdentifier(table)} WHERE {QuoteIdentifier(keyColumn)} = {keyParameterName}";
    }

    public string GenerateCount(string table, string? whereClause = null)
    {
        var sql = $"SELECT COUNT(*) FROM {QuoteIdentifier(table)}";
        if (!string.IsNullOrWhiteSpace(whereClause))
        {
            sql += $" WHERE {whereClause}";
        }
        return sql;
    }

    public string GenerateExists(string table, string whereClause)
    {
        return $"SELECT CASE WHEN EXISTS (SELECT 1 FROM {QuoteIdentifier(table)} WHERE {whereClause}) THEN 1 ELSE 0 END";
    }

    public string GenerateInsertMany(string table, IReadOnlyList<string> columns, IReadOnlyList<IReadOnlyList<string>> parameterNames)
    {
        var columnList = string.Join(", ", columns.Select(QuoteIdentifier));
        var valueLists = parameterNames.Select(row => $"({string.Join(", ", row)})");
        return $"INSERT INTO {QuoteIdentifier(table)} ({columnList}) VALUES {string.Join(", ", valueLists)} RETURNING {QuoteIdentifier("id")}";
    }

    public string GenerateUpdateMany(string table, IReadOnlyList<string> columns, IReadOnlyList<string> parameterNames, string keyColumn, IReadOnlyList<string> keyParameterNames)
    {
        if (keyParameterNames.Count == 0)
        {
            throw new ArgumentException("At least one key is required for a batch update.", nameof(keyParameterNames));
        }

        var assignments = columns.Select((col, i) => $"{QuoteIdentifier(col)} = {parameterNames[i]}");
        var keyFilter = string.Join(", ", keyParameterNames);
        return $"UPDATE {QuoteIdentifier(table)} SET {string.Join(", ", assignments)} WHERE {QuoteIdentifier(keyColumn)} IN ({keyFilter})";
    }

    public string GenerateDeleteMany(string table, string keyColumn, IReadOnlyList<string> keyParameterNames)
    {
        if (keyParameterNames.Count == 0)
        {
            throw new ArgumentException("At least one key is required for a batch delete.", nameof(keyParameterNames));
        }

        var keyFilter = string.Join(", ", keyParameterNames);
        return $"DELETE FROM {QuoteIdentifier(table)} WHERE {QuoteIdentifier(keyColumn)} IN ({keyFilter})";
    }

    public string GenerateCreateTable(string table, IReadOnlyList<ColumnDefinition> columns)
    {
        if (string.IsNullOrWhiteSpace(table))
        {
            throw new ArgumentException("Table name cannot be empty.", nameof(table));
        }

        if (columns is null || columns.Count == 0)
        {
            throw new ArgumentException("At least one column is required to create a table.", nameof(columns));
        }

        var definitions = columns.Select(column =>
        {
            var parts = new List<string>
            {
                QuoteIdentifier(column.Name),
                GetColumnTypeName(column.ClrType)
            };

            if (column.IsAutoGenerated)
            {
                parts.Add("GENERATED BY DEFAULT AS IDENTITY");
            }

            parts.Add(column.IsNullable && !column.IsPrimaryKey ? "NULL" : "NOT NULL");

            if (column.IsPrimaryKey)
            {
                parts.Add("PRIMARY KEY");
            }

            return string.Join(" ", parts);
        });

        var columnList = string.Join(", ", definitions);
        return $"CREATE TABLE {QuoteIdentifier(table)} ({columnList})";
    }

    private static string GetColumnTypeName(Type clrType)
    {
        var type = Nullable.GetUnderlyingType(clrType) ?? clrType;

        if (type.IsEnum) return "INTEGER";
        if (type == typeof(int)) return "INTEGER";
        if (type == typeof(long)) return "BIGINT";
        if (type == typeof(short)) return "SMALLINT";
        if (type == typeof(byte)) return "SMALLINT";
        if (type == typeof(bool)) return "BOOLEAN";
        if (type == typeof(decimal)) return "NUMERIC(18,4)";
        if (type == typeof(double)) return "DOUBLE PRECISION";
        if (type == typeof(float)) return "REAL";
        if (type == typeof(string) || type == typeof(char)) return "VARCHAR(4000)";
        if (type == typeof(Guid)) return "UUID";
        if (type == typeof(DateTime)) return "TIMESTAMP";
        if (type == typeof(DateTimeOffset)) return "TIMESTAMP WITH TIME ZONE";
        if (type == typeof(TimeSpan)) return "INTERVAL";
        if (type == typeof(byte[])) return "BYTEA";

        throw new NotSupportedException($"CLR type '{type.FullName}' has no PostgreSQL column type mapping.");
    }
}
