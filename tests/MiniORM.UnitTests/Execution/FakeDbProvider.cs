using System.Data;
using System.Data.Common;
using MiniORM.Providers;

namespace MiniORM.UnitTests.Execution;

/// <summary>
/// Fake ISqlProvider for in-memory unit testing.
/// </summary>
internal class FakeDbProvider : ISqlProvider
{
    private readonly DataTable _dataTable;

    public FakeDbProvider(DataTable dataTable)
    {
        _dataTable = dataTable;
    }

    public string Name => "InMemory";
    public string ParameterPrefix => "@";

    public virtual string QuoteIdentifier(string identifier) => $"[{identifier}]";

    public virtual DbConnection CreateConnection(string connectionString)
    {
        return new FakeDbConnection(_dataTable);
    }

    public virtual DbParameter CreateParameter(string name, object? value)
    {
        return new FakeDbParameter { ParameterName = name, Value = value ?? DBNull.Value };
    }

    public virtual string GenerateSelect(
        string table,
        IReadOnlyList<string> columns,
        string? whereClause = null,
        string? orderByClause = null,
        int? skip = null,
        int? take = null)
    {
        var sql = $"SELECT {string.Join(", ", columns.Select(QuoteIdentifier))} FROM {QuoteIdentifier(table)}";
        if (!string.IsNullOrWhiteSpace(whereClause))
            sql += $" WHERE {whereClause}";
        if (!string.IsNullOrWhiteSpace(orderByClause))
            sql += $" ORDER BY {orderByClause}";
        if (take.HasValue)
            sql += $" OFFSET {skip.GetValueOrDefault()} ROWS FETCH NEXT {take.Value} ROWS ONLY";
        else if (skip.GetValueOrDefault() > 0)
            sql += $" OFFSET {skip.GetValueOrDefault()} ROWS";
        return sql;
    }

    public virtual string GenerateInsert(string table, IReadOnlyList<string> columns, IReadOnlyList<string> parameterNames, string? identityColumn = null)
    {
        var quotedColumns = string.Join(", ", columns.Select(QuoteIdentifier));
        var parameters = string.Join(", ", parameterNames);
        var sql = $"INSERT INTO {QuoteIdentifier(table)} ({quotedColumns}) VALUES ({parameters})";
        if (!string.IsNullOrWhiteSpace(identityColumn))
            sql += "; SELECT CAST(SCOPE_IDENTITY() AS int)";
        return sql;
    }

    public virtual string GenerateUpdate(string table, IReadOnlyList<string> columns, IReadOnlyList<string> parameterNames, string whereClause, string keyColumn, string keyParameterName)
    {
        var assignments = columns.Zip(parameterNames, (c, p) => $"{QuoteIdentifier(c)} = {p}");
        return $"UPDATE {QuoteIdentifier(table)} SET {string.Join(", ", assignments)} WHERE {QuoteIdentifier(keyColumn)} = {keyParameterName}";
    }

    public virtual string GenerateDelete(string table, string whereClause, string keyColumn, string keyParameterName)
    {
        return $"DELETE FROM {QuoteIdentifier(table)} WHERE {QuoteIdentifier(keyColumn)} = {keyParameterName}";
    }

    public virtual string GenerateInsertMany(string table, IReadOnlyList<string> columns, IReadOnlyList<IReadOnlyList<string>> rowsParameterNames)
    {
        var quotedColumns = string.Join(", ", columns.Select(QuoteIdentifier));
        var valueTuples = rowsParameterNames.Select(row => $"({string.Join(", ", row)})").ToList();
        return $"INSERT INTO {QuoteIdentifier(table)} ({quotedColumns}) VALUES {string.Join(", ", valueTuples)}";
    }

    public virtual string GenerateUpdateMany(string table, IReadOnlyList<string> columns, IReadOnlyList<IReadOnlyList<string>> rowsParameterNames, string keyColumn, IReadOnlyList<string> keyParameterNames)
    {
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

    public virtual string GenerateDeleteMany(string table, string keyColumn, IReadOnlyList<string> keyParameterNames)
    {
        var keyFilter = string.Join(", ", keyParameterNames);
        return $"DELETE FROM {QuoteIdentifier(table)} WHERE {QuoteIdentifier(keyColumn)} IN ({keyFilter})";
    }

    public virtual string GenerateCount(string table, string? whereClause = null)
    {
        var sql = $"SELECT COUNT(*) FROM {QuoteIdentifier(table)}";
        if (!string.IsNullOrWhiteSpace(whereClause))
            sql += $" WHERE {whereClause}";
        return sql;
    }

    public virtual string GenerateExists(string table, string whereClause)
    {
        return $"SELECT CASE WHEN EXISTS (SELECT 1 FROM {QuoteIdentifier(table)} WHERE {whereClause}) THEN 1 ELSE 0 END";
    }
}
