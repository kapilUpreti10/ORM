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

    /// <inheritdoc />
    public IReadOnlyList<T> List()
    {
        throw new NotImplementedException("Query execution (List) will be implemented in Phase 7.");
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<T>> ListAsync(CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Query execution (ListAsync) will be implemented in Phase 7.");
    }

    /// <inheritdoc />
    public T First()
    {
        throw new NotImplementedException("Query execution (First) will be implemented in Phase 7.");
    }

    /// <inheritdoc />
    public Task<T> FirstAsync(CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Query execution (FirstAsync) will be implemented in Phase 7.");
    }

    /// <inheritdoc />
    public T? FirstOrDefault()
    {
        throw new NotImplementedException("Query execution (FirstOrDefault) will be implemented in Phase 7.");
    }

    /// <inheritdoc />
    public Task<T?> FirstOrDefaultAsync(CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Query execution (FirstOrDefaultAsync) will be implemented in Phase 7.");
    }

    /// <inheritdoc />
    public T Single()
    {
        throw new NotImplementedException("Query execution (Single) will be implemented in Phase 7.");
    }

    /// <inheritdoc />
    public Task<T> SingleAsync(CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Query execution (SingleAsync) will be implemented in Phase 7.");
    }

    /// <inheritdoc />
    public int Count()
    {
        throw new NotImplementedException("Query execution (Count) will be implemented in Phase 7.");
    }

    /// <inheritdoc />
    public Task<int> CountAsync(CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Query execution (CountAsync) will be implemented in Phase 7.");
    }

    /// <inheritdoc />
    public bool Exists()
    {
        throw new NotImplementedException("Query execution (Exists) will be implemented in Phase 7.");
    }

    /// <inheritdoc />
    public Task<bool> ExistsAsync(CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Query execution (ExistsAsync) will be implemented in Phase 7.");
    }
}
