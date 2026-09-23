using System.Data.Common;
using System.Diagnostics;
using MiniORM.Exceptions;
using MiniORM.Logging;
using MiniORM.Materialization;
using MiniORM.Metadata;
using MiniORM.Providers;
using MiniORM.Sql;

namespace MiniORM.Query;

/// <summary>
/// Orchestrates query execution by coordinating SQL generation, ADO.NET command execution,
/// materialization, logging, and error handling.
/// </summary>
internal sealed class QueryExecutor
{
    private readonly Database _database;

    /// <summary>
    /// Initializes a new instance of the <see cref="QueryExecutor"/> class.
    /// </summary>
    /// <param name="database">The database instance providing connection and provider.</param>
    public QueryExecutor(Database database)
    {
        _database = database ?? throw new ArgumentNullException(nameof(database));
    }

    /// <summary>
    /// Executes a query and materializes all matching entities.
    /// </summary>
    public IReadOnlyList<T> ExecuteList<T>(QueryModel model) where T : class
    {
        var metadata = MetadataCache.Get<T>();
        var sqlResult = GenerateSelect<T>(model, metadata);

        return ExecuteWithLogging(sqlResult, metadata, (connection, sql) =>
        {
            using var command = CreateCommand(connection, sql);
            using var reader = command.ExecuteReader();
            var materializer = MaterializerCache.Get<T>();
            return materializer.MaterializeAll(reader, metadata);
        });
    }

    /// <summary>
    /// Executes a query asynchronously and materializes all matching entities.
    /// </summary>
    public async Task<IReadOnlyList<T>> ExecuteListAsync<T>(QueryModel model, CancellationToken cancellationToken = default) where T : class
    {
        var metadata = MetadataCache.Get<T>();
        var sqlResult = GenerateSelect<T>(model, metadata);

        return await ExecuteWithLoggingAsync(sqlResult, metadata, async (connection, sql) =>
        {
            using var command = CreateCommand(connection, sql);
            using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            var materializer = MaterializerCache.Get<T>();
            return await materializer.MaterializeAllAsync(reader, metadata, cancellationToken).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Executes a query and returns the first entity, or throws if no results.
    /// </summary>
    public T ExecuteFirst<T>(QueryModel model) where T : class
    {
        var result = ExecuteFirstOrDefault<T>(model);
        if (result is null)
        {
            throw new InvalidOperationException("Sequence contains no elements.");
        }

        return result;
    }

    /// <summary>
    /// Executes a query asynchronously and returns the first entity, or throws if no results.
    /// </summary>
    public async Task<T> ExecuteFirstAsync<T>(QueryModel model, CancellationToken cancellationToken = default) where T : class
    {
        var result = await ExecuteFirstOrDefaultAsync<T>(model, cancellationToken).ConfigureAwait(false);
        if (result is null)
        {
            throw new InvalidOperationException("Sequence contains no elements.");
        }

        return result;
    }

    /// <summary>
    /// Executes a query and returns the first entity, or default (null) if no results.
    /// </summary>
    public T? ExecuteFirstOrDefault<T>(QueryModel model) where T : class
    {
        var limitedModel = model.WithTake(1);
        var results = ExecuteList<T>(limitedModel);
        return results.Count > 0 ? results[0] : default;
    }

    /// <summary>
    /// Executes a query asynchronously and returns the first entity, or default (null) if no results.
    /// </summary>
    public async Task<T?> ExecuteFirstOrDefaultAsync<T>(QueryModel model, CancellationToken cancellationToken = default) where T : class
    {
        var limitedModel = model.WithTake(1);
        var results = await ExecuteListAsync<T>(limitedModel, cancellationToken).ConfigureAwait(false);
        return results.Count > 0 ? results[0] : default;
    }

    /// <summary>
    /// Executes a query and returns exactly one entity. Throws if zero or more than one result found.
    /// </summary>
    public T ExecuteSingle<T>(QueryModel model) where T : class
    {
        var limitedModel = model.WithTake(2);
        var results = ExecuteList<T>(limitedModel);

        return results.Count switch
        {
            0 => throw new InvalidOperationException("Sequence contains no elements."),
            1 => results[0],
            _ => throw new InvalidOperationException("Sequence contains more than one element.")
        };
    }

    /// <summary>
    /// Executes a query asynchronously and returns exactly one entity.
    /// </summary>
    public async Task<T> ExecuteSingleAsync<T>(QueryModel model, CancellationToken cancellationToken = default) where T : class
    {
        var limitedModel = model.WithTake(2);
        var results = await ExecuteListAsync<T>(limitedModel, cancellationToken).ConfigureAwait(false);

        return results.Count switch
        {
            0 => throw new InvalidOperationException("Sequence contains no elements."),
            1 => results[0],
            _ => throw new InvalidOperationException("Sequence contains more than one element.")
        };
    }

    /// <summary>
    /// Executes a query and returns exactly one entity. Returns default (null) if no results,
    /// or throws if more than one result found.
    /// </summary>
    public T? ExecuteSingleOrDefault<T>(QueryModel model) where T : class
    {
        var limitedModel = model.WithTake(2);
        var results = ExecuteList<T>(limitedModel);

        return results.Count switch
        {
            0 => default,
            1 => results[0],
            _ => throw new InvalidOperationException("Sequence contains more than one element.")
        };
    }

    /// <summary>
    /// Executes a query asynchronously and returns exactly one entity. Returns default (null) if
    /// no results, or throws if more than one result found.
    /// </summary>
    public async Task<T?> ExecuteSingleOrDefaultAsync<T>(QueryModel model, CancellationToken cancellationToken = default) where T : class
    {
        var limitedModel = model.WithTake(2);
        var results = await ExecuteListAsync<T>(limitedModel, cancellationToken).ConfigureAwait(false);

        return results.Count switch
        {
            0 => default,
            1 => results[0],
            _ => throw new InvalidOperationException("Sequence contains more than one element.")
        };
    }

    /// <summary>
    /// Executes a count query and returns the number of matching rows.
    /// </summary>
    public int ExecuteCount<T>(QueryModel model) where T : class
    {
        var metadata = MetadataCache.Get<T>();
        var generator = new SqlGenerator(_database.Provider);
        var sqlResult = generator.GenerateCount(model, metadata);

        return ExecuteScalar<int>(sqlResult);
    }

    /// <summary>
    /// Executes a count query asynchronously.
    /// </summary>
    public async Task<int> ExecuteCountAsync<T>(QueryModel model, CancellationToken cancellationToken = default) where T : class
    {
        var metadata = MetadataCache.Get<T>();
        var generator = new SqlGenerator(_database.Provider);
        var sqlResult = generator.GenerateCount(model, metadata);

        return await ExecuteScalarAsync<int>(sqlResult, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Executes an EXISTS query and returns whether any matching rows exist.
    /// </summary>
    public bool ExecuteExists<T>(QueryModel model) where T : class
    {
        var metadata = MetadataCache.Get<T>();
        var generator = new SqlGenerator(_database.Provider);
        var sqlResult = generator.GenerateExists(model, metadata);

        var result = ExecuteScalar<object>(sqlResult);
        return Convert.ToInt32(result) == 1;
    }

    /// <summary>
    /// Executes an EXISTS query asynchronously.
    /// </summary>
    public async Task<bool> ExecuteExistsAsync<T>(QueryModel model, CancellationToken cancellationToken = default) where T : class
    {
        var metadata = MetadataCache.Get<T>();
        var generator = new SqlGenerator(_database.Provider);
        var sqlResult = generator.GenerateExists(model, metadata);

        var result = await ExecuteScalarAsync<object>(sqlResult, cancellationToken).ConfigureAwait(false);
        return Convert.ToInt32(result) == 1;
    }

    private SqlResult GenerateSelect<T>(QueryModel model, EntityMetadata metadata) where T : class
    {
        var generator = new SqlGenerator(_database.Provider);
        return generator.GenerateSelect(model, metadata);
    }

    private IReadOnlyList<T> ExecuteWithLogging<T>(
        SqlResult sqlResult,
        EntityMetadata metadata,
        Func<DbConnection, SqlResult, IReadOnlyList<T>> executor) where T : class
    {
        var connection = _database.GetOpenConnection();
        var stopwatch = Stopwatch.StartNew();

        try
        {
            var result = executor(connection, sqlResult);
            stopwatch.Stop();

            _database.Logger.Log(new LogEntry(
                $"Executed query returning {result.Count} row(s) against {metadata.TableName}.",
                sqlResult.Sql,
                ExtractParameters(sqlResult.Parameters),
                stopwatch.ElapsedMilliseconds));

            return result;
        }
        catch (Exception ex) when (ex is not (OrmException or OperationCanceledException))
        {
            stopwatch.Stop();

            _database.Logger.Log(new LogEntry(
                $"Query execution failed: {ex.Message}",
                sqlResult.Sql,
                ExtractParameters(sqlResult.Parameters),
                stopwatch.ElapsedMilliseconds));

            throw new QueryException($"Failed to execute query against table '{metadata.TableName}'.", sqlResult.Sql, ex);
        }
    }

    private async Task<IReadOnlyList<T>> ExecuteWithLoggingAsync<T>(
        SqlResult sqlResult,
        EntityMetadata metadata,
        Func<DbConnection, SqlResult, Task<IReadOnlyList<T>>> executor,
        CancellationToken cancellationToken) where T : class
    {
        var connection = await _database.GetOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var stopwatch = Stopwatch.StartNew();

        try
        {
            var result = await executor(connection, sqlResult).ConfigureAwait(false);
            stopwatch.Stop();

            _database.Logger.Log(new LogEntry(
                $"Executed query returning {result.Count} row(s) against {metadata.TableName}.",
                sqlResult.Sql,
                ExtractParameters(sqlResult.Parameters),
                stopwatch.ElapsedMilliseconds));

            return result;
        }
        catch (Exception ex) when (ex is not (OrmException or OperationCanceledException))
        {
            stopwatch.Stop();

            _database.Logger.Log(new LogEntry(
                $"Query execution failed: {ex.Message}",
                sqlResult.Sql,
                ExtractParameters(sqlResult.Parameters),
                stopwatch.ElapsedMilliseconds));

            throw new QueryException($"Failed to execute query against table '{metadata.TableName}'.", sqlResult.Sql, ex);
        }
    }

    private T ExecuteScalar<T>(SqlResult sqlResult)
    {
        var connection = _database.GetOpenConnection();
        var stopwatch = Stopwatch.StartNew();

        try
        {
            using var command = CreateCommand(connection, sqlResult);
            var scalar = command.ExecuteScalar();
            stopwatch.Stop();

            _database.Logger.Log(new LogEntry(
                "Executed scalar query.",
                sqlResult.Sql,
                ExtractParameters(sqlResult.Parameters),
                stopwatch.ElapsedMilliseconds));

            return (T)Convert.ChangeType(scalar, typeof(T))!;
        }
        catch (Exception ex) when (ex is not (OrmException or OperationCanceledException))
        {
            stopwatch.Stop();

            _database.Logger.Log(new LogEntry(
                $"Scalar query execution failed: {ex.Message}",
                sqlResult.Sql,
                ExtractParameters(sqlResult.Parameters),
                stopwatch.ElapsedMilliseconds));

            throw new QueryException("Failed to execute scalar query.", sqlResult.Sql, ex);
        }
    }

    private async Task<T> ExecuteScalarAsync<T>(SqlResult sqlResult, CancellationToken cancellationToken) where T : notnull
    {
        var connection = await _database.GetOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var stopwatch = Stopwatch.StartNew();

        try
        {
            using var command = CreateCommand(connection, sqlResult);
            var scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            stopwatch.Stop();

            _database.Logger.Log(new LogEntry(
                "Executed scalar query.",
                sqlResult.Sql,
                ExtractParameters(sqlResult.Parameters),
                stopwatch.ElapsedMilliseconds));

            return (T)Convert.ChangeType(scalar, typeof(T))!;
        }
        catch (Exception ex) when (ex is not (OrmException or OperationCanceledException))
        {
            stopwatch.Stop();

            _database.Logger.Log(new LogEntry(
                $"Scalar query execution failed: {ex.Message}",
                sqlResult.Sql,
                ExtractParameters(sqlResult.Parameters),
                stopwatch.ElapsedMilliseconds));

            throw new QueryException("Failed to execute scalar query.", sqlResult.Sql, ex);
        }
    }

    private DbCommand CreateCommand(DbConnection connection, SqlResult sqlResult)
    {
        var command = connection.CreateCommand();
        command.CommandText = sqlResult.Sql;

        if (_database.CurrentTransaction is not null)
        {
            command.Transaction = _database.CurrentTransaction;
        }

        foreach (var parameter in sqlResult.Parameters)
        {
            command.Parameters.Add(parameter);
        }

        return command;
    }

    private static Dictionary<string, object?> ExtractParameters(IReadOnlyList<System.Data.Common.DbParameter> parameters)
    {
        var dict = new Dictionary<string, object?>(parameters.Count);
        foreach (var param in parameters)
        {
            dict[param.ParameterName] = param.Value;
        }

        return dict;
    }
}
