using System.Data;
using MiniORM.Exceptions;
using MiniORM.Transactions;
using MiniORM.UnitTests.Execution;
using Xunit;

namespace MiniORM.UnitTests.Transactions;

public class TransactionScopeTests
{
    private static FakeDbTransaction CreateFakeTransaction()
    {
        var table = new DataTable();
        var connection = new FakeDbConnection(table);
        connection.Open();
        return new FakeDbTransaction(connection);
    }

    [Fact]
    public void Constructor_NullTransaction_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new TransactionScope(null!));
    }

    [Fact]
    public void Properties_ReturnExpectedValues()
    {
        var tx = CreateFakeTransaction();
        using var scope = new TransactionScope(tx);

        Assert.Same(tx, scope.Transaction);
        Assert.False(scope.IsCompleted);
        Assert.False(scope.IsDisposed);
    }

    [Fact]
    public void Commit_Success_MarksCompleted()
    {
        var tx = CreateFakeTransaction();
        using var scope = new TransactionScope(tx);

        scope.Commit();

        Assert.True(scope.IsCompleted);
    }

    [Fact]
    public void Commit_AlreadyCompleted_ThrowsTransactionException()
    {
        var tx = CreateFakeTransaction();
        using var scope = new TransactionScope(tx);

        scope.Commit();

        var ex = Assert.Throws<TransactionException>(() => scope.Commit());
        Assert.Contains("already been completed", ex.Message);
    }

    [Fact]
    public void Commit_Disposed_ThrowsObjectDisposedException()
    {
        var tx = CreateFakeTransaction();
        var scope = new TransactionScope(tx);
        scope.Dispose();

        Assert.Throws<ObjectDisposedException>(() => scope.Commit());
    }

    [Fact]
    public async Task CommitAsync_Success_MarksCompleted()
    {
        var tx = CreateFakeTransaction();
        await using var scope = new TransactionScope(tx);

        await scope.CommitAsync();

        Assert.True(scope.IsCompleted);
    }

    [Fact]
    public async Task CommitAsync_AlreadyCompleted_ThrowsTransactionException()
    {
        var tx = CreateFakeTransaction();
        await using var scope = new TransactionScope(tx);

        await scope.CommitAsync();

        var ex = await Assert.ThrowsAsync<TransactionException>(() => scope.CommitAsync());
        Assert.Contains("already been completed", ex.Message);
    }

    [Fact]
    public async Task CommitAsync_Disposed_ThrowsObjectDisposedException()
    {
        var tx = CreateFakeTransaction();
        var scope = new TransactionScope(tx);
        await scope.DisposeAsync();

        await Assert.ThrowsAsync<ObjectDisposedException>(() => scope.CommitAsync());
    }

    [Fact]
    public void Rollback_Success_MarksCompleted()
    {
        var tx = CreateFakeTransaction();
        using var scope = new TransactionScope(tx);

        scope.Rollback();

        Assert.True(scope.IsCompleted);
    }

    [Fact]
    public void Rollback_AlreadyCompleted_DoesNotThrow()
    {
        var tx = CreateFakeTransaction();
        using var scope = new TransactionScope(tx);

        scope.Commit();
        scope.Rollback(); // should not throw

        Assert.True(scope.IsCompleted);
    }

    [Fact]
    public void Rollback_Disposed_ThrowsObjectDisposedException()
    {
        var tx = CreateFakeTransaction();
        var scope = new TransactionScope(tx);
        scope.Dispose();

        Assert.Throws<ObjectDisposedException>(() => scope.Rollback());
    }

    [Fact]
    public async Task RollbackAsync_Success_MarksCompleted()
    {
        var tx = CreateFakeTransaction();
        await using var scope = new TransactionScope(tx);

        await scope.RollbackAsync();

        Assert.True(scope.IsCompleted);
    }

    [Fact]
    public async Task RollbackAsync_Disposed_ThrowsObjectDisposedException()
    {
        var tx = CreateFakeTransaction();
        var scope = new TransactionScope(tx);
        await scope.DisposeAsync();

        await Assert.ThrowsAsync<ObjectDisposedException>(() => scope.RollbackAsync());
    }

    [Fact]
    public void Dispose_UncompletedScope_AutoRollsBackAndInvokesCallback()
    {
        var tx = CreateFakeTransaction();
        bool callbackInvoked = false;
        var scope = new TransactionScope(tx, () => callbackInvoked = true);

        scope.Dispose();

        Assert.True(scope.IsDisposed);
        Assert.True(callbackInvoked);
    }

    [Fact]
    public async Task DisposeAsync_UncompletedScope_AutoRollsBackAndInvokesCallback()
    {
        var tx = CreateFakeTransaction();
        bool callbackInvoked = false;
        var scope = new TransactionScope(tx, () => callbackInvoked = true);

        await scope.DisposeAsync();

        Assert.True(scope.IsDisposed);
        Assert.True(callbackInvoked);
    }
}