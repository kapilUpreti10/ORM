using MiniORM.Query;
using MiniORM.Transactions;

namespace MiniORM;

/// <summary>
/// Main entry point for MiniORM operations.
/// Provides simple, immediate database operations without Unit of Work complexity.
/// </summary>
/// <example>
/// using var db = new Database(connectionString);
///
/// // Query
/// var users = db.Query&lt;User&gt;()
///     .Where("Age > @age", new { age = 18 })
///     .List();
///
/// // Insert
/// db.Insert(user);
///
/// // Get by ID
/// var user = db.Get&lt;User&gt;(5);
///
/// // Update
/// db.Update(user);
///
/// // Delete
/// db.Delete&lt;User&gt;(5);
/// </example>
public interface IDatabase : IDisposable, IAsyncDisposable
{
    /// <summary>
    /// Creates a query builder for the specified entity type.
    /// </summary>
    /// <typeparam name="T">Entity type.</typeparam>
    /// <returns>A query builder for building SELECT queries.</returns>
    IQuery<T> Query<T>() where T : class;

    /// <summary>
    /// Gets an entity by its primary key.
    /// </summary>
    /// <typeparam name="T">Entity type.</typeparam>
    /// <param name="id">Primary key value.</param>
    /// <returns>The entity, or null if not found.</returns>
    T? Get<T>(object id) where T : class;

    /// <summary>
    /// Gets an entity by its primary key (async).
    /// </summary>
    /// <typeparam name="T">Entity type.</typeparam>
    /// <param name="id">Primary key value.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The entity, or null if not found.</returns>
    Task<T?> GetAsync<T>(object id, CancellationToken cancellationToken = default) where T : class;

    /// <summary>
    /// Inserts a new entity into the database.
    /// The entity's primary key will be set to the generated identity value.
    /// </summary>
    /// <typeparam name="T">Entity type.</typeparam>
    /// <param name="entity">Entity to insert.</param>
    void Insert<T>(T entity) where T : class;

    /// <summary>
    /// Inserts a new entity into the database (async).
    /// </summary>
    /// <typeparam name="T">Entity type.</typeparam>
    /// <param name="entity">Entity to insert.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task InsertAsync<T>(T entity, CancellationToken cancellationToken = default) where T : class;

    /// <summary>
    /// Updates an existing entity in the database.
    /// </summary>
    /// <typeparam name="T">Entity type.</typeparam>
    /// <param name="entity">Entity to update.</param>
    /// <returns>True if a row was updated, false otherwise.</returns>
    bool Update<T>(T entity) where T : class;

    /// <summary>
    /// Updates an existing entity in the database (async).
    /// </summary>
    /// <typeparam name="T">Entity type.</typeparam>
    /// <param name="entity">Entity to update.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if a row was updated, false otherwise.</returns>
    Task<bool> UpdateAsync<T>(T entity, CancellationToken cancellationToken = default) where T : class;

    /// <summary>
    /// Deletes an entity from the database by its primary key.
    /// </summary>
    /// <typeparam name="T">Entity type.</typeparam>
    /// <param name="id">Primary key value.</param>
    /// <returns>True if a row was deleted, false otherwise.</returns>
    bool Delete<T>(object id) where T : class;

    /// <summary>
    /// Deletes an entity from the database (async).
    /// </summary>
    /// <typeparam name="T">Entity type.</typeparam>
    /// <param name="id">Primary key value.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if a row was deleted, false otherwise.</returns>
    Task<bool> DeleteAsync<T>(object id, CancellationToken cancellationToken = default) where T : class;

    /// <summary>
    /// Deletes an entity from the database.
    /// </summary>
    /// <typeparam name="T">Entity type.</typeparam>
    /// <param name="entity">Entity to delete.</param>
    /// <returns>True if a row was deleted, false otherwise.</returns>
    bool Delete<T>(T entity) where T : class;

    /// <summary>
    /// Deletes an entity from the database (async).
    /// </summary>
    /// <typeparam name="T">Entity type.</typeparam>
    /// <param name="entity">Entity to delete.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if a row was deleted, false otherwise.</returns>
    Task<bool> DeleteAsync<T>(T entity, CancellationToken cancellationToken = default) where T : class;

    /// <summary>
    /// Executes a raw SQL query and materializes results.
    /// </summary>
    /// <typeparam name="T">Entity type.</typeparam>
    /// <param name="sql">SQL query with parameter placeholders.</param>
    /// <param name="parameters">Anonymous object with parameter values.</param>
    /// <returns>List of materialized entities.</returns>
    IReadOnlyList<T> Sql<T>(string sql, object? parameters = null) where T : class;

    /// <summary>
    /// Executes a raw SQL query and materializes results (async).
    /// </summary>
    /// <typeparam name="T">Entity type.</typeparam>
    /// <param name="sql">SQL query with parameter placeholders.</param>
    /// <param name="parameters">Anonymous object with parameter values.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of materialized entities.</returns>
    Task<IReadOnlyList<T>> SqlAsync<T>(string sql, object? parameters = null, CancellationToken cancellationToken = default) where T : class;

    /// <summary>
    /// Executes a raw SQL command (INSERT, UPDATE, DELETE, etc.).
    /// </summary>
    /// <param name="sql">SQL command with parameter placeholders.</param>
    /// <param name="parameters">Anonymous object with parameter values.</param>
    /// <returns>Number of rows affected.</returns>
    int Execute(string sql, object? parameters = null);

    /// <summary>
    /// Executes a raw SQL command (async).
    /// </summary>
    /// <param name="sql">SQL command with parameter placeholders.</param>
    /// <param name="parameters">Anonymous object with parameter values.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Number of rows affected.</returns>
    Task<int> ExecuteAsync(string sql, object? parameters = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes multiple operations within a transaction.
    /// If an exception occurs, the transaction is rolled back.
    /// </summary>
    /// <param name="action">Action to execute within the transaction.</param>
    void Transaction(Action action);

    /// <summary>
    /// Executes multiple operations within a transaction (async).
    /// </summary>
    /// <param name="action">Async action to execute within the transaction.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task TransactionAsync(Func<Task> action, CancellationToken cancellationToken = default);

    /// <summary>
    /// Begins a new transaction scope manually.
    /// </summary>
    /// <returns>A TransactionScope managing the transaction.</returns>
    TransactionScope BeginTransaction();

    /// <summary>
    /// Begins a new transaction scope manually (async).
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A TransactionScope managing the transaction.</returns>
    Task<TransactionScope> BeginTransactionAsync(CancellationToken cancellationToken = default);
}
