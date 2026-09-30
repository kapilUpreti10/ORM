using System.Data;
using MiniORM.UnitTests.Execution;
using Xunit;

namespace MiniORM.UnitTests.Batch;

public class DeleteManyTests
{
    private class TestUser
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Age { get; set; }
    }

    private static (Database db, DataTable table) CreateDatabase(params (int Id, string Name, int Age)[] rows)
    {
        var table = new DataTable("DeleteManyUsers");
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
    public void DeleteMany_DeletesAllRows()
    {
        var (db, table) = CreateDatabase(
            (1, "Alice", 25),
            (2, "Bob", 30),
            (3, "Carol", 35));

        var users = new List<TestUser>
        {
            new() { Id = 1, Name = "Alice", Age = 25 },
            new() { Id = 2, Name = "Bob", Age = 30 }
        };

        var affected = db.DeleteMany(users);

        Assert.Equal(2, affected);
        Assert.Single(table.Rows);
        Assert.Equal("Carol", table.Rows[0]["Name"]);
    }

    [Fact]
    public void DeleteMany_ReturnsZeroForEmptyCollection()
    {
        var (db, table) = CreateDatabase((1, "Alice", 25));

        var affected = db.DeleteMany(Array.Empty<TestUser>());

        Assert.Equal(0, affected);
        Assert.Single(table.Rows);
    }

    [Fact]
    public async Task DeleteManyAsync_DeletesAllRows()
    {
        var (db, table) = CreateDatabase(
            (1, "Alice", 25),
            (2, "Bob", 30),
            (3, "Carol", 35));

        var users = new List<TestUser>
        {
            new() { Id = 1, Name = "Alice", Age = 25 },
            new() { Id = 3, Name = "Carol", Age = 35 }
        };

        var affected = await db.DeleteManyAsync(users);

        Assert.Equal(2, affected);
        Assert.Single(table.Rows);
        Assert.Equal("Bob", table.Rows[0]["Name"]);
    }

    [Fact]
    public void DeleteMany_MatchesByPrimaryKey()
    {
        var (db, table) = CreateDatabase(
            (1, "Alice", 25),
            (2, "Bob", 30));

        var affected = db.DeleteMany(new[] { new TestUser { Id = 2, Name = "Bob", Age = 30 } });

        Assert.Equal(1, affected);
        Assert.Single(table.Rows);
        Assert.Equal("Alice", table.Rows[0]["Name"]);
    }
}
