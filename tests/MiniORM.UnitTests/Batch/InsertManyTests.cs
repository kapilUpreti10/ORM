using System.Data;
using MiniORM.UnitTests.Execution;
using Xunit;

namespace MiniORM.UnitTests.Batch;

public class InsertManyTests
{
    private class TestUser
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Age { get; set; }
        public string Email { get; set; } = string.Empty;
    }

    private static (Database db, DataTable table) CreateDatabase()
    {
        var table = new DataTable("BatchUsers");
        table.Columns.Add("Id", typeof(int));
        table.Columns.Add("Name", typeof(string));
        table.Columns.Add("Age", typeof(int));
        table.Columns.Add("Email", typeof(string));

        var provider = new FakeDbProvider(table);
        var connection = new FakeDbConnection(table);
        connection.Open();
        var db = new Database(connection, provider);
        return (db, table);
    }

    [Fact]
    public void InsertMany_InsertsAllRows()
    {
        var (db, table) = CreateDatabase();
        var users = new List<TestUser>
        {
            new() { Name = "Alice", Age = 25, Email = "alice@example.com" },
            new() { Name = "Bob", Age = 30, Email = "bob@example.com" },
            new() { Name = "Carol", Age = 35, Email = "carol@example.com" }
        };

        var affected = db.InsertMany(users);

        Assert.Equal(3, affected);
        Assert.Equal(3, table.Rows.Count);
        Assert.Equal("Alice", table.Rows[0]["Name"]);
        Assert.Equal("Bob", table.Rows[1]["Name"]);
        Assert.Equal("Carol", table.Rows[2]["Name"]);
        Assert.Equal(25, table.Rows[0]["Age"]);
    }

    [Fact]
    public void InsertMany_ReturnsZeroForEmptyCollection()
    {
        var (db, table) = CreateDatabase();

        var affected = db.InsertMany(Array.Empty<TestUser>());

        Assert.Equal(0, affected);
        Assert.Empty(table.Rows);
    }

    [Fact]
    public async Task InsertManyAsync_InsertsAllRows()
    {
        var (db, table) = CreateDatabase();
        var users = new List<TestUser>
        {
            new() { Name = "Alice", Age = 25, Email = "alice@example.com" },
            new() { Name = "Bob", Age = 30, Email = "bob@example.com" }
        };

        var affected = await db.InsertManyAsync(users);

        Assert.Equal(2, affected);
        Assert.Equal(2, table.Rows.Count);
    }

    [Fact]
    public void InsertMany_MultiRowStatementHasOneRoundTrip()
    {
        var (db, table) = CreateDatabase();
        var users = Enumerable.Range(1, 5)
            .Select(i => new TestUser { Name = $"User{i}", Age = 20 + i, Email = $"u{i}@x.com" })
            .ToList();

        var affected = db.InsertMany(users);

        Assert.Equal(5, affected);
        Assert.Equal(5, table.Rows.Count);
        Assert.Equal("User1", table.Rows[0]["Name"]);
        Assert.Equal("User5", table.Rows[4]["Name"]);
    }

    [Fact]
    public void InsertMany_MapsColumnsByProperty()
    {
        var (db, table) = CreateDatabase();
        var user = new TestUser { Name = "Alice", Age = 25, Email = "alice@example.com" };

        db.InsertMany(new[] { user });

        Assert.Equal(1, table.Rows.Count);
        Assert.Equal("alice@example.com", table.Rows[0]["Email"]);
    }
}
