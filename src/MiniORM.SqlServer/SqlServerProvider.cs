using System.Data.Common;
using Microsoft.Data.SqlClient;
using MiniORM.Providers;
using MiniORM.Schema;
using MiniORM.Sql;

namespace MiniORM.SqlServer;

/// <summary>
/// SQL Server provider for MiniORM.
/// Handles SQL Server-specific syntax such as [identifier] quoting and @parameters.
/// </summary>
public sealed class SqlServerProvider : ISqlProvider
{
    /// <inheritdoc />
    public string Name => "SqlServer";

    /// <inheritdoc />
    public string ParameterPrefix => "@";

    /// <inheritdoc />
    public string QuoteIdentifier(string identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier))
        {
            throw new Exceptions.QueryException("SQL identifier cannot be empty.");
        }

        var parts = identifier.Split('.');
        foreach (var part in parts)
        {
            IdentifierValidator.ValidateSimpleIdentifier(part);
        }

        return string.Join(".", parts.Select(p => $"[{p}]"));
    }

    /// <inheritdoc />
    public DbConnection CreateConnection(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new ArgumentException("Connection string cannot be empty.", nameof(connectionString));
        }

        return new SqlConnection(connectionString);
    }

    /// <inheritdoc />
    public DbParameter CreateParameter(string name, object? value)
    {
        return new SqlParameter(name, value ?? DBNull.Value);
    }

    /// <inheritdoc />
    public string GenerateSelect(
        string table,
        IReadOnlyList<string> columns,
        string? whereClause = null,
        string? orderByClause = null,
        int? skip = null,
        int? take = null)
    {
        var sql = $"SELECT {string.Join(", ", columns.Select(QuoteIdentifier))} FROM {QuoteIdentifier(table)}";

        if (!string.IsNullOrWhiteSpace(whereClause))
        {
            sql += $" WHERE {whereClause}";
        }

        if (!string.IsNullOrWhiteSpace(orderByClause))
        {
            sql += $" ORDER BY {orderByClause}";
        }

        if (skip is not null || take is not null)
        {
            if (string.IsNullOrWhiteSpace(orderByClause))
            {
                sql += " ORDER BY (SELECT NULL)";
            }

            sql += $" OFFSET {skip.GetValueOrDefault()} ROWS";

            if (take is not null)
            {
                sql += $" FETCH NEXT {take.Value} ROWS ONLY";
            }
        }

        return sql;
    }

    /// <inheritdoc />
    public string GenerateInsert(
        string table,
        IReadOnlyList<string> columns,
        IReadOnlyList<string> parameterNames,
        string? identityColumn = null)
    {
        var quotedColumns = string.Join(", ", columns.Select(QuoteIdentifier));
        var parameters = string.Join(", ", parameterNames);
        var sql = $"INSERT INTO {QuoteIdentifier(table)} ({quotedColumns}) VALUES ({parameters})";

        if (!string.IsNullOrWhiteSpace(identityColumn))
        {
            sql += "; SELECT CAST(SCOPE_IDENTITY() AS int)";
        }

        return sql;
    }

    /// <inheritdoc />
    public string GenerateUpdate(
        string table,
        IReadOnlyList<string> columns,
        IReadOnlyList<string> parameterNames,
        string whereClause,
        string keyColumn,
        string keyParameterName)
    {
        var assignments = columns
            .Zip(parameterNames, (column, parameter) => $"{QuoteIdentifier(column)} = {parameter}");

        return $"UPDATE {QuoteIdentifier(table)} SET {string.Join(", ", assignments)} WHERE {QuoteIdentifier(keyColumn)} = {keyParameterName}";
    }

    /// <inheritdoc />
    public string GenerateDelete(string table, string whereClause, string keyColumn, string keyParameterName)
    {
        return $"DELETE FROM {QuoteIdentifier(table)} WHERE {QuoteIdentifier(keyColumn)} = {keyParameterName}";
    }

    /// <inheritdoc />
    public string GenerateInsertMany(
        string table,
        IReadOnlyList<string> columns,
        IReadOnlyList<IReadOnlyList<string>> rowsParameterNames)
    {
        if (columns.Count == 0)
        {
            throw new ArgumentException("At least one column is required for a batch insert.", nameof(columns));
        }

        if (rowsParameterNames.Count == 0)
        {
            throw new ArgumentException("At least one row is required for a batch insert.", nameof(rowsParameterNames));
        }

        var quotedColumns = string.Join(", ", columns.Select(QuoteIdentifier));
        var valueTuples = rowsParameterNames
            .Select(row => $"({string.Join(", ", row)})")
            .ToList();

        return $"INSERT INTO {QuoteIdentifier(table)} ({quotedColumns}) VALUES {string.Join(", ", valueTuples)}";
    }

    /// <inheritdoc />
    public string GenerateUpdateMany(
        string table,
        IReadOnlyList<string> columns,
        IReadOnlyList<IReadOnlyList<string>> rowsParameterNames,
        string keyColumn,
        IReadOnlyList<string> keyParameterNames)
    {
        if (columns.Count == 0)
        {
            throw new ArgumentException("At least one column is required for a batch update.", nameof(columns));
        }

        if (rowsParameterNames.Count == 0)
        {
            throw new ArgumentException("At least one row is required for a batch update.", nameof(rowsParameterNames));
        }

        if (rowsParameterNames.Count != keyParameterNames.Count)
        {
            throw new ArgumentException(
                "Each row must supply exactly one key parameter for a batch update.",
                nameof(keyParameterNames));
        }

        var quotedKeyColumn = QuoteIdentifier(keyColumn);
        var assignments = columns.Select((column, columnIndex) =>
        {
            var cases = rowsParameterNames.Select((row, rowIndex) =>
                $"WHEN {quotedKeyColumn} = {keyParameterNames[rowIndex]} THEN {row[columnIndex]}");

            return $"{QuoteIdentifier(column)} = CASE {string.Join(" ", cases)} ELSE {QuoteIdentifier(column)} END";
        });

        var keyFilter = string.Join(", ", keyParameterNames);

        return $"UPDATE {QuoteIdentifier(table)} SET {string.Join(", ", assignments)} WHERE {quotedKeyColumn} IN ({keyFilter})";
    }

    /// <inheritdoc />
    public string GenerateDeleteMany(string table, string keyColumn, IReadOnlyList<string> keyParameterNames)
    {
        if (keyParameterNames.Count == 0)
        {
            throw new ArgumentException("At least one key is required for a batch delete.", nameof(keyParameterNames));
        }

        var keyFilter = string.Join(", ", keyParameterNames);
        return $"DELETE FROM {QuoteIdentifier(table)} WHERE {QuoteIdentifier(keyColumn)} IN ({keyFilter})";
    }

    /// <inheritdoc />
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
                parts.Add("IDENTITY(1,1)");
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

    /// <summary>
    /// Maps a CLR type to the corresponding SQL Server type name.
    /// </summary>
    /// <param name="clrType">The CLR type to map.</param>
    /// <returns>The SQL Server type name.</returns>
    private static string GetColumnTypeName(Type clrType)
    {
        var type = Nullable.GetUnderlyingType(clrType) ?? clrType;

        if (type.IsEnum)
        {
            return "INT";
        }

        if (type == typeof(int))
        {
            return "INT";
        }

        if (type == typeof(long))
        {
            return "BIGINT";
        }

        if (type == typeof(short))
        {
            return "SMALLINT";
        }

        if (type == typeof(byte))
        {
            return "TINYINT";
        }

        if (type == typeof(bool))
        {
            return "BIT";
        }

        if (type == typeof(decimal))
        {
            return "DECIMAL(18,4)";
        }

        if (type == typeof(double))
        {
            return "FLOAT";
        }

        if (type == typeof(float))
        {
            return "REAL";
        }

        if (type == typeof(string) || type == typeof(char))
        {
            return "NVARCHAR(4000)";
        }

        if (type == typeof(Guid))
        {
            return "UNIQUEIDENTIFIER";
        }

        if (type == typeof(DateTime))
        {
            return "DATETIME2";
        }

        if (type == typeof(DateTimeOffset))
        {
            return "DATETIMEOFFSET";
        }

        if (type == typeof(TimeSpan))
        {
            return "TIME";
        }

        if (type == typeof(byte[]))
        {
            return "VARBINARY(MAX)";
        }

        throw new NotSupportedException(
            $"CLR type '{type.FullName}' has no SQL Server column type mapping. " +
            "Configure the column manually or use a supported type.");
    }

    /// <inheritdoc />
    public string GenerateCount(string table, string? whereClause = null)
    {
        var sql = $"SELECT COUNT(*) FROM {QuoteIdentifier(table)}";

        if (!string.IsNullOrWhiteSpace(whereClause))
        {
            sql += $" WHERE {whereClause}";
        }

        return sql;
    }

    /// <inheritdoc />
    public string GenerateExists(string table, string whereClause)
    {
        return $"SELECT CASE WHEN EXISTS (SELECT 1 FROM {QuoteIdentifier(table)} WHERE {whereClause}) THEN 1 ELSE 0 END";
    }
}
