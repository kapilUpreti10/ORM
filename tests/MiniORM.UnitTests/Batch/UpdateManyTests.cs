using System.Data;
using MiniORM.UnitTests.Execution;
using Xunit;

namespace MiniORM.UnitTests.Batch;

public class UpdateManyTests
{
    private class TestUser
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Age { get; set; }
        public string Email { get; set; } = string.Empty;
    }

    private static (Database db, DataTable table) CreateDatabase(params (int Id, string Name, int Age, string Email)[] rows)
    {
        var table = new DataTable("UpdateManyUsers");
        table.Columns.Add("Id", typeof(int));
        table.Columns.Add("Name", typeof(string));
        table.Columns.Add("Age", typeof(int));
        table.Columns.Add("Email", typeof(string));

        foreach (var (id, name, age, email) in rows)
        {
            table.Rows.Add(id, name, age, email);
        }

        var provider = new FakeDbProvider(table);
        var connection = new FakeDbConnection(table);
        connection.Open();
        var db = new Database(connection, provider);
        return (db, table);
    }

    [Fact]
    public void UpdateMany_UpdatesAllRows()
    {
        var (db, table) = CreateDatabase(
            (1, "Alice", 25, "alice@example.com"),
            (2, "Bob", 30, "bob@example.com"),
            (3, "Carol", 35, "carol@example.com"));

        var users = new List<TestUser>
        {
            new() { Id = 1, Name = "Alice Updated", Age = 26, Email = "alice2@example.com" },
            new() { Id = 2, Name = "Bob Updated", Age = 31, Email = "bob2@example.com" }
        };

        var affected = db.UpdateMany(users);

        Assert.Equal(2, affected);
        Assert.Equal("Alice Updated", table.Rows[0]["Name"]);
        Assert.Equal(26, table.Rows[0]["Age"]);
        Assert.Equal("Bob Updated", table.Rows[1]["Name"]);
        Assert.Equal("Carol", table.Rows[2]["Name"]);
        Assert.Equal(35, table.Rows[2]["Age"]);
    }

    [Fact]
    public void UpdateMany_ReturnsZeroForEmptyCollection()
    {
        var (db, table) = CreateDatabase((1, "Alice", 25, "alice@example.com"));

        var affected = db.UpdateMany(Array.Empty<TestUser>());

        Assert.Equal(0, affected);
        Assert.Equal("Alice", table.Rows[0]["Name"]);
    }

    [Fact]
    public async Task UpdateManyAsync_UpdatesAllRows()
    {
        var (db, table) = CreateDatabase(
            (1, "Alice", 25, "alice@example.com"),
            (2, "Bob", 30, "bob@example.com"));

        var users = new List<TestUser>
        {
            new() { Id = 1, Name = "Alice Updated", Age = 26, Email = "alice2@example.com" },
            new() { Id = 2, Name = "Bob Updated", Age = 31, Email = "bob2@example.com" }
        };

        var affected = await db.UpdateManyAsync(users);

        Assert.Equal(2, affected);
        Assert.Equal("Alice Updated", table.Rows[0]["Name"]);
        Assert.Equal("Bob Updated", table.Rows[1]["Name"]);
    }

    [Fact]
    public void UpdateMany_OnlyChangesNonKeyColumns()
    {
        var (db, table) = CreateDatabase((1, "Alice", 25, "alice@example.com"));

        var affected = db.UpdateMany(new[] { new TestUser { Id = 1, Name = "Alice New", Age = 99, Email = "new@example.com" } });

        Assert.Equal(1, affected);
        Assert.Equal(1, table.Rows[0]["Id"]);
        Assert.Equal("Alice New", table.Rows[0]["Name"]);
        Assert.Equal(99, table.Rows[0]["Age"]);
    }
}
