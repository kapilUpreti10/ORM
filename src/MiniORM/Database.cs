using System.Data;
using System.Data.Common;
using MiniORM.Exceptions;
using MiniORM.Logging;
using MiniORM.Providers;
using MiniORM.Query;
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
        throw new NotImplementedException("Get by ID is planned for Phase 8.");
    }

    /// <inheritdoc />
    public virtual Task<T?> GetAsync<T>(object id, CancellationToken cancellationToken = default) where T : class
    {
        EnsureNotDisposed();
        throw new NotImplementedException("Get by ID async is planned for Phase 8.");
    }

    /// <inheritdoc />
    public virtual void Insert<T>(T entity) where T : class
    {
        EnsureNotDisposed();
        throw new NotImplementedException("Insert operation is planned for Phase 8.");
    }

    /// <inheritdoc />
    public virtual Task InsertAsync<T>(T entity, CancellationToken cancellationToken = default) where T : class
    {
        EnsureNotDisposed();
        throw new NotImplementedException("Insert async operation is planned for Phase 8.");
    }

    /// <inheritdoc />
    public virtual bool Update<T>(T entity) where T : class
    {
        EnsureNotDisposed();
        throw new NotImplementedException("Update operation is planned for Phase 8.");
    }

    /// <inheritdoc />
    public virtual Task<bool> UpdateAsync<T>(T entity, CancellationToken cancellationToken = default) where T : class
    {
        EnsureNotDisposed();
        throw new NotImplementedException("Update async operation is planned for Phase 8.");
    }

    /// <inheritdoc />
    public virtual bool Delete<T>(object id) where T : class
    {
        EnsureNotDisposed();
        throw new NotImplementedException("Delete operation is planned for Phase 8.");
    }

    /// <inheritdoc />
    public virtual Task<bool> DeleteAsync<T>(object id, CancellationToken cancellationToken = default) where T : class
    {
        EnsureNotDisposed();
        throw new NotImplementedException("Delete async operation is planned for Phase 8.");
    }

    /// <inheritdoc />
    public virtual bool Delete<T>(T entity) where T : class
    {
        EnsureNotDisposed();
        throw new NotImplementedException("Delete operation is planned for Phase 8.");
    }

    /// <inheritdoc />
    public virtual Task<bool> DeleteAsync<T>(T entity, CancellationToken cancellationToken = default) where T : class
    {
        EnsureNotDisposed();
        throw new NotImplementedException("Delete async operation is planned for Phase 8.");
    }

    /// <inheritdoc />
    public virtual IReadOnlyList<T> Sql<T>(string sql, object? parameters = null) where T : class
    {
        EnsureNotDisposed();
        throw new NotImplementedException("Raw SQL execution is planned for Phase 12.");
    }

    /// <inheritdoc />
    public virtual Task<IReadOnlyList<T>> SqlAsync<T>(string sql, object? parameters = null, CancellationToken cancellationToken = default) where T : class
    {
        EnsureNotDisposed();
        throw new NotImplementedException("Raw SQL execution async is planned for Phase 12.");
    }

    /// <inheritdoc />
    public virtual int Execute(string sql, object? parameters = null)
    {
        EnsureNotDisposed();
        throw new NotImplementedException("Execute command is planned for Phase 12.");
    }

    /// <inheritdoc />
    public virtual Task<int> ExecuteAsync(string sql, object? parameters = null, CancellationToken cancellationToken = default)
    {
        EnsureNotDisposed();
        throw new NotImplementedException("Execute command async is planned for Phase 12.");
    }

    /// <inheritdoc />
    public virtual void Transaction(Action action)
    {
        EnsureNotDisposed();
        if (action is null)
        {
            throw new ArgumentNullException(nameof(action));
        }

        if (_currentTransaction is not null)
        {
            throw new TransactionException("Nested transactions are not supported.");
        }

        var connection = GetOpenConnection();
        using var tx = connection.BeginTransaction();
        _currentTransaction = tx;
        Logger.Log(new LogEntry("Transaction started."));

        try
        {
            action();
            tx.Commit();
            Logger.Log(new LogEntry("Transaction committed successfully."));
        }
        catch
        {
            try
            {
                tx.Rollback();
                Logger.Log(new LogEntry("Transaction rolled back due to an error."));
            }
            catch (Exception rollbackEx)
            {
                Logger.Log(new LogEntry($"Transaction rollback failed: {rollbackEx.Message}"));
            }
            throw;
        }
        finally
        {
            _currentTransaction = null;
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

        if (_currentTransaction is not null)
        {
            throw new TransactionException("Nested transactions are not supported.");
        }

        var connection = await GetOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var tx = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        _currentTransaction = tx;
        Logger.Log(new LogEntry("Async transaction started."));

        try
        {
            await action().ConfigureAwait(false);
            await tx.CommitAsync(cancellationToken).ConfigureAwait(false);
            Logger.Log(new LogEntry("Async transaction committed successfully."));
        }
        catch
        {
            try
            {
                await tx.RollbackAsync(cancellationToken).ConfigureAwait(false);
                Logger.Log(new LogEntry("Async transaction rolled back due to an error."));
            }
            catch (Exception rollbackEx)
            {
                Logger.Log(new LogEntry($"Async transaction rollback failed: {rollbackEx.Message}"));
            }
            throw;
        }
        finally
        {
            await tx.DisposeAsync().ConfigureAwait(false);
            _currentTransaction = null;
        }
    }

    private void EnsureNotDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(Database));
        }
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
