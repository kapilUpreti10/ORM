using MiniORM.Exceptions;

namespace MiniORM.Query;

/// <summary>
/// Fluent query builder implementation for entity queries.
/// Implements immutable state chaining.
/// </summary>
/// <typeparam name="T">The entity type.</typeparam>
public class Query<T> : IQuery<T> where T : class
{
    private readonly IDatabase _database;
    private readonly QueryModel _model;
    private readonly IQueryBuilder _queryBuilder;

    /// <summary>
    /// Gets the underlying internal <see cref="QueryModel"/>.
    /// </summary>
    internal QueryModel Model => _model;

    /// <summary>
    /// Gets the associated <see cref="IDatabase"/> instance.
    /// </summary>
    internal IDatabase Database => _database;

    /// <summary>
    /// Initializes a new instance of the <see cref="Query{T}"/> class.
    /// </summary>
    /// <param name="database">The database instance.</param>
    public Query(IDatabase database)
        : this(database, new QueryModel(typeof(T)), new QueryBuilder())
    {
    }

    /// <summary>
    /// Internal constructor for creating new immutable query stages.
    /// </summary>
    internal Query(IDatabase database, QueryModel model, IQueryBuilder? queryBuilder = null)
    {
        _database = database ?? throw new ArgumentNullException(nameof(database));
        _model = model ?? throw new ArgumentNullException(nameof(model));
        _queryBuilder = queryBuilder ?? new QueryBuilder();
    }

    /// <inheritdoc />
    public IQuery<T> Where(string condition, object? parameters = null)
    {
        var updatedModel = _queryBuilder.AddWhere(_model, condition, parameters);
        return new Query<T>(_database, updatedModel, _queryBuilder);
    }

    /// <inheritdoc />
    public IQuery<T> OrderBy(string column)
    {
        var updatedModel = _queryBuilder.AddOrderBy(_model, column);
        return new Query<T>(_database, updatedModel, _queryBuilder);
    }

    /// <inheritdoc />
    public IQuery<T> Skip(int count)
    {
        var updatedModel = _queryBuilder.SetSkip(_model, count);
        return new Query<T>(_database, updatedModel, _queryBuilder);
    }

    /// <inheritdoc />
    public IQuery<T> Take(int count)
    {
        var updatedModel = _queryBuilder.SetTake(_model, count);
        return new Query<T>(_database, updatedModel, _queryBuilder);
    }

    /// <inheritdoc />
    public IQuery<T> Select(params string[] columns)
    {
        var updatedModel = _queryBuilder.SetSelect(_model, columns);
        return new Query<T>(_database, updatedModel, _queryBuilder);
    }

    /// <summary>
    /// Gets the query executor from the underlying database instance.
    /// </summary>
    private QueryExecutor GetExecutor()
    {
        if (_database is not Database db)
        {
            throw new QueryException("Query execution requires a Database instance. Use Database.Query<T>() to create executable queries.");
        }

        return db.Executor;
    }

    /// <inheritdoc />
    public IReadOnlyList<T> List()
    {
        return GetExecutor().ExecuteList<T>(_model);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<T>> ListAsync(CancellationToken cancellationToken = default)
    {
        return GetExecutor().ExecuteListAsync<T>(_model, cancellationToken);
    }

    /// <inheritdoc />
    public T First()
    {
        return GetExecutor().ExecuteFirst<T>(_model);
    }

    /// <inheritdoc />
    public Task<T> FirstAsync(CancellationToken cancellationToken = default)
    {
        return GetExecutor().ExecuteFirstAsync<T>(_model, cancellationToken);
    }

    /// <inheritdoc />
    public T? FirstOrDefault()
    {
        return GetExecutor().ExecuteFirstOrDefault<T>(_model);
    }

    /// <inheritdoc />
    public Task<T?> FirstOrDefaultAsync(CancellationToken cancellationToken = default)
    {
        return GetExecutor().ExecuteFirstOrDefaultAsync<T>(_model, cancellationToken);
    }

    /// <inheritdoc />
    public T Single()
    {
        return GetExecutor().ExecuteSingle<T>(_model);
    }

    /// <inheritdoc />
    public Task<T> SingleAsync(CancellationToken cancellationToken = default)
    {
        return GetExecutor().ExecuteSingleAsync<T>(_model, cancellationToken);
    }

    /// <inheritdoc />
    public T? SingleOrDefault()
    {
        return GetExecutor().ExecuteSingleOrDefault<T>(_model);
    }

    /// <inheritdoc />
    public Task<T?> SingleOrDefaultAsync(CancellationToken cancellationToken = default)
    {
        return GetExecutor().ExecuteSingleOrDefaultAsync<T>(_model, cancellationToken);
    }

    /// <inheritdoc />
    public int Count()
    {
        return GetExecutor().ExecuteCount<T>(_model);
    }

    /// <inheritdoc />
    public Task<int> CountAsync(CancellationToken cancellationToken = default)
    {
        return GetExecutor().ExecuteCountAsync<T>(_model, cancellationToken);
    }

    /// <inheritdoc />
    public bool Exists()
    {
        return GetExecutor().ExecuteExists<T>(_model);
    }

    /// <inheritdoc />
    public Task<bool> ExistsAsync(CancellationToken cancellationToken = default)
    {
        return GetExecutor().ExecuteExistsAsync<T>(_model, cancellationToken);
    }
}
