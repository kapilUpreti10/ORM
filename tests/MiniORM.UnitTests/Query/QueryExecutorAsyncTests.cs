using System.Data;
using MiniORM.Query;
using MiniORM.UnitTests.Execution;
using Xunit;

namespace MiniORM.UnitTests.Query;

public class QueryExecutorAsyncTests
{
    private class TestUser
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Age { get; set; }
    }

    private static Database CreateDatabase(params (int Id, string Name, int Age)[] rows)
    {
        var table = new DataTable("AsyncUsers");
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
        return new Database(connection, provider);
    }

    [Fact]
    public async Task ListAsync_ReturnsAllEntities()
    {
        var db = CreateDatabase((1, "Alice", 25), (2, "Bob", 30));

        var users = await db.Query<TestUser>().ListAsync();

        Assert.Equal(2, users.Count);
        Assert.Equal("Alice", users[0].Name);
    }

    [Fact]
    public async Task ListAsync_WithWhere_FiltersEntities()
    {
        var db = CreateDatabase((1, "Alice", 25), (2, "Bob", 30), (3, "Charlie", 35));

        var users = await db.Query<TestUser>()
            .Where("Age > @age", new { age = 28 })
            .ListAsync();

        Assert.Equal(2, users.Count);
        Assert.Contains(users, u => u.Name == "Bob");
    }

    [Fact]
    public async Task ListAsync_EmptyTable_ReturnsEmptyList()
    {
        var db = CreateDatabase();

        var users = await db.Query<TestUser>().ListAsync();

        Assert.Empty(users);
    }

    [Fact]
    public async Task FirstAsync_ReturnsFirst()
    {
        var db = CreateDatabase((1, "Alice", 25), (2, "Bob", 30));

        var user = await db.Query<TestUser>().FirstAsync();

        Assert.Equal("Alice", user.Name);
    }

    [Fact]
    public async Task FirstAsync_EmptyTable_Throws()
    {
        var db = CreateDatabase();

        await Assert.ThrowsAsync<InvalidOperationException>(() => db.Query<TestUser>().FirstAsync());
    }

    [Fact]
    public async Task FirstOrDefaultAsync_ReturnsFirstOrNull()
    {
        var db = CreateDatabase((1, "Alice", 25), (2, "Bob", 30));

        var found = await db.Query<TestUser>().FirstOrDefaultAsync();
        Assert.NotNull(found);

        var emptyDb = CreateDatabase();
        var missing = await emptyDb.Query<TestUser>().FirstOrDefaultAsync();
        Assert.Null(missing);
    }

    [Fact]
    public async Task SingleAsync_WithOneResult_ReturnsEntity()
    {
        var db = CreateDatabase((1, "Alice", 25));

        var user = await db.Query<TestUser>().SingleAsync();

        Assert.Equal("Alice", user.Name);
    }

    [Fact]
    public async Task SingleAsync_MultipleResults_Throws()
    {
        var db = CreateDatabase((1, "Alice", 25), (2, "Bob", 30));

        await Assert.ThrowsAsync<InvalidOperationException>(() => db.Query<TestUser>().SingleAsync());
    }

    [Fact]
    public async Task CountAsync_ReturnsCorrectCount()
    {
        var db = CreateDatabase((1, "Alice", 25), (2, "Bob", 30), (3, "Charlie", 35));

        var count = await db.Query<TestUser>().CountAsync();

        Assert.Equal(3, count);
    }

    [Fact]
    public async Task ExistsAsync_WithRows_ReturnsTrue()
    {
        var db = CreateDatabase((1, "Alice", 25));

        var exists = await db.Query<TestUser>().ExistsAsync();

        Assert.True(exists);
    }

    [Fact]
    public async Task ExistsAsync_EmptyTable_ReturnsFalse()
    {
        var db = CreateDatabase();

        var exists = await db.Query<TestUser>().ExistsAsync();

        Assert.False(exists);
    }

    [Fact]
    public async Task ExistsAsync_WithWhere_WhenNoMatch_ReturnsFalse()
    {
        var db = CreateDatabase((1, "Alice", 25), (2, "Bob", 30));

        var exists = await db.Query<TestUser>()
            .Where("Age = @age", new { age = 99 })
            .ExistsAsync();

        Assert.False(exists);
    }

    [Fact]
    public async Task SingleOrDefaultAsync_WithOneResult_ReturnsEntity()
    {
        var db = CreateDatabase((1, "Alice", 25));

        var user = await db.Query<TestUser>().SingleOrDefaultAsync();

        Assert.NotNull(user);
        Assert.Equal("Alice", user!.Name);
    }

    [Fact]
    public async Task ListAsync_CanceledToken_ThrowsOperationCanceledException()
    {
        var db = CreateDatabase((1, "Alice", 25));
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => db.Query<TestUser>().ListAsync(cts.Token));
    }
}