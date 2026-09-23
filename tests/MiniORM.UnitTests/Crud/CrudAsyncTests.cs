using System.Data;
using MiniORM.UnitTests.Execution;
using Xunit;

namespace MiniORM.UnitTests.Crud;

public class CrudAsyncTests
{
    private class TestUser
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Age { get; set; }
    }

    private static (Database db, DataTable table) CreateDatabase(params (int Id, string Name, int Age)[] rows)
    {
        var table = new DataTable("AsyncCrudUsers");
        table.Columns.Add("Id", typeof(int));
        table.Columns.Add("Name", typeof(string));
        table.Columns.Add("Age", typeof(int));

        foreach (var (id, name, age) in rows)
        {
            table.Rows.Add(id, name, age);
        }

        var provider = new FakeDbProvider(table);
        var connection = new FakeDbConnection(table);
        connection.Open();
        var db = new Database(connection, provider);
        return (db, table);
    }

    [Fact]
    public async Task InsertAsync_AddsRowAndAssignsIdentity()
    {
        var (db, table) = CreateDatabase();
        var user = new TestUser { Name = "Alice", Age = 25 };

        await db.InsertAsync(user);

        Assert.Equal(1, user.Id);
        Assert.Equal(1, table.Rows.Count);
        Assert.Equal("Alice", table.Rows[0]["Name"]);
    }

    [Fact]
    public async Task GetAsync_ReturnsEntity()
    {
        var (db, _) = CreateDatabase((1, "Alice", 25));

        var user = await db.GetAsync<TestUser>(1);

        Assert.NotNull(user);
        Assert.Equal("Alice", user!.Name);
        Assert.Equal(25, user.Age);
    }

    [Fact]
    public async Task GetAsync_MissingId_ReturnsNull()
    {
        var (db, _) = CreateDatabase((1, "Alice", 25));

        var user = await db.GetAsync<TestUser>(99);

        Assert.Null(user);
    }

    [Fact]
    public async Task UpdateAsync_UpdatesRow()
    {
        var (db, table) = CreateDatabase((1, "Alice", 25));

        var updated = await db.UpdateAsync(new TestUser { Id = 1, Name = "Alice Updated", Age = 26 });

        Assert.True(updated);
        Assert.Equal("Alice Updated", table.Rows[0]["Name"]);
        Assert.Equal(26, table.Rows[0]["Age"]);
    }

    [Fact]
    public async Task DeleteAsync_ById_RemovesRow()
    {
        var (db, table) = CreateDatabase((1, "Alice", 25));

        var deleted = await db.DeleteAsync<TestUser>(1);

        Assert.True(deleted);
        Assert.Equal(0, table.Rows.Count);
    }

    [Fact]
    public async Task DeleteAsync_ByEntity_RemovesRow()
    {
        var (db, table) = CreateDatabase((1, "Alice", 25));

        var deleted = await db.DeleteAsync(new TestUser { Id = 1, Name = "Alice", Age = 25 });

        Assert.True(deleted);
        Assert.Equal(0, table.Rows.Count);
    }

    [Fact]
    public async Task FullCrudCycleAsync_WorksEndToEnd()
    {
        var (db, table) = CreateDatabase();

        var user = new TestUser { Name = "Charlie", Age = 30 };
        await db.InsertAsync(user);
        Assert.Equal(1, user.Id);

        var fetched = await db.GetAsync<TestUser>(user.Id);
        Assert.NotNull(fetched);
        Assert.Equal("Charlie", fetched!.Name);

        fetched.Name = "Charlie Brown";
        var updated = await db.UpdateAsync(fetched);
        Assert.True(updated);

        var reFetched = await db.GetAsync<TestUser>(user.Id);
        Assert.Equal("Charlie Brown", reFetched!.Name);

        var deleted = await db.DeleteAsync<TestUser>(user.Id);
        Assert.True(deleted);

        var emptyFetch = await db.GetAsync<TestUser>(user.Id);
        Assert.Null(emptyFetch);
        Assert.Equal(0, table.Rows.Count);
    }

    [Fact]
    public async Task GetAsync_CanceledToken_ThrowsOperationCanceledException()
    {
        var (db, _) = CreateDatabase((1, "Alice", 25));
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => db.GetAsync<TestUser>(1, cts.Token));
    }

    [Fact]
    public async Task InsertAsync_CanceledToken_ThrowsOperationCanceledException()
    {
        var (db, _) = CreateDatabase();
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => db.InsertAsync(new TestUser { Name = "Test" }, cts.Token));
    }
}