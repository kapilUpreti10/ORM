using System.Data.Common;
using Microsoft.Data.SqlClient;
using MiniORM.Providers;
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
