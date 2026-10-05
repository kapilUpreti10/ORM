using System.Linq.Expressions;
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
    /// Loads entities related to a parent entity through a foreign key relationship.
    /// MiniORM has no navigation properties or lazy loading, so this issues one explicit SELECT
    /// and the SQL is always predictable.
    /// </summary>
    /// <typeparam name="TRelated">The related (dependent) entity type.</typeparam>
    /// <typeparam name="TParent">The parent (principal) entity type.</typeparam>
    /// <param name="parent">The parent entity instance.</param>
    /// <param name="parentKeySelector">Selects the parent's key, e.g. <c>u =&gt; u.Id</c>.</param>
    /// <param name="foreignKeySelector">Selects the related foreign key, e.g. <c>o =&gt; o.UserId</c>.</param>
    /// <returns>The related entities whose foreign key matches the parent key.</returns>
    /// <example>
    /// var orders = db.Related&lt;Order, User&gt;(user, u =&gt; u.Id, o =&gt; o.UserId);
    /// </example>
    IReadOnlyList<TRelated> Related<TRelated, TParent>(
        TParent parent,
        Expression<Func<TParent, object?>> parentKeySelector,
        Expression<Func<TRelated, object?>> foreignKeySelector)
        where TRelated : class
        where TParent : class;

    /// <summary>
    /// Loads entities related to a parent entity through a foreign key relationship (async).
    /// </summary>
    /// <typeparam name="TRelated">The related (dependent) entity type.</typeparam>
    /// <typeparam name="TParent">The parent (principal) entity type.</typeparam>
    /// <param name="parent">The parent entity instance.</param>
    /// <param name="parentKeySelector">Selects the parent's key, e.g. <c>u =&gt; u.Id</c>.</param>
    /// <param name="foreignKeySelector">Selects the related foreign key, e.g. <c>o =&gt; o.UserId</c>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The related entities whose foreign key matches the parent key.</returns>
    Task<IReadOnlyList<TRelated>> RelatedAsync<TRelated, TParent>(
        TParent parent,
        Expression<Func<TParent, object?>> parentKeySelector,
        Expression<Func<TRelated, object?>> foreignKeySelector,
        CancellationToken cancellationToken = default)
        where TRelated : class
        where TParent : class;

    /// <summary>
    /// Loads entities related to a parent entity using foreign key metadata only.
    /// Resolves the relationship from the <c>{Entity}Id</c> naming convention or the
    /// <c>[ForeignKey]</c> attribute, with the parent's primary key as the parent key.
    /// </summary>
    /// <typeparam name="TRelated">The related (dependent) entity type.</typeparam>
    /// <typeparam name="TParent">The parent (principal) entity type.</typeparam>
    /// <param name="parent">The parent entity instance.</param>
    /// <returns>The related entities whose foreign key matches the parent key.</returns>
    /// <exception cref="Exceptions.MappingException">
    /// Thrown when the parent has no resolvable key, or the related entity declares no matching foreign key.
    /// </exception>
    /// <example>
    /// var orders = db.Related&lt;Order, User&gt;(user);
    /// </example>
    IReadOnlyList<TRelated> Related<TRelated, TParent>(TParent parent)
        where TRelated : class
        where TParent : class;

    /// <summary>
    /// Loads entities related to a parent entity using foreign key metadata only (async).
    /// </summary>
    /// <typeparam name="TRelated">The related (dependent) entity type.</typeparam>
    /// <typeparam name="TParent">The parent (principal) entity type.</typeparam>
    /// <param name="parent">The parent entity instance.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The related entities whose foreign key matches the parent key.</returns>
    Task<IReadOnlyList<TRelated>> RelatedAsync<TRelated, TParent>(
        TParent parent,
        CancellationToken cancellationToken = default)
        where TRelated : class
        where TParent : class;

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
    /// Inserts many entities using batched multi-row INSERT statements.
    /// Large collections are automatically split into chunks so a single command never
    /// exceeds the provider's parameter limit.
    /// </summary>
    /// <typeparam name="T">Entity type.</typeparam>
    /// <param name="entities">Entities to insert. Generated keys are not written back.</param>
    /// <returns>Number of entities inserted.</returns>
    int InsertMany<T>(IEnumerable<T> entities) where T : class;

    /// <summary>
    /// Inserts many entities using batched multi-row INSERT statements (async).
    /// </summary>
    /// <typeparam name="T">Entity type.</typeparam>
    /// <param name="entities">Entities to insert. Generated keys are not written back.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Number of entities inserted.</returns>
    Task<int> InsertManyAsync<T>(IEnumerable<T> entities, CancellationToken cancellationToken = default) where T : class;

    /// <summary>
    /// Updates many entities in a single batched UPDATE statement per chunk.
    /// </summary>
    /// <typeparam name="T">Entity type.</typeparam>
    /// <param name="entities">Entities to update, matched by primary key.</param>
    /// <returns>Number of rows affected.</returns>
    int UpdateMany<T>(IEnumerable<T> entities) where T : class;

    /// <summary>
    /// Updates many entities in a single batched UPDATE statement per chunk (async).
    /// </summary>
    /// <typeparam name="T">Entity type.</typeparam>
    /// <param name="entities">Entities to update, matched by primary key.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Number of rows affected.</returns>
    Task<int> UpdateManyAsync<T>(IEnumerable<T> entities, CancellationToken cancellationToken = default) where T : class;

    /// <summary>
    /// Deletes many entities in a single batched DELETE statement per chunk.
    /// </summary>
    /// <typeparam name="T">Entity type.</typeparam>
    /// <param name="entities">Entities to delete, matched by primary key.</param>
    /// <returns>Number of rows deleted.</returns>
    int DeleteMany<T>(IEnumerable<T> entities) where T : class;

    /// <summary>
    /// Deletes many entities in a single batched DELETE statement per chunk (async).
    /// </summary>
    /// <typeparam name="T">Entity type.</typeparam>
    /// <param name="entities">Entities to delete, matched by primary key.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Number of rows deleted.</returns>
    Task<int> DeleteManyAsync<T>(IEnumerable<T> entities, CancellationToken cancellationToken = default) where T : class;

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
    /// Creates database tables for the given entity types using generated DDL.
    /// </summary>
    /// <param name="entityTypes">Entity types whose tables should be created.</param>
    void CreateTables(params Type[] entityTypes);

    /// <summary>
    /// Creates database tables for the given entity types using generated DDL.
    /// </summary>
    /// <param name="entityTypes">Entity types whose tables should be created.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that completes when all tables are created.</returns>
    Task CreateTablesAsync(IReadOnlyList<Type> entityTypes, CancellationToken cancellationToken = default);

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
