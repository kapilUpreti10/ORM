using System.Data.Common;
using MiniORM.Exceptions;

namespace MiniORM.Transactions;

/// <summary>
/// Manages a database transaction scope.
/// </summary>
public sealed class TransactionScope : IDisposable, IAsyncDisposable
{
    private readonly DbTransaction _transaction;
    private readonly Action? _onDispose;
    private bool _completed;
    private bool _disposed;

    /// <summary>
    /// Gets the underlying DbTransaction instance.
    /// </summary>
    public DbTransaction Transaction => _transaction;

    /// <summary>
    /// Gets a value indicating whether the transaction scope has completed (committed or rolled back).
    /// </summary>
    public bool IsCompleted => _completed;

    /// <summary>
    /// Gets a value indicating whether the transaction scope has been disposed.
    /// </summary>
    public bool IsDisposed => _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="TransactionScope"/> class.
    /// </summary>
    /// <param name="transaction">The database transaction.</param>
    /// <param name="onDispose">Optional callback invoked when the transaction scope is disposed.</param>
    public TransactionScope(DbTransaction transaction, Action? onDispose = null)
    {
        _transaction = transaction ?? throw new ArgumentNullException(nameof(transaction));
        _onDispose = onDispose;
    }

    /// <summary>
    /// Commits the transaction scope.
    /// </summary>
    public void Commit()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(TransactionScope));
        }

        if (_completed)
        {
            throw new TransactionException("Transaction has already been completed.");
        }

        try
        {
            _transaction.Commit();
            _completed = true;
        }
        catch (Exception ex)
        {
            throw new TransactionException("Failed to commit transaction.", ex);
        }
    }

    /// <summary>
    /// Commits the transaction scope (async).
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    public async Task CommitAsync(CancellationToken cancellationToken = default)
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(TransactionScope));
        }

        if (_completed)
        {
            throw new TransactionException("Transaction has already been completed.");
        }

        try
        {
            await _transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            _completed = true;
        }
        catch (Exception ex)
        {
            throw new TransactionException("Failed to commit transaction.", ex);
        }
    }

    /// <summary>
    /// Rolls back the transaction scope.
    /// </summary>
    public void Rollback()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(TransactionScope));
        }

        if (_completed)
        {
            return;
        }

        try
        {
            _transaction.Rollback();
            _completed = true;
        }
        catch (Exception ex)
        {
            throw new TransactionException("Failed to rollback transaction.", ex);
        }
    }

    /// <summary>
    /// Rolls back the transaction scope (async).
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    public async Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(TransactionScope));
        }

        if (_completed)
        {
            return;
        }

        try
        {
            await _transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
            _completed = true;
        }
        catch (Exception ex)
        {
            throw new TransactionException("Failed to rollback transaction.", ex);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (!_disposed)
        {
            if (!_completed)
            {
                try
                {
                    _transaction.Rollback();
                }
                catch
                {
                }
            }

            _transaction.Dispose();
            _disposed = true;
            _onDispose?.Invoke();
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (!_disposed)
        {
            if (!_completed)
            {
                try
                {
                    await _transaction.RollbackAsync().ConfigureAwait(false);
                }
                catch
                {
                }
            }

            await _transaction.DisposeAsync().ConfigureAwait(false);
            _disposed = true;
            _onDispose?.Invoke();
        }
    }
}
