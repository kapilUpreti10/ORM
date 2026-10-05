using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Linq.Expressions;
using MiniORM.Exceptions;
using MiniORM.Logging;
using MiniORM.Materialization;
using MiniORM.Batch;
using MiniORM.Metadata;
using MiniORM.Providers;
using MiniORM.Query;
using MiniORM.Relationships;
using MiniORM.Schema;
using MiniORM.Sql;
using MiniORM.Transactions;

namespace MiniORM;

/// <summary>
/// Main entry point for MiniORM operations.
/// Manages database connections, execution state, and CRUD query routing.
/// </summary>
public class Database : IDatabase
{
    private readonly string? _connectionString;
    private DbConnection? _connection;
    private DbTransaction? _currentTransaction;
    private readonly bool _ownsConnection;
    private bool _disposed;
    private QueryExecutor? _executor;

    /// <summary>
    /// Gets the SQL provider dialect associated with this database instance.
    /// </summary>
    public ISqlProvider Provider { get; }

    /// <summary>
    /// Gets the logger instance.
    /// </summary>
    public ILogger Logger { get; }

    /// <summary>
    /// Gets the active transaction associated with this database instance, if any.
    /// </summary>
    public DbTransaction? CurrentTransaction => _currentTransaction;

    /// <summary>
    /// Gets the query executor responsible for running queries against the database.
    /// </summary>
    internal QueryExecutor Executor => _executor ??= new QueryExecutor(this);

    /// <summary>
    /// Initializes a new instance of the <see cref="Database"/> class with a connection string and provider.
    /// </summary>
    /// <param name="connectionString">Database connection string.</param>
    /// <param name="provider">Database SQL provider implementation.</param>
    /// <param name="logger">Optional logger instance.</param>
    public Database(string connectionString, ISqlProvider provider, ILogger? logger = null)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new ArgumentException("Connection string cannot be empty.", nameof(connectionString));
        }

        _connectionString = connectionString;
        Provider = provider ?? throw new ArgumentNullException(nameof(provider));
        Logger = logger ?? new ConsoleLogger();
        _ownsConnection = true;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Database"/> class with an existing connection.
    /// </summary>
    /// <param name="connection">Existing database connection.</param>
    /// <param name="provider">Database SQL provider implementation.</param>
    /// <param name="logger">Optional logger instance.</param>
    public Database(DbConnection connection, ISqlProvider provider, ILogger? logger = null)
    {
        _connection = connection ?? throw new ArgumentNullException(nameof(connection));
        Provider = provider ?? throw new ArgumentNullException(nameof(provider));
        Logger = logger ?? new ConsoleLogger();
        _ownsConnection = false;
    }

    /// <summary>
    /// Gets an open database connection managed by this instance.
    /// </summary>
    /// <returns>An open DbConnection instance.</returns>
    public DbConnection GetOpenConnection()
    {
        EnsureNotDisposed();

        if (_connection is null)
        {
            _connection = Provider.CreateConnection(_connectionString!);
        }

        if (_connection.State != ConnectionState.Open)
        {
            _connection.Open();
            Logger.Log(new LogEntry("Database connection opened."));
        }

        return _connection;
    }

    /// <summary>
    /// Gets an open database connection managed by this instance (async).
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>An open DbConnection instance.</returns>
    public async Task<DbConnection> GetOpenConnectionAsync(CancellationToken cancellationToken = default)
    {
        EnsureNotDisposed();

        if (_connection is null)
        {
            _connection = Provider.CreateConnection(_connectionString!);
        }

        if (_connection.State != ConnectionState.Open)
        {
            await _connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            Logger.Log(new LogEntry("Database connection opened asynchronously."));
        }

        return _connection;
    }

    /// <inheritdoc />
    public virtual IQuery<T> Query<T>() where T : class
    {
        EnsureNotDisposed();
        return new Query<T>(this);
    }

    /// <inheritdoc />
    public virtual T? Get<T>(object id) where T : class
    {
        EnsureNotDisposed();
        if (id is null)
        {
            throw new ArgumentNullException(nameof(id));
        }

        var metadata = MetadataCache.Get<T>();
        EnsureKeyDefined(metadata);

        var sql = Provider.GenerateSelect(
            GetQualifiedTableName(metadata),
            metadata.GetColumnNames().ToList(),
            BuildKeyWhereClause(metadata));

        var parameters = new[]
        {
            ParameterBuilder.CreateParameter(Provider, metadata.KeyProperty!.PropertyName, id)
        };

        var stopwatch = Stopwatch.StartNew();
        try
        {
            using var command = CreateCrudCommand(parameters);
            command.CommandText = sql;

            using var reader = command.ExecuteReader();
            var results = MaterializerCache.Get<T>().MaterializeAll(reader, metadata);
            stopwatch.Stop();

            Logger.Log(new LogEntry(
                $"Fetched entity of type '{typeof(T).Name}' by key from table '{metadata.TableName}'.",
                sql,
                ExtractParameterValues(parameters),
                stopwatch.ElapsedMilliseconds));

            return results.Count > 0 ? results[0] : default;
        }
        catch (Exception ex) when (ex is not OrmException)
        {
            stopwatch.Stop();
            Logger.Log(new LogEntry(
                $"Get by key failed: {ex.Message}",
                sql,
                ExtractParameterValues(parameters),
                stopwatch.ElapsedMilliseconds));

            throw new DatabaseException(
                $"Failed to load entity of type '{typeof(T).Name}' from table '{metadata.TableName}'. Key value: '{id}'.",
                sql,
                ex);
        }
    }

    /// <inheritdoc />
    public virtual async Task<T?> GetAsync<T>(object id, CancellationToken cancellationToken = default) where T : class
    {
        EnsureNotDisposed();
        if (id is null)
        {
            throw new ArgumentNullException(nameof(id));
        }

        var metadata = MetadataCache.Get<T>();
        EnsureKeyDefined(metadata);

        var sql = Provider.GenerateSelect(
            GetQualifiedTableName(metadata),
            metadata.GetColumnNames().ToList(),
            BuildKeyWhereClause(metadata));

        var parameters = new[]
        {
            ParameterBuilder.CreateParameter(Provider, metadata.KeyProperty!.PropertyName, id)
        };

        var stopwatch = Stopwatch.StartNew();
        try
        {
            using var command = await CreateCrudCommandAsync(parameters, cancellationToken).ConfigureAwait(false);
            command.CommandText = sql;

            using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            var results = await MaterializerCache.Get<T>().MaterializeAllAsync(reader, metadata, cancellationToken).ConfigureAwait(false);
            stopwatch.Stop();

            Logger.Log(new LogEntry(
                $"Fetched entity of type '{typeof(T).Name}' by key from table '{metadata.TableName}' asynchronously.",
                sql,
                ExtractParameterValues(parameters),
                stopwatch.ElapsedMilliseconds));

            return results.Count > 0 ? results[0] : default;
        }
        catch (Exception ex) when (ex is not (OrmException or OperationCanceledException))
        {
            stopwatch.Stop();
            Logger.Log(new LogEntry(
                $"Async get by key failed: {ex.Message}",
                sql,
                ExtractParameterValues(parameters),
                stopwatch.ElapsedMilliseconds));

            throw new DatabaseException(
                $"Failed to load entity of type '{typeof(T).Name}' from table '{metadata.TableName}'. Key value: '{id}'.",
                sql,
                ex);
        }
    }

    /// <inheritdoc />
    public virtual IReadOnlyList<TRelated> Related<TRelated, TParent>(
        TParent parent,
        Expression<Func<TParent, object?>> parentKeySelector,
        Expression<Func<TRelated, object?>> foreignKeySelector)
        where TRelated : class
        where TParent : class
    {
        EnsureNotDisposed();
        if (parent is null)
        {
            throw new ArgumentNullException(nameof(parent));
        }

        var parentKeyValue = RelationshipLoader.GetParentKeyValue(parentKeySelector, parent);
        var relatedMetadata = MetadataCache.Get<TRelated>();
        var foreignKeyColumn = RelationshipLoader.ResolveForeignKeyColumn(foreignKeySelector, relatedMetadata);

        return RelationshipLoader.Execute<TRelated>(
            Provider, Query<TRelated>(), relatedMetadata, foreignKeyColumn, parentKeyValue);
    }

    /// <inheritdoc />
    public virtual async Task<IReadOnlyList<TRelated>> RelatedAsync<TRelated, TParent>(
        TParent parent,
        Expression<Func<TParent, object?>> parentKeySelector,
        Expression<Func<TRelated, object?>> foreignKeySelector,
        CancellationToken cancellationToken = default)
        where TRelated : class
        where TParent : class
    {
        EnsureNotDisposed();
        if (parent is null)
        {
            throw new ArgumentNullException(nameof(parent));
        }

        var parentKeyValue = RelationshipLoader.GetParentKeyValue(parentKeySelector, parent);
        var relatedMetadata = MetadataCache.Get<TRelated>();
        var foreignKeyColumn = RelationshipLoader.ResolveForeignKeyColumn(foreignKeySelector, relatedMetadata);

        return await RelationshipLoader.ExecuteAsync<TRelated>(
                Provider, Query<TRelated>(), relatedMetadata, foreignKeyColumn, parentKeyValue, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public virtual IReadOnlyList<TRelated> Related<TRelated, TParent>(TParent parent)
        where TRelated : class
        where TParent : class
    {
        EnsureNotDisposed();
        if (parent is null)
        {
            throw new ArgumentNullException(nameof(parent));
        }

        var relatedMetadata = MetadataCache.Get<TRelated>();
        var foreignKey = RelationshipLoader.ResolveForeignKey(relatedMetadata, typeof(TParent));
        var parentKeyValue = ReadParentKey<TParent>(parent);

        return RelationshipLoader.Execute<TRelated>(
            Provider, Query<TRelated>(), relatedMetadata, foreignKey.ForeignKeyProperty.ColumnName, parentKeyValue);
    }

    /// <inheritdoc />
    public virtual async Task<IReadOnlyList<TRelated>> RelatedAsync<TRelated, TParent>(
        TParent parent,
        CancellationToken cancellationToken = default)
        where TRelated : class
        where TParent : class
    {
        EnsureNotDisposed();
        if (parent is null)
        {
            throw new ArgumentNullException(nameof(parent));
        }

        var relatedMetadata = MetadataCache.Get<TRelated>();
        var foreignKey = RelationshipLoader.ResolveForeignKey(relatedMetadata, typeof(TParent));
        var parentKeyValue = ReadParentKey<TParent>(parent);

        return await RelationshipLoader.ExecuteAsync<TRelated>(
                Provider,
                Query<TRelated>(),
                relatedMetadata,
                foreignKey.ForeignKeyProperty.ColumnName,
                parentKeyValue,
                cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public virtual void Insert<T>(T entity) where T : class
    {
        EnsureNotDisposed();
        if (entity is null)
        {
            throw new ArgumentNullException(nameof(entity));
        }

        var metadata = MetadataCache.Get<T>();
        var insertableProperties = metadata.Properties.Where(p => !p.IsAutoGenerated).ToList();

        if (insertableProperties.Count == 0)
        {
            throw new MappingException($"Entity '{typeof(T).Name}' has no properties available for insertion.");
        }

        var parameterNames = insertableProperties
            .Select(p => ParameterBuilder.FormatParameterName(Provider, p.PropertyName))
            .ToList();
        var parameters = insertableProperties
            .Select(p => ParameterBuilder.CreateParameter(Provider, p.PropertyName, p.GetValue(entity)))
            .ToList();

        var identityColumn = metadata.KeyProperty is { IsAutoGenerated: true }
            ? metadata.KeyProperty.ColumnName
            : null;

        var sql = Provider.GenerateInsert(
            GetQualifiedTableName(metadata),
            insertableProperties.Select(p => p.ColumnName).ToList(),
            parameterNames,
            identityColumn);

        var stopwatch = Stopwatch.StartNew();
        try
        {
            using var command = CreateCrudCommand(parameters);
            command.CommandText = sql;

            var identityValue = command.ExecuteScalar();
            stopwatch.Stop();

            Logger.Log(new LogEntry(
                $"Inserted entity of type '{typeof(T).Name}' into table '{metadata.TableName}'.",
                sql,
                ExtractParameterValues(parameters),
                stopwatch.ElapsedMilliseconds));

            if (identityValue is not null && identityValue != DBNull.Value && metadata.KeyProperty is not null)
            {
                var converted = ValueConverter.ConvertValue(identityValue, metadata.KeyProperty.PropertyType);
                metadata.KeyProperty.SetValue(entity, converted);
            }
        }
        catch (Exception ex) when (ex is not OrmException)
        {
            stopwatch.Stop();
            Logger.Log(new LogEntry(
                $"Insert failed: {ex.Message}",
                sql,
                ExtractParameterValues(parameters),
                stopwatch.ElapsedMilliseconds));

            throw new DatabaseException(
                $"Failed to insert entity of type '{typeof(T).Name}' into table '{metadata.TableName}'.",
                sql,
                ex);
        }
    }

    /// <inheritdoc />
    public virtual async Task InsertAsync<T>(T entity, CancellationToken cancellationToken = default) where T : class
    {
        EnsureNotDisposed();
        if (entity is null)
        {
            throw new ArgumentNullException(nameof(entity));
        }

        var metadata = MetadataCache.Get<T>();
        var insertableProperties = metadata.Properties.Where(p => !p.IsAutoGenerated).ToList();

        if (insertableProperties.Count == 0)
        {
            throw new MappingException($"Entity '{typeof(T).Name}' has no properties available for insertion.");
        }

        var parameterNames = insertableProperties
            .Select(p => ParameterBuilder.FormatParameterName(Provider, p.PropertyName))
            .ToList();
        var parameters = insertableProperties
            .Select(p => ParameterBuilder.CreateParameter(Provider, p.PropertyName, p.GetValue(entity)))
            .ToList();

        var identityColumn = metadata.KeyProperty is { IsAutoGenerated: true }
            ? metadata.KeyProperty.ColumnName
            : null;

        var sql = Provider.GenerateInsert(
            GetQualifiedTableName(metadata),
            insertableProperties.Select(p => p.ColumnName).ToList(),
            parameterNames,
            identityColumn);

        var stopwatch = Stopwatch.StartNew();
        try
        {
            using var command = await CreateCrudCommandAsync(parameters, cancellationToken).ConfigureAwait(false);
            command.CommandText = sql;

            var identityValue = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            stopwatch.Stop();

            Logger.Log(new LogEntry(
                $"Inserted entity of type '{typeof(T).Name}' into table '{metadata.TableName}' asynchronously.",
                sql,
                ExtractParameterValues(parameters),
                stopwatch.ElapsedMilliseconds));

            if (identityValue is not null && identityValue != DBNull.Value && metadata.KeyProperty is not null)
            {
                var converted = ValueConverter.ConvertValue(identityValue, metadata.KeyProperty.PropertyType);
                metadata.KeyProperty.SetValue(entity, converted);
            }
        }
        catch (Exception ex) when (ex is not (OrmException or OperationCanceledException))
        {
            stopwatch.Stop();
            Logger.Log(new LogEntry(
                $"Async insert failed: {ex.Message}",
                sql,
                ExtractParameterValues(parameters),
                stopwatch.ElapsedMilliseconds));

            throw new DatabaseException(
                $"Failed to insert entity of type '{typeof(T).Name}' into table '{metadata.TableName}'.",
                sql,
                ex);
        }
    }

    /// <inheritdoc />
    public virtual bool Update<T>(T entity) where T : class
    {
        EnsureNotDisposed();
        if (entity is null)
        {
            throw new ArgumentNullException(nameof(entity));
        }

        var metadata = MetadataCache.Get<T>();
        EnsureKeyDefined(metadata);

        if (metadata.NonKeyProperties.Count == 0)
        {
            throw new MappingException($"Entity '{typeof(T).Name}' has no non-key properties available for update.");
        }

        var setColumns = metadata.NonKeyProperties.Select(p => p.ColumnName).ToList();
        var parameterNames = metadata.NonKeyProperties
            .Select(p => ParameterBuilder.FormatParameterName(Provider, p.PropertyName))
            .ToList();
        var keyParameterName = ParameterBuilder.FormatParameterName(Provider, metadata.KeyProperty!.PropertyName);

        var sql = Provider.GenerateUpdate(
            GetQualifiedTableName(metadata),
            setColumns,
            parameterNames,
            BuildKeyWhereClause(metadata),
            metadata.KeyProperty.ColumnName,
            keyParameterName);

        var parameters = new List<DbParameter>(metadata.NonKeyProperties.Count + 1);
        parameters.AddRange(metadata.NonKeyProperties
            .Select(p => ParameterBuilder.CreateParameter(Provider, p.PropertyName, p.GetValue(entity))));
        parameters.Add(ParameterBuilder.CreateParameter(
            Provider,
            metadata.KeyProperty.PropertyName,
            metadata.KeyProperty.GetValue(entity)));

        var stopwatch = Stopwatch.StartNew();
        try
        {
            using var command = CreateCrudCommand(parameters);
            command.CommandText = sql;

            var affectedRows = command.ExecuteNonQuery();
            stopwatch.Stop();

            Logger.Log(new LogEntry(
                $"Updated entity of type '{typeof(T).Name}' in table '{metadata.TableName}'. Affected rows: {affectedRows}.",
                sql,
                ExtractParameterValues(parameters),
                stopwatch.ElapsedMilliseconds));

            return affectedRows > 0;
        }
        catch (Exception ex) when (ex is not OrmException)
        {
            stopwatch.Stop();
            Logger.Log(new LogEntry(
                $"Update failed: {ex.Message}",
                sql,
                ExtractParameterValues(parameters),
                stopwatch.ElapsedMilliseconds));

            throw new DatabaseException(
                $"Failed to update entity of type '{typeof(T).Name}' in table '{metadata.TableName}'. Key value: '{metadata.KeyProperty.GetValue(entity)}'.",
                sql,
                ex);
        }
    }

    /// <inheritdoc />
    public virtual async Task<bool> UpdateAsync<T>(T entity, CancellationToken cancellationToken = default) where T : class
    {
        EnsureNotDisposed();
        if (entity is null)
        {
            throw new ArgumentNullException(nameof(entity));
        }

        var metadata = MetadataCache.Get<T>();
        EnsureKeyDefined(metadata);

        if (metadata.NonKeyProperties.Count == 0)
        {
            throw new MappingException($"Entity '{typeof(T).Name}' has no non-key properties available for update.");
        }

        var setColumns = metadata.NonKeyProperties.Select(p => p.ColumnName).ToList();
        var parameterNames = metadata.NonKeyProperties
            .Select(p => ParameterBuilder.FormatParameterName(Provider, p.PropertyName))
            .ToList();
        var keyParameterName = ParameterBuilder.FormatParameterName(Provider, metadata.KeyProperty!.PropertyName);

        var sql = Provider.GenerateUpdate(
            GetQualifiedTableName(metadata),
            setColumns,
            parameterNames,
            BuildKeyWhereClause(metadata),
            metadata.KeyProperty.ColumnName,
            keyParameterName);

        var parameters = new List<DbParameter>(metadata.NonKeyProperties.Count + 1);
        parameters.AddRange(metadata.NonKeyProperties
            .Select(p => ParameterBuilder.CreateParameter(Provider, p.PropertyName, p.GetValue(entity))));
        parameters.Add(ParameterBuilder.CreateParameter(
            Provider,
            metadata.KeyProperty.PropertyName,
            metadata.KeyProperty.GetValue(entity)));

        var stopwatch = Stopwatch.StartNew();
        try
        {
            using var command = await CreateCrudCommandAsync(parameters, cancellationToken).ConfigureAwait(false);
            command.CommandText = sql;

            var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            stopwatch.Stop();

            Logger.Log(new LogEntry(
                $"Updated entity of type '{typeof(T).Name}' in table '{metadata.TableName}' asynchronously. Affected rows: {affectedRows}.",
                sql,
                ExtractParameterValues(parameters),
                stopwatch.ElapsedMilliseconds));

            return affectedRows > 0;
        }
        catch (Exception ex) when (ex is not (OrmException or OperationCanceledException))
        {
            stopwatch.Stop();
            Logger.Log(new LogEntry(
                $"Async update failed: {ex.Message}",
                sql,
                ExtractParameterValues(parameters),
                stopwatch.ElapsedMilliseconds));

            throw new DatabaseException(
                $"Failed to update entity of type '{typeof(T).Name}' in table '{metadata.TableName}'. Key value: '{metadata.KeyProperty.GetValue(entity)}'.",
                sql,
                ex);
        }
    }

    /// <inheritdoc />
    public virtual bool Delete<T>(object id) where T : class
    {
        EnsureNotDisposed();
        if (id is null)
        {
            throw new ArgumentNullException(nameof(id));
        }

        var metadata = MetadataCache.Get<T>();
        EnsureKeyDefined(metadata);

        var (sql, parameters) = BuildDelete(metadata, id);
        return ExecuteDeleteResult(sql, parameters, metadata.TableName, typeof(T).Name);
    }

    /// <inheritdoc />
    public virtual Task<bool> DeleteAsync<T>(object id, CancellationToken cancellationToken = default) where T : class
    {
        EnsureNotDisposed();
        if (id is null)
        {
            throw new ArgumentNullException(nameof(id));
        }

        var metadata = MetadataCache.Get<T>();
        EnsureKeyDefined(metadata);

        var (sql, parameters) = BuildDelete(metadata, id);
        return ExecuteDeleteResultAsync(sql, parameters, metadata.TableName, typeof(T).Name, cancellationToken);
    }

    /// <inheritdoc />
    public virtual bool Delete<T>(T entity) where T : class
    {
        EnsureNotDisposed();
        if (entity is null)
        {
            throw new ArgumentNullException(nameof(entity));
        }

        var metadata = MetadataCache.Get<T>();
        EnsureKeyDefined(metadata);

        var keyValue = metadata.KeyProperty!.GetValue(entity);
        if (keyValue is null || keyValue is DBNull)
        {
            throw new InvalidOperationException(
                $"Cannot delete entity of type '{typeof(T).Name}' because its primary key value is null. Save the entity first.");
        }

        var (sql, parameters) = BuildDelete(metadata, keyValue);
        return ExecuteDeleteResult(sql, parameters, metadata.TableName, typeof(T).Name);
    }

    /// <inheritdoc />
    public virtual Task<bool> DeleteAsync<T>(T entity, CancellationToken cancellationToken = default) where T : class
    {
        EnsureNotDisposed();
        if (entity is null)
        {
            throw new ArgumentNullException(nameof(entity));
        }

        var metadata = MetadataCache.Get<T>();
        EnsureKeyDefined(metadata);

        var keyValue = metadata.KeyProperty!.GetValue(entity);
        if (keyValue is null || keyValue is DBNull)
        {
            throw new InvalidOperationException(
                $"Cannot delete entity of type '{typeof(T).Name}' because its primary key value is null. Save the entity first.");
        }

        var (sql, parameters) = BuildDelete(metadata, keyValue);
        return ExecuteDeleteResultAsync(sql, parameters, metadata.TableName, typeof(T).Name, cancellationToken);
    }

    /// <inheritdoc />
    public virtual int InsertMany<T>(IEnumerable<T> entities) where T : class
    {
        EnsureNotDisposed();
        if (entities is null)
        {
            throw new ArgumentNullException(nameof(entities));
        }

        var materialised = MaterializeBatchInput(entities);
        if (materialised.Count == 0)
        {
            return 0;
        }

        var metadata = MetadataCache.Get<T>();
        var tableName = GetQualifiedTableName(metadata);
        var chunkSize = BatchCommandBuilder.GetChunkSize(
            metadata.Properties.Count(p => !p.IsAutoGenerated));

        var stopwatch = Stopwatch.StartNew();
        var totalAffected = 0;
        var allParameters = new List<DbParameter>();
        var statements = new List<string>();

        try
        {
            for (var offset = 0; offset < materialised.Count; offset += chunkSize)
            {
                var chunk = materialised.GetRange(offset, Math.Min(chunkSize, materialised.Count - offset));
                var batch = BatchCommandBuilder.BuildInsertMany(Provider, metadata, tableName, chunk);

                using var command = CreateCrudCommand(batch.Parameters);
                command.CommandText = batch.Sql;
                totalAffected += command.ExecuteNonQuery();

                statements.Add(batch.Sql);
                allParameters.AddRange(batch.Parameters);
            }

            stopwatch.Stop();

            Logger.Log(new LogEntry(
                $"Inserted {totalAffected} entit{(totalAffected == 1 ? "y" : "ies")} of type '{typeof(T).Name}' into table '{metadata.TableName}' in {statements.Count} batch(es).",
                string.Join("; ", statements),
                ExtractParameterValues(allParameters),
                stopwatch.ElapsedMilliseconds));

            return totalAffected;
        }
        catch (Exception ex) when (ex is not OrmException)
        {
            stopwatch.Stop();
            Logger.Log(new LogEntry(
                $"Batch insert failed: {ex.Message}",
                string.Join("; ", statements),
                ExtractParameterValues(allParameters),
                stopwatch.ElapsedMilliseconds));

            throw new DatabaseException(
                $"Failed to batch insert entities of type '{typeof(T).Name}' into table '{metadata.TableName}'.",
                string.Join("; ", statements),
                ex);
        }
    }

    /// <inheritdoc />
    public virtual async Task<int> InsertManyAsync<T>(
        IEnumerable<T> entities,
        CancellationToken cancellationToken = default) where T : class
    {
        EnsureNotDisposed();
        if (entities is null)
        {
            throw new ArgumentNullException(nameof(entities));
        }

        var materialised = MaterializeBatchInput(entities);
        if (materialised.Count == 0)
        {
            return 0;
        }

        var metadata = MetadataCache.Get<T>();
        var tableName = GetQualifiedTableName(metadata);
        var chunkSize = BatchCommandBuilder.GetChunkSize(
            metadata.Properties.Count(p => !p.IsAutoGenerated));

        var stopwatch = Stopwatch.StartNew();
        var totalAffected = 0;
        var allParameters = new List<DbParameter>();
        var statements = new List<string>();

        try
        {
            for (var offset = 0; offset < materialised.Count; offset += chunkSize)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var chunk = materialised.GetRange(offset, Math.Min(chunkSize, materialised.Count - offset));
                var batch = BatchCommandBuilder.BuildInsertMany(Provider, metadata, tableName, chunk);

                using var command = await CreateCrudCommandAsync(batch.Parameters, cancellationToken).ConfigureAwait(false);
                command.CommandText = batch.Sql;
                totalAffected += await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

                statements.Add(batch.Sql);
                allParameters.AddRange(batch.Parameters);
            }

            stopwatch.Stop();

            Logger.Log(new LogEntry(
                $"Inserted {totalAffected} entit{(totalAffected == 1 ? "y" : "ies")} of type '{typeof(T).Name}' into table '{metadata.TableName}' asynchronously in {statements.Count} batch(es).",
                string.Join("; ", statements),
                ExtractParameterValues(allParameters),
                stopwatch.ElapsedMilliseconds));

            return totalAffected;
        }
        catch (Exception ex) when (ex is not (OrmException or OperationCanceledException))
        {
            stopwatch.Stop();
            Logger.Log(new LogEntry(
                $"Async batch insert failed: {ex.Message}",
                string.Join("; ", statements),
                ExtractParameterValues(allParameters),
                stopwatch.ElapsedMilliseconds));

            throw new DatabaseException(
                $"Failed to batch insert entities of type '{typeof(T).Name}' into table '{metadata.TableName}' asynchronously.",
                string.Join("; ", statements),
                ex);
        }
    }

    /// <inheritdoc />
    public virtual int UpdateMany<T>(IEnumerable<T> entities) where T : class
    {
        EnsureNotDisposed();
        if (entities is null)
        {
            throw new ArgumentNullException(nameof(entities));
        }

        var materialised = MaterializeBatchInput(entities);
        if (materialised.Count == 0)
        {
            return 0;
        }

        var metadata = MetadataCache.Get<T>();
        var tableName = GetQualifiedTableName(metadata);
        var chunkSize = BatchCommandBuilder.GetChunkSize(metadata.NonKeyProperties.Count + 1);

        var stopwatch = Stopwatch.StartNew();
        var totalAffected = 0;
        var allParameters = new List<DbParameter>();
        var statements = new List<string>();

        try
        {
            for (var offset = 0; offset < materialised.Count; offset += chunkSize)
            {
                var chunk = materialised.GetRange(offset, Math.Min(chunkSize, materialised.Count - offset));
                var batch = BatchCommandBuilder.BuildUpdateMany(Provider, metadata, tableName, chunk);

                using var command = CreateCrudCommand(batch.Parameters);
                command.CommandText = batch.Sql;
                totalAffected += command.ExecuteNonQuery();

                statements.Add(batch.Sql);
                allParameters.AddRange(batch.Parameters);
            }

            stopwatch.Stop();

            Logger.Log(new LogEntry(
                $"Updated {totalAffected} row(s) of type '{typeof(T).Name}' in table '{metadata.TableName}' in {statements.Count} batch(es).",
                string.Join("; ", statements),
                ExtractParameterValues(allParameters),
                stopwatch.ElapsedMilliseconds));

            return totalAffected;
        }
        catch (Exception ex) when (ex is not OrmException)
        {
            stopwatch.Stop();
            Logger.Log(new LogEntry(
                $"Batch update failed: {ex.Message}",
                string.Join("; ", statements),
                ExtractParameterValues(allParameters),
                stopwatch.ElapsedMilliseconds));

            throw new DatabaseException(
                $"Failed to batch update entities of type '{typeof(T).Name}' in table '{metadata.TableName}'.",
                string.Join("; ", statements),
                ex);
        }
    }

    /// <inheritdoc />
    public virtual async Task<int> UpdateManyAsync<T>(
        IEnumerable<T> entities,
        CancellationToken cancellationToken = default) where T : class
    {
        EnsureNotDisposed();
        if (entities is null)
        {
            throw new ArgumentNullException(nameof(entities));
        }

        var materialised = MaterializeBatchInput(entities);
        if (materialised.Count == 0)
        {
            return 0;
        }

        var metadata = MetadataCache.Get<T>();
        var tableName = GetQualifiedTableName(metadata);
        var chunkSize = BatchCommandBuilder.GetChunkSize(metadata.NonKeyProperties.Count + 1);

        var stopwatch = Stopwatch.StartNew();
        var totalAffected = 0;
        var allParameters = new List<DbParameter>();
        var statements = new List<string>();

        try
        {
            for (var offset = 0; offset < materialised.Count; offset += chunkSize)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var chunk = materialised.GetRange(offset, Math.Min(chunkSize, materialised.Count - offset));
                var batch = BatchCommandBuilder.BuildUpdateMany(Provider, metadata, tableName, chunk);

                using var command = await CreateCrudCommandAsync(batch.Parameters, cancellationToken).ConfigureAwait(false);
                command.CommandText = batch.Sql;
                totalAffected += await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

                statements.Add(batch.Sql);
                allParameters.AddRange(batch.Parameters);
            }

            stopwatch.Stop();

            Logger.Log(new LogEntry(
                $"Updated {totalAffected} row(s) of type '{typeof(T).Name}' in table '{metadata.TableName}' asynchronously in {statements.Count} batch(es).",
                string.Join("; ", statements),
                ExtractParameterValues(allParameters),
                stopwatch.ElapsedMilliseconds));

            return totalAffected;
        }
        catch (Exception ex) when (ex is not (OrmException or OperationCanceledException))
        {
            stopwatch.Stop();
            Logger.Log(new LogEntry(
                $"Async batch update failed: {ex.Message}",
                string.Join("; ", statements),
                ExtractParameterValues(allParameters),
                stopwatch.ElapsedMilliseconds));

            throw new DatabaseException(
                $"Failed to batch update entities of type '{typeof(T).Name}' in table '{metadata.TableName}' asynchronously.",
                string.Join("; ", statements),
                ex);
        }
    }

    /// <inheritdoc />
    public virtual int DeleteMany<T>(IEnumerable<T> entities) where T : class
    {
        EnsureNotDisposed();
        if (entities is null)
        {
            throw new ArgumentNullException(nameof(entities));
        }

        var materialised = MaterializeBatchInput(entities);
        if (materialised.Count == 0)
        {
            return 0;
        }

        var metadata = MetadataCache.Get<T>();
        var tableName = GetQualifiedTableName(metadata);

        var stopwatch = Stopwatch.StartNew();
        var totalAffected = 0;
        var allParameters = new List<DbParameter>();
        var statements = new List<string>();

        try
        {
            foreach (var chunk in ChunkDelete(materialised, BatchCommandBuilder.GetChunkSize(1)))
            {
                var batch = BatchCommandBuilder.BuildDeleteMany(Provider, metadata, tableName, chunk);

                using var command = CreateCrudCommand(batch.Parameters);
                command.CommandText = batch.Sql;
                totalAffected += command.ExecuteNonQuery();

                statements.Add(batch.Sql);
                allParameters.AddRange(batch.Parameters);
            }

            stopwatch.Stop();

            Logger.Log(new LogEntry(
                $"Deleted {totalAffected} row(s) of type '{typeof(T).Name}' from table '{metadata.TableName}' in {statements.Count} batch(es).",
                string.Join("; ", statements),
                ExtractParameterValues(allParameters),
                stopwatch.ElapsedMilliseconds));

            return totalAffected;
        }
        catch (Exception ex) when (ex is not OrmException)
        {
            stopwatch.Stop();
            Logger.Log(new LogEntry(
                $"Batch delete failed: {ex.Message}",
                string.Join("; ", statements),
                ExtractParameterValues(allParameters),
                stopwatch.ElapsedMilliseconds));

            throw new DatabaseException(
                $"Failed to batch delete entities of type '{typeof(T).Name}' from table '{metadata.TableName}'.",
                string.Join("; ", statements),
                ex);
        }
    }

    /// <inheritdoc />
    public virtual async Task<int> DeleteManyAsync<T>(
        IEnumerable<T> entities,
        CancellationToken cancellationToken = default) where T : class
    {
        EnsureNotDisposed();
        if (entities is null)
        {
            throw new ArgumentNullException(nameof(entities));
        }

        var materialised = MaterializeBatchInput(entities);
        if (materialised.Count == 0)
        {
            return 0;
        }

        var metadata = MetadataCache.Get<T>();
        var tableName = GetQualifiedTableName(metadata);

        var stopwatch = Stopwatch.StartNew();
        var totalAffected = 0;
        var allParameters = new List<DbParameter>();
        var statements = new List<string>();

        try
        {
            foreach (var chunk in ChunkDelete(materialised, BatchCommandBuilder.GetChunkSize(1)))
            {
                cancellationToken.ThrowIfCancellationRequested();

                var batch = BatchCommandBuilder.BuildDeleteMany(Provider, metadata, tableName, chunk);

                using var command = await CreateCrudCommandAsync(batch.Parameters, cancellationToken).ConfigureAwait(false);
                command.CommandText = batch.Sql;
                totalAffected += await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

                statements.Add(batch.Sql);
                allParameters.AddRange(batch.Parameters);
            }

            stopwatch.Stop();

            Logger.Log(new LogEntry(
                $"Deleted {totalAffected} row(s) of type '{typeof(T).Name}' from table '{metadata.TableName}' asynchronously in {statements.Count} batch(es).",
                string.Join("; ", statements),
                ExtractParameterValues(allParameters),
                stopwatch.ElapsedMilliseconds));

            return totalAffected;
        }
        catch (Exception ex) when (ex is not (OrmException or OperationCanceledException))
        {
            stopwatch.Stop();
            Logger.Log(new LogEntry(
                $"Async batch delete failed: {ex.Message}",
                string.Join("; ", statements),
                ExtractParameterValues(allParameters),
                stopwatch.ElapsedMilliseconds));

            throw new DatabaseException(
                $"Failed to batch delete entities of type '{typeof(T).Name}' from table '{metadata.TableName}' asynchronously.",
                string.Join("; ", statements),
                ex);
        }
    }

    /// <inheritdoc />
    public virtual IReadOnlyList<T> Sql<T>(string sql, object? parameters = null) where T : class
    {
        EnsureNotDisposed();
        if (string.IsNullOrWhiteSpace(sql))
        {
            throw new ArgumentException("SQL query cannot be null or empty.", nameof(sql));
        }

        var metadata = MetadataCache.Get<T>();
        var dbParameters = ParameterBuilder.CreateParameters(Provider, parameters);
        var stopwatch = Stopwatch.StartNew();

        try
        {
            using var command = CreateCrudCommand(dbParameters);
            command.CommandText = sql;

            using var reader = command.ExecuteReader();
            var results = MaterializerCache.Get<T>().MaterializeAll(reader, metadata);
            stopwatch.Stop();

            Logger.Log(new LogEntry(
                $"Executed raw SQL query returning {results.Count} row(s) for entity type '{typeof(T).Name}'.",
                sql,
                ExtractParameterValues(dbParameters),
                stopwatch.ElapsedMilliseconds));

            return results;
        }
        catch (Exception ex) when (ex is not OrmException)
        {
            stopwatch.Stop();
            Logger.Log(new LogEntry(
                $"Raw SQL query failed: {ex.Message}",
                sql,
                ExtractParameterValues(dbParameters),
                stopwatch.ElapsedMilliseconds));

            throw new DatabaseException(
                $"Failed to execute raw SQL query for entity type '{typeof(T).Name}'.",
                sql,
                ex);
        }
    }

    /// <inheritdoc />
    public virtual async Task<IReadOnlyList<T>> SqlAsync<T>(string sql, object? parameters = null, CancellationToken cancellationToken = default) where T : class
    {
        EnsureNotDisposed();
        if (string.IsNullOrWhiteSpace(sql))
        {
            throw new ArgumentException("SQL query cannot be null or empty.", nameof(sql));
        }

        var metadata = MetadataCache.Get<T>();
        var dbParameters = ParameterBuilder.CreateParameters(Provider, parameters);
        var stopwatch = Stopwatch.StartNew();

        try
        {
            using var command = await CreateCrudCommandAsync(dbParameters, cancellationToken).ConfigureAwait(false);
            command.CommandText = sql;

            using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            var results = await MaterializerCache.Get<T>().MaterializeAllAsync(reader, metadata, cancellationToken).ConfigureAwait(false);
            stopwatch.Stop();

            Logger.Log(new LogEntry(
                $"Executed raw SQL query asynchronously returning {results.Count} row(s) for entity type '{typeof(T).Name}'.",
                sql,
                ExtractParameterValues(dbParameters),
                stopwatch.ElapsedMilliseconds));

            return results;
        }
        catch (Exception ex) when (ex is not (OrmException or OperationCanceledException))
        {
            stopwatch.Stop();
            Logger.Log(new LogEntry(
                $"Async raw SQL query failed: {ex.Message}",
                sql,
                ExtractParameterValues(dbParameters),
                stopwatch.ElapsedMilliseconds));

            throw new DatabaseException(
                $"Failed to execute raw SQL query asynchronously for entity type '{typeof(T).Name}'.",
                sql,
                ex);
        }
    }

    /// <inheritdoc />
    public virtual int Execute(string sql, object? parameters = null)
    {
        EnsureNotDisposed();
        if (string.IsNullOrWhiteSpace(sql))
        {
            throw new ArgumentException("SQL command cannot be null or empty.", nameof(sql));
        }

        var dbParameters = ParameterBuilder.CreateParameters(Provider, parameters);
        var stopwatch = Stopwatch.StartNew();

        try
        {
            using var command = CreateCrudCommand(dbParameters);
            command.CommandText = sql;

            var rowsAffected = command.ExecuteNonQuery();
            stopwatch.Stop();

            Logger.Log(new LogEntry(
                $"Executed raw SQL command affecting {rowsAffected} row(s).",
                sql,
                ExtractParameterValues(dbParameters),
                stopwatch.ElapsedMilliseconds));

            return rowsAffected;
        }
        catch (Exception ex) when (ex is not OrmException)
        {
            stopwatch.Stop();
            Logger.Log(new LogEntry(
                $"Raw SQL command failed: {ex.Message}",
                sql,
                ExtractParameterValues(dbParameters),
                stopwatch.ElapsedMilliseconds));

            throw new DatabaseException(
                "Failed to execute raw SQL command.",
                sql,
                ex);
        }
    }

    /// <inheritdoc />
    public virtual async Task<int> ExecuteAsync(string sql, object? parameters = null, CancellationToken cancellationToken = default)
    {
        EnsureNotDisposed();
        if (string.IsNullOrWhiteSpace(sql))
        {
            throw new ArgumentException("SQL command cannot be null or empty.", nameof(sql));
        }

        var dbParameters = ParameterBuilder.CreateParameters(Provider, parameters);
        var stopwatch = Stopwatch.StartNew();

        try
        {
            using var command = await CreateCrudCommandAsync(dbParameters, cancellationToken).ConfigureAwait(false);
            command.CommandText = sql;

            var rowsAffected = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            stopwatch.Stop();

            Logger.Log(new LogEntry(
                $"Executed raw SQL command asynchronously affecting {rowsAffected} row(s).",
                sql,
                ExtractParameterValues(dbParameters),
                stopwatch.ElapsedMilliseconds));

            return rowsAffected;
        }
        catch (Exception ex) when (ex is not (OrmException or OperationCanceledException))
        {
            stopwatch.Stop();
            Logger.Log(new LogEntry(
                $"Async raw SQL command failed: {ex.Message}",
                sql,
                ExtractParameterValues(dbParameters),
                stopwatch.ElapsedMilliseconds));

            throw new DatabaseException(
                "Failed to execute raw SQL command asynchronously.",
                sql,
                ex);
        }
    }

    /// <inheritdoc />
    public virtual void CreateTables(params Type[] entityTypes)
    {
        EnsureNotDisposed();

        var statements = BuildCreateTableStatements(entityTypes);
        var stopwatch = Stopwatch.StartNew();

        try
        {
            var connection = GetOpenConnection();
            using var command = connection.CreateCommand();

            foreach (var sql in statements)
            {
                command.CommandText = sql;
                command.ExecuteNonQuery();
            }

            stopwatch.Stop();

            Logger.Log(new LogEntry(
                $"Created {statements.Count} table(s).",
                string.Join("; ", statements),
                null,
                stopwatch.ElapsedMilliseconds));
        }
        catch (Exception ex) when (ex is not OrmException)
        {
            stopwatch.Stop();

            Logger.Log(new LogEntry(
                $"Schema creation failed: {ex.Message}",
                string.Join("; ", statements),
                null,
                stopwatch.ElapsedMilliseconds));

            throw new DatabaseException(
                "Failed to create tables.",
                string.Join("; ", statements),
                ex);
        }
    }

    /// <summary>
    /// Builds the CREATE TABLE DDL statements for the requested entity types.
    /// </summary>
    /// <param name="entityTypes">The entity types whose tables should be created.</param>
    /// <returns>A read-only list of CREATE TABLE statements.</returns>
    private IReadOnlyList<string> BuildCreateTableStatements(IReadOnlyList<Type> entityTypes)
    {
        ArgumentNullException.ThrowIfNull(entityTypes);

        if (entityTypes.Count == 0)
        {
            throw new ArgumentException(
                "At least one entity type is required to create tables.",
                nameof(entityTypes));
        }

        var statements = new List<string>(entityTypes.Count);

        foreach (var entityType in entityTypes)
        {
            if (entityType is null)
            {
                throw new ArgumentException("Entity type cannot be null.", nameof(entityTypes));
            }

            if (!entityType.IsClass || entityType.IsAbstract)
            {
                throw new ArgumentException(
                    $"'{entityType.Name}' must be a non-abstract class.",
                    nameof(entityTypes));
            }

            var metadata = MetadataCache.Get(entityType);
            var table = string.IsNullOrWhiteSpace(metadata.Schema)
                ? metadata.TableName
                : $"{metadata.Schema}.{metadata.TableName}";

            var columns = metadata.Properties
                .Select(property =>
                {
                    var isNullable = !property.PropertyType.IsValueType
                        || Nullable.GetUnderlyingType(property.PropertyType) is not null;

                    return new ColumnDefinition(
                        property.ColumnName,
                        Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType,
                        isNullable,
                        property.IsKey,
                        property.IsKey && property.IsAutoGenerated);
                })
                .ToList();

            statements.Add(Provider.GenerateCreateTable(table, columns));
        }

        return statements;
    }

    /// <inheritdoc />
    public virtual async Task CreateTablesAsync(
        IReadOnlyList<Type> entityTypes,
        CancellationToken cancellationToken = default)
    {
        EnsureNotDisposed();

        var statements = BuildCreateTableStatements(entityTypes);
        var stopwatch = Stopwatch.StartNew();

        try
        {
            var connection = await GetOpenConnectionAsync().ConfigureAwait(false);
            await using var command = connection.CreateCommand();

            foreach (var sql in statements)
            {
                command.CommandText = sql;
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            stopwatch.Stop();

            Logger.Log(new LogEntry(
                $"Created {statements.Count} table(s).",
                string.Join("; ", statements),
                null,
                stopwatch.ElapsedMilliseconds));
        }
        catch (Exception ex) when (ex is not OrmException)
        {
            stopwatch.Stop();

            Logger.Log(new LogEntry(
                $"Schema creation failed: {ex.Message}",
                string.Join("; ", statements),
                null,
                stopwatch.ElapsedMilliseconds));

            throw new DatabaseException(
                "Failed to create tables.",
                string.Join("; ", statements),
                ex);
        }
    }

    /// <inheritdoc />
    public virtual void Transaction(Action action)
    {
        EnsureNotDisposed();
        if (action is null)
        {
            throw new ArgumentNullException(nameof(action));
        }

        using var scope = BeginTransaction();
        try
        {
            action();
            scope.Commit();
            Logger.Log(new LogEntry("Transaction committed successfully."));
        }
        catch
        {
            try
            {
                scope.Rollback();
                Logger.Log(new LogEntry("Transaction rolled back due to an error."));
            }
            catch (Exception rollbackEx)
            {
                Logger.Log(new LogEntry($"Transaction rollback failed: {rollbackEx.Message}"));
            }
            throw;
        }
    }

    /// <inheritdoc />
    public virtual async Task TransactionAsync(Func<Task> action, CancellationToken cancellationToken = default)
    {
        EnsureNotDisposed();
        if (action is null)
        {
            throw new ArgumentNullException(nameof(action));
        }

        await using var scope = await BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await action().ConfigureAwait(false);
            await scope.CommitAsync(cancellationToken).ConfigureAwait(false);
            Logger.Log(new LogEntry("Async transaction committed successfully."));
        }
        catch
        {
            try
            {
                await scope.RollbackAsync(cancellationToken).ConfigureAwait(false);
                Logger.Log(new LogEntry("Async transaction rolled back due to an error."));
            }
            catch (Exception rollbackEx)
            {
                Logger.Log(new LogEntry($"Async transaction rollback failed: {rollbackEx.Message}"));
            }
            throw;
        }
    }

    /// <inheritdoc />
    public virtual TransactionScope BeginTransaction()
    {
        EnsureNotDisposed();
        if (_currentTransaction is not null)
        {
            throw new TransactionException("Nested transactions are not supported.");
        }

        var connection = GetOpenConnection();
        var tx = connection.BeginTransaction();
        _currentTransaction = tx;
        Logger.Log(new LogEntry("Transaction started via BeginTransaction."));

        return new TransactionScope(tx, () => _currentTransaction = null);
    }

    /// <inheritdoc />
    public virtual async Task<TransactionScope> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        EnsureNotDisposed();
        if (_currentTransaction is not null)
        {
            throw new TransactionException("Nested transactions are not supported.");
        }

        var connection = await GetOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var tx = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        _currentTransaction = tx;
        Logger.Log(new LogEntry("Async transaction started via BeginTransactionAsync."));

        return new TransactionScope(tx, () => _currentTransaction = null);
    }

    private void EnsureNotDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(Database));
        }
    }

    private static string GetQualifiedTableName(EntityMetadata metadata)
    {
        return string.IsNullOrWhiteSpace(metadata.Schema)
            ? metadata.TableName
            : $"{metadata.Schema}.{metadata.TableName}";
    }

    private static void EnsureKeyDefined(EntityMetadata metadata)
    {
        if (metadata.KeyProperty is null)
        {
            throw new MappingException(
                $"Entity '{metadata.EntityType.Name}' has no primary key property. Define one using the 'Id' convention, the [Key] attribute, or fluent configuration.");
        }
    }

    private static List<T> MaterializeBatchInput<T>(IEnumerable<T> entities) where T : class
    {
        return entities as List<T> ?? entities.ToList();
    }

    private static List<List<T>> ChunkDelete<T>(List<T> entities, int chunkSize)
    {
        var chunks = new List<List<T>>();
        for (var offset = 0; offset < entities.Count; offset += chunkSize)
        {
            chunks.Add(entities.GetRange(offset, Math.Min(chunkSize, entities.Count - offset)));
        }

        return chunks;
    }

    private static object? ReadParentKey<TParent>(TParent parent) where TParent : class
    {
        var parentMetadata = MetadataCache.Get<TParent>();
        EnsureKeyDefined(parentMetadata);
        return parentMetadata.KeyProperty!.GetValue(parent);
    }

    private string BuildKeyWhereClause(EntityMetadata metadata)
    {
        var keyParameterName = ParameterBuilder.FormatParameterName(Provider, metadata.KeyProperty!.PropertyName);
        return $"{Provider.QuoteIdentifier(metadata.KeyProperty.ColumnName)} = {keyParameterName}";
    }

    private DbCommand CreateCrudCommand(IReadOnlyList<DbParameter> parameters)
    {
        var command = GetOpenConnection().CreateCommand();
        if (_currentTransaction is not null)
        {
            command.Transaction = _currentTransaction;
        }

        foreach (var parameter in parameters)
        {
            command.Parameters.Add(parameter);
        }

        return command;
    }

    private async Task<DbCommand> CreateCrudCommandAsync(
        IReadOnlyList<DbParameter> parameters,
        CancellationToken cancellationToken)
    {
        var connection = await GetOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var command = connection.CreateCommand();
        if (_currentTransaction is not null)
        {
            command.Transaction = _currentTransaction;
        }

        foreach (var parameter in parameters)
        {
            command.Parameters.Add(parameter);
        }

        return command;
    }

    private (string Sql, IReadOnlyList<DbParameter> Parameters) BuildDelete(EntityMetadata metadata, object keyValue)
    {
        var keyParameterName = ParameterBuilder.FormatParameterName(Provider, metadata.KeyProperty!.PropertyName);
        var sql = Provider.GenerateDelete(
            GetQualifiedTableName(metadata),
            BuildKeyWhereClause(metadata),
            metadata.KeyProperty.ColumnName,
            keyParameterName);

        var parameters = new[]
        {
            ParameterBuilder.CreateParameter(Provider, metadata.KeyProperty.PropertyName, keyValue)
        };

        return (sql, parameters);
    }

    private bool ExecuteDeleteResult(
        string sql,
        IReadOnlyList<DbParameter> parameters,
        string tableName,
        string entityTypeName)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            using var command = CreateCrudCommand(parameters);
            command.CommandText = sql;

            var affectedRows = command.ExecuteNonQuery();
            stopwatch.Stop();

            Logger.Log(new LogEntry(
                $"Deleted entity of type '{entityTypeName}' from table '{tableName}'. Affected rows: {affectedRows}.",
                sql,
                ExtractParameterValues(parameters),
                stopwatch.ElapsedMilliseconds));

            return affectedRows > 0;
        }
        catch (Exception ex) when (ex is not OrmException)
        {
            stopwatch.Stop();
            Logger.Log(new LogEntry(
                $"Delete failed: {ex.Message}",
                sql,
                ExtractParameterValues(parameters),
                stopwatch.ElapsedMilliseconds));

            throw new DatabaseException(
                $"Failed to delete entity of type '{entityTypeName}' from table '{tableName}'.",
                sql,
                ex);
        }
    }

    private async Task<bool> ExecuteDeleteResultAsync(
        string sql,
        IReadOnlyList<DbParameter> parameters,
        string tableName,
        string entityTypeName,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            using var command = await CreateCrudCommandAsync(parameters, cancellationToken).ConfigureAwait(false);
            command.CommandText = sql;

            var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            stopwatch.Stop();

            Logger.Log(new LogEntry(
                $"Deleted entity of type '{entityTypeName}' from table '{tableName}' asynchronously. Affected rows: {affectedRows}.",
                sql,
                ExtractParameterValues(parameters),
                stopwatch.ElapsedMilliseconds));

            return affectedRows > 0;
        }
        catch (Exception ex) when (ex is not (OrmException or OperationCanceledException))
        {
            stopwatch.Stop();
            Logger.Log(new LogEntry(
                $"Async delete failed: {ex.Message}",
                sql,
                ExtractParameterValues(parameters),
                stopwatch.ElapsedMilliseconds));

            throw new DatabaseException(
                $"Failed to delete entity of type '{entityTypeName}' from table '{tableName}'.",
                sql,
                ex);
        }
    }

    private static Dictionary<string, object?> ExtractParameterValues(IReadOnlyList<DbParameter> parameters)
    {
        var dict = new Dictionary<string, object?>(parameters.Count);
        foreach (var param in parameters)
        {
            dict[param.ParameterName] = param.Value;
        }

        return dict;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        await DisposeAsyncCore().ConfigureAwait(false);
        Dispose(false);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Releases unmanaged and optionally managed resources.
    /// </summary>
    /// <param name="disposing">True to release managed resources.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (disposing)
            {
                if (_ownsConnection && _connection is not null)
                {
                    _connection.Dispose();
                    _connection = null;
                }
            }

            _disposed = true;
        }
    }

    /// <summary>
    /// Asynchronously releases managed resources.
    /// </summary>
    /// <returns>A task representing the async dispose operation.</returns>
    protected virtual async ValueTask DisposeAsyncCore()
    {
        if (!_disposed && _ownsConnection && _connection is not null)
        {
            await _connection.DisposeAsync().ConfigureAwait(false);
            _connection = null;
        }
    }
}
