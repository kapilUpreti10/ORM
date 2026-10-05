using System.Data.Common;
using MiniORM.Schema;

namespace MiniORM.Providers;

/// <summary>
/// Defines database provider-specific SQL generation and behavior.
/// Implementations handle dialect differences between SQL Server, PostgreSQL, etc.
/// </summary>
public interface ISqlProvider
{
    /// <summary>
    /// Gets the name of the database provider (e.g., "SqlServer", "PostgreSQL").
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Gets the parameter prefix (e.g., "@" for SQL Server, ":" for PostgreSQL).
    /// </summary>
    string ParameterPrefix { get; }

    /// <summary>
    /// Quotes an identifier (table name, column name) for safe use in SQL.
    /// </summary>
    /// <param name="identifier">The identifier to quote.</param>
    /// <returns>The quoted identifier.</returns>
    string QuoteIdentifier(string identifier);

    /// <summary>
    /// Creates a database connection.
    /// </summary>
    /// <param name="connectionString">The connection string.</param>
    /// <returns>A new database connection.</returns>
    DbConnection CreateConnection(string connectionString);

    /// <summary>
    /// Creates a database parameter.
    /// </summary>
    /// <param name="name">The parameter name.</param>
    /// <param name="value">The parameter value.</param>
    /// <returns>A new database parameter.</returns>
    DbParameter CreateParameter(string name, object? value);

    /// <summary>
    /// Generates a SELECT statement.
    /// </summary>
    string GenerateSelect(
        string table,
        IReadOnlyList<string> columns,
        string? whereClause = null,
        string? orderByClause = null,
        int? skip = null,
        int? take = null);

    /// <summary>
    /// Generates an INSERT statement.
    /// </summary>
    string GenerateInsert(
        string table,
        IReadOnlyList<string> columns,
        IReadOnlyList<string> parameterNames,
        string? identityColumn = null);

    /// <summary>
    /// Generates an UPDATE statement.
    /// </summary>
    string GenerateUpdate(
        string table,
        IReadOnlyList<string> columns,
        IReadOnlyList<string> parameterNames,
        string whereClause,
        string keyColumn,
        string keyParameterName);

    /// <summary>
    /// Generates a DELETE statement.
    /// </summary>
    string GenerateDelete(string table, string whereClause, string keyColumn, string keyParameterName);

    /// <summary>
    /// Generates a multi-row INSERT statement.
    /// Each element of <paramref name="rowsParameterNames"/> is the ordered list of parameter
    /// names for one VALUES tuple, so a single round-trip can insert an entire batch.
    /// </summary>
    string GenerateInsertMany(
        string table,
        IReadOnlyList<string> columns,
        IReadOnlyList<IReadOnlyList<string>> rowsParameterNames);

    /// <summary>
    /// Generates a batched UPDATE statement that updates many rows in one round-trip.
    /// Implementations typically use CASE expressions per column plus a key IN list.
    /// </summary>
    /// <param name="table">The target table.</param>
    /// <param name="columns">The columns to update, shared by every row.</param>
    /// <param name="rowsParameterNames">
    /// Per row, the ordered list of parameter names for <paramref name="columns"/>.
    /// </param>
    /// <param name="keyColumn">The primary key column used to match rows.</param>
    /// <param name="keyParameterNames">The key parameter name for each row.</param>
    string GenerateUpdateMany(
        string table,
        IReadOnlyList<string> columns,
        IReadOnlyList<IReadOnlyList<string>> rowsParameterNames,
        string keyColumn,
        IReadOnlyList<string> keyParameterNames);

    /// <summary>
    /// Generates a batched DELETE statement that removes many rows in one round-trip.
    /// </summary>
    string GenerateDeleteMany(string table, string keyColumn, IReadOnlyList<string> keyParameterNames);

    /// <summary>
    /// Generates a CREATE TABLE statement for the given column definitions.
    /// </summary>
    /// <param name="table">The table name (already schema-qualified if applicable).</param>
    /// <param name="columns">The column definitions describing the table shape.</param>
    /// <returns>A CREATE TABLE DDL statement.</returns>
    string GenerateCreateTable(string table, IReadOnlyList<ColumnDefinition> columns);

    /// <summary>
    /// Generates a COUNT query.
    /// </summary>
    string GenerateCount(string table, string? whereClause = null);

    /// <summary>
    /// Generates an EXISTS query.
    /// </summary>
    string GenerateExists(string table, string whereClause);
}
