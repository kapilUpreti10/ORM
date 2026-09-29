using System.Data;
using MiniORM.UnitTests.Execution;
using Xunit;

namespace MiniORM.IntegrationTests;

public class ProjectionAndRawSqlIntegrationTests
{
    private class User
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Age { get; set; }
    }

    private class UserOrderDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Total { get; set; }
    }

    private static Database CreateDatabase(params (int Id, string Name, int Age)[] rows)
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
        return new Database(connection, provider);
    }

    [Fact]
    public void Sql_InsideTransaction_ReadsUpdatedValues()
    {
        var db = CreateDatabase((1, "Alice", 25));

        using var tx = db.BeginTransaction();
        db.Execute("UPDATE Users SET Age = @age WHERE Id = @id", new { age = 26, id = 1 });

        var users = db.Sql<User>("SELECT * FROM Users WHERE Id = @id", new { id = 1 });
        Assert.Single(users);
        Assert.Equal(26, users[0].Age);

        tx.Commit();
    }

    [Fact]
    public async Task SqlAsync_InsideTransactionAsync_ReadsUpdatedValues()
    {
        var db = CreateDatabase((1, "Alice", 25));

        await using var tx = await db.BeginTransactionAsync();
        await db.ExecuteAsync("UPDATE Users SET Age = @age WHERE Id = @id", new { age = 30, id = 1 });

        var users = await db.SqlAsync<User>("SELECT * FROM Users WHERE Id = @id", new { id = 1 });
        Assert.Single(users);
        Assert.Equal(30, users[0].Age);

        await tx.CommitAsync();
    }

    [Fact]
    public void Execute_UpdatesRowsInDatabase()
    {
        var db = CreateDatabase((1, "Alice", 25));

        var affected = db.Execute("UPDATE Users SET Age = @age WHERE Id = @id", new { age = 35, id = 1 });

        Assert.Equal(1, affected);
        var user = db.Get<User>(1);
        Assert.NotNull(user);
        Assert.Equal(35, user!.Age);
    }

    [Fact]
    public void Sql_MappingToCustomDto_HydratesMatchingProperties()
    {
        var db = CreateDatabase((1, "Alice", 25));

        var dtos = db.Sql<UserOrderDto>("SELECT Id, Name FROM Users");
        Assert.Single(dtos);
        Assert.Equal(1, dtos[0].Id);
        Assert.Equal("Alice", dtos[0].Name);
        Assert.Equal(0m, dtos[0].Total);
    }
}
