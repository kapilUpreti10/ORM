using System.Data;
using MiniORM.Exceptions;
using MiniORM.UnitTests.Execution;
using Xunit;

namespace MiniORM.UnitTests.Transactions;

public class DatabaseTransactionTests
{
    private static Database CreateDatabase()
    {
        var table = new DataTable("TestEntities");
        table.Columns.Add("Id", typeof(int));
        table.Columns.Add("Name", typeof(string));

        var provider = new FakeDbProvider(table);
        var connection = new FakeDbConnection(table);
        connection.Open();
        return new Database(connection, provider);
    }

    [Fact]
    public void Transaction_NullAction_ThrowsArgumentNullException()
    {
        using var db = CreateDatabase();
        Assert.Throws<ArgumentNullException>(() => db.Transaction(null!));
    }

    [Fact]
    public async Task TransactionAsync_NullAction_ThrowsArgumentNullException()
    {
        using var db = CreateDatabase();
        await Assert.ThrowsAsync<ArgumentNullException>(() => db.TransactionAsync(null!));
    }

    [Fact]
    public void Transaction_Nested_ThrowsTransactionException()
    {
        using var db = CreateDatabase();
        db.Transaction(() =>
        {
            var ex = Assert.Throws<TransactionException>(() => db.Transaction(() => { }));
            Assert.Contains("Nested transactions are not supported", ex.Message);
        });
    }

    [Fact]
    public async Task TransactionAsync_Nested_ThrowsTransactionException()
    {
        using var db = CreateDatabase();
        await db.TransactionAsync(async () =>
        {
            var ex = await Assert.ThrowsAsync<TransactionException>(() => db.TransactionAsync(() => Task.CompletedTask));
            Assert.Contains("Nested transactions are not supported", ex.Message);
        });
    }

    [Fact]
    public void BeginTransaction_Nested_ThrowsTransactionException()
    {
        using var db = CreateDatabase();
        using var tx1 = db.BeginTransaction();
        var ex = Assert.Throws<TransactionException>(() => db.BeginTransaction());
        Assert.Contains("Nested transactions are not supported", ex.Message);
    }

    [Fact]
    public async Task BeginTransactionAsync_Nested_ThrowsTransactionException()
    {
        using var db = CreateDatabase();
        await using var tx1 = await db.BeginTransactionAsync();
        var ex = await Assert.ThrowsAsync<TransactionException>(() => db.BeginTransactionAsync());
        Assert.Contains("Nested transactions are not supported", ex.Message);
    }

    [Fact]
    public void Transaction_ExceptionInAction_RethrowsAndResetsTransactionContext()
    {
        using var db = CreateDatabase();

        Assert.Throws<InvalidOperationException>(() =>
        {
            db.Transaction(() =>
            {
                throw new InvalidOperationException("Failure inside transaction.");
            });
        });

        Assert.Null(db.CurrentTransaction);
    }

    [Fact]
    public async Task TransactionAsync_ExceptionInAction_RethrowsAndResetsTransactionContext()
    {
        using var db = CreateDatabase();

        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await db.TransactionAsync(() => throw new InvalidOperationException("Async failure inside transaction."));
        });

        Assert.Null(db.CurrentTransaction);
    }

    [Fact]
    public void BeginTransaction_ManualCommit_ClearsCurrentTransaction()
    {
        using var db = CreateDatabase();
        using (var scope = db.BeginTransaction())
        {
            Assert.NotNull(db.CurrentTransaction);
            scope.Commit();
        }

        Assert.Null(db.CurrentTransaction);
    }

    [Fact]
    public async Task BeginTransactionAsync_ManualCommit_ClearsCurrentTransaction()
    {
        using var db = CreateDatabase();
        await using (var scope = await db.BeginTransactionAsync())
        {
            Assert.NotNull(db.CurrentTransaction);
            await scope.CommitAsync();
        }

        Assert.Null(db.CurrentTransaction);
    }
}