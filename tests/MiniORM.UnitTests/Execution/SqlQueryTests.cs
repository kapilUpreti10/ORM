using System.Data;
using MiniORM.Attributes;
using MiniORM.Exceptions;
using MiniORM.Logging;
using MiniORM.UnitTests.Execution;
using Xunit;

namespace MiniORM.UnitTests.Execution;

public class SqlQueryTests
{
    private class TestUser
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Age { get; set; }
    }

    [Table("Users")]
    private class CustomColumnUser
    {
        [Key]
        [Column("user_id")]
        public int Id { get; set; }

        [Column("full_name")]
        public string Name { get; set; } = string.Empty;
    }

    private static (Database Db, TestLogger Logger) CreateDatabase(params (int Id, string Name, int Age)[] rows)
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
        var logger = new TestLogger();
        var db = new Database(connection, provider, logger);
        return (db, logger);
    }

    private static Database CreateCustomDatabase(params (int Id, string Name)[] rows)
    {
        var table = new DataTable("Users");
        table.Columns.Add("user_id", typeof(int));
        table.Columns.Add("full_name", typeof(string));

        foreach (var (id, name) in rows)
        {
            table.Rows.Add(id, name);
        }

        var provider = new FakeDbProvider(table);
        var connection = new FakeDbConnection(table);
        connection.Open();
        return new Database(connection, provider);
    }

    [Fact]
    public void Sql_WithValidQueryAndParameters_ReturnsMaterializedEntities()
    {
        var (db, logger) = CreateDatabase((1, "Alice", 25), (2, "Bob", 30));

        var users = db.Sql<TestUser>("SELECT * FROM Users WHERE Age > @age", new { age = 20 });

        Assert.Equal(2, users.Count);
        Assert.Equal("Alice", users[0].Name);
        Assert.Equal("Bob", users[1].Name);
        Assert.Single(logger.Entries);
        Assert.Contains("SELECT * FROM Users WHERE Age > @age", logger.Entries[0].Sql);
    }

    [Fact]
    public void Sql_WithoutParameters_ReturnsMatchingEntities()
    {
        var (db, _) = CreateDatabase((1, "Alice", 25));

        var users = db.Sql<TestUser>("SELECT * FROM Users");

        Assert.Single(users);
        Assert.Equal("Alice", users[0].Name);
    }

    [Fact]
    public void Sql_WithCustomColumnMapping_HydratesEntityCorrectly()
    {
        var db = CreateCustomDatabase((1, "Alice"));

        var users = db.Sql<CustomColumnUser>("SELECT user_id, full_name FROM Users");

        Assert.Single(users);
        Assert.Equal(1, users[0].Id);
        Assert.Equal("Alice", users[0].Name);
    }

    [Fact]
    public void Sql_NullOrEmptyQuery_ThrowsArgumentException()
    {
        var (db, _) = CreateDatabase();

        Assert.Throws<ArgumentException>(() => db.Sql<TestUser>(""));
        Assert.Throws<ArgumentException>(() => db.Sql<TestUser>("   "));
        Assert.Throws<ArgumentException>(() => db.Sql<TestUser>(null!));
    }

    [Fact]
    public async Task SqlAsync_WithValidQuery_ReturnsMaterializedEntities()
    {
        var (db, _) = CreateDatabase((1, "Alice", 25), (2, "Bob", 30));

        var users = await db.SqlAsync<TestUser>("SELECT * FROM Users WHERE Age > @age", new { age = 20 });

        Assert.Equal(2, users.Count);
        Assert.Equal("Alice", users[0].Name);
    }

    [Fact]
    public async Task SqlAsync_CanceledToken_ThrowsOperationCanceledException()
    {
        var (db, _) = CreateDatabase((1, "Alice", 25));

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            db.SqlAsync<TestUser>("SELECT * FROM Users", cancellationToken: cts.Token));
    }

    private class TestLogger : ILogger
    {
        public List<LogEntry> Entries { get; } = new();
        public bool IsEnabled { get; set; } = true;
        public void Log(LogEntry entry) => Entries.Add(entry);
    }
}
