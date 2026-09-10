namespace MiniORM.Query;

/// <summary>
/// Represents a query builder for a specific entity type.
/// This is the primary interface for building SELECT queries.
/// </summary>
/// <typeparam name="T">The entity type.</typeparam>
public interface IQuery<T> where T : class
{
    /// <summary>
    /// Adds a WHERE clause to the query.
    /// </summary>
    /// <param name="condition">SQL-like condition with parameter placeholders (e.g., "Age > @age").</param>
    /// <param name="parameters">Anonymous object containing parameter values.</param>
    /// <returns>A new query with the WHERE clause applied.</returns>
    IQuery<T> Where(string condition, object? parameters = null);

    /// <summary>
    /// Adds an ORDER BY clause to the query.
    /// </summary>
    /// <param name="column">Column name with optional ASC/DESC (e.g., "Name" or "Age DESC").</param>
    /// <returns>A new query with the ORDER BY clause applied.</returns>
    IQuery<T> OrderBy(string column);

    /// <summary>
    /// Skips a specified number of results (for pagination).
    /// </summary>
    /// <param name="count">Number of rows to skip.</param>
    /// <returns>A new query with SKIP applied.</returns>
    IQuery<T> Skip(int count);

    /// <summary>
    /// Limits the number of results returned (for pagination).
    /// </summary>
    /// <param name="count">Maximum number of rows to return.</param>
    /// <returns>A new query with TAKE applied.</returns>
    IQuery<T> Take(int count);

    /// <summary>
    /// Selects specific columns instead of all columns.
    /// </summary>
    /// <param name="columns">Column names to select.</param>
    /// <returns>A new query with column selection applied.</returns>
    IQuery<T> Select(params string[] columns);

    /// <summary>
    /// Executes the query and returns all matching entities.
    /// </summary>
    /// <returns>List of matching entities.</returns>
    IReadOnlyList<T> List();

    /// <summary>
    /// Executes the query and returns all matching entities (async).
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of matching entities.</returns>
    Task<IReadOnlyList<T>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes the query and returns the first matching entity.
    /// Throws if no results are found.
    /// </summary>
    /// <returns>The first matching entity.</returns>
    T First();

    /// <summary>
    /// Executes the query and returns the first matching entity (async).
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The first matching entity.</returns>
    Task<T> FirstAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes the query and returns the first matching entity, or default if none found.
    /// </summary>
    /// <returns>The first matching entity, or null.</returns>
    T? FirstOrDefault();

    /// <summary>
    /// Executes the query and returns the first matching entity, or default if none found (async).
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The first matching entity, or null.</returns>
    Task<T?> FirstOrDefaultAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes the query and returns exactly one matching entity.
    /// Throws if zero or more than one result is found.
    /// </summary>
    /// <returns>The single matching entity.</returns>
    T Single();

    /// <summary>
    /// Executes the query and returns exactly one matching entity (async).
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The single matching entity.</returns>
    Task<T> SingleAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes the query and returns exactly one matching entity, or default if none found.
    /// Throws if more than one result is found.
    /// </summary>
    /// <returns>The single matching entity, or null.</returns>
    T? SingleOrDefault();

    /// <summary>
    /// Executes the query and returns exactly one matching entity, or default if none found (async).
    /// Throws if more than one result is found.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The single matching entity, or null.</returns>
    Task<T?> SingleOrDefaultAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes the query and returns the count of matching rows.
    /// </summary>
    /// <returns>Number of matching rows.</returns>
    int Count();

    /// <summary>
    /// Executes the query and returns the count of matching rows (async).
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Number of matching rows.</returns>
    Task<int> CountAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if any matching rows exist.
    /// </summary>
    /// <returns>True if at least one matching row exists.</returns>
    bool Exists();

    /// <summary>
    /// Checks if any matching rows exist (async).
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if at least one matching row exists.</returns>
    Task<bool> ExistsAsync(CancellationToken cancellationToken = default);
}
