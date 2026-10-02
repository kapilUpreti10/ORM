using System.Data;
using MiniORM.UnitTests.Execution;
using Xunit;

namespace MiniORM.IntegrationTests;

public class BatchOperationsIntegrationTests
{
    private class User
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Age { get; set; }
    }

    private static (Database db, DataTable table) CreateDatabase(params (int Id, string Name, int Age)[] rows)
    {
        var table = new DataTable("Users");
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
        return (new Database(connection, provider), table);
    }

    [Fact]
    public void InsertMany_SavesAllRowsToDatabase()
    {
        var (db, table) = CreateDatabase();

        var users = new List<User>
        {
            new() { Name = "User1", Age = 21 },
            new() { Name = "User2", Age = 22 },
            new() { Name = "User3", Age = 23 }
        };

        var affected = db.InsertMany(users);

        Assert.Equal(3, affected);
        Assert.Equal(3, table.Rows.Count);
    }

    [Fact]
    public void InsertMany_ThenQuery_ReturnsPersistedEntities()
    {
        var (db, _) = CreateDatabase();

        db.InsertMany(new List<User>
        {
            new() { Name = "Alice", Age = 25 },
            new() { Name = "Bob", Age = 30 }
        });

        var results = db.Query<User>()
            .Where("Age >= @age", new { age = 25 })
            .OrderBy("Name")
            .List();

        Assert.Equal(2, results.Count);
        Assert.Equal("Alice", results[0].Name);
        Assert.Equal("Bob", results[1].Name);
    }

    [Fact]
    public void UpdateMany_AppliesChangesAcrossRows()
    {
        var (db, table) = CreateDatabase(
            (1, "Alice", 25),
            (2, "Bob", 30),
            (3, "Carol", 35));

        var affected = db.UpdateMany(new List<User>
        {
            new() { Id = 1, Name = "Alice Updated", Age = 26 },
            new() { Id = 3, Name = "Carol Updated", Age = 36 }
        });

        Assert.Equal(2, affected);
        Assert.Equal("Alice Updated", table.Rows[0]["Name"]);
        Assert.Equal("Bob", table.Rows[1]["Name"]);
        Assert.Equal("Carol Updated", table.Rows[2]["Name"]);
    }

    [Fact]
    public void DeleteMany_RemovesOnlyTargetedRows()
    {
        var (db, table) = CreateDatabase(
            (1, "Alice", 25),
            (2, "Bob", 30),
            (3, "Carol", 35));

        var affected = db.DeleteMany(new List<User>
        {
            new() { Id = 1, Name = "Alice", Age = 25 },
            new() { Id = 2, Name = "Bob", Age = 30 }
        });

        Assert.Equal(2, affected);
        Assert.Single(table.Rows);
        Assert.Equal("Carol", table.Rows[0]["Name"]);
    }

    [Fact]
    public async Task BatchOperations_SyncAndAsyncAgree()
    {
        var (db, table) = CreateDatabase();

        await db.InsertManyAsync(new List<User>
        {
            new() { Name = "User1", Age = 21 },
            new() { Name = "User2", Age = 22 }
        });

        var updated = await db.UpdateManyAsync(new List<User>
        {
            new() { Id = 1, Name = "User1 Updated", Age = 21 }
        });

        var deleted = await db.DeleteManyAsync(new List<User>
        {
            new() { Id = 2, Name = "User2", Age = 22 }
        });

        Assert.Equal(1, updated);
        Assert.Equal(1, deleted);
        Assert.Equal(1, table.Rows.Count);
        Assert.Equal("User1 Updated", table.Rows[0]["Name"]);
    }

    [Fact]
    public void BatchOperations_InsideTransaction_SeeAllChanges()
    {
        var (db, table) = CreateDatabase();

        using (var tx = db.BeginTransaction())
        {
            db.InsertMany(new List<User>
            {
                new() { Name = "User1", Age = 21 },
                new() { Name = "User2", Age = 22 }
            });
            tx.Commit();
        }

        Assert.Equal(2, table.Rows.Count);
    }
}