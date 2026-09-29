using System.Data;
using MiniORM.Exceptions;
using MiniORM.Logging;
using MiniORM.UnitTests.Execution;
using Xunit;

namespace MiniORM.UnitTests.Execution;

public class SqlCommandTests
{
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

    [Fact]
    public void Execute_UpdateCommand_ReturnsRowsAffected()
    {
        var (db, logger) = CreateDatabase((1, "Alice", 25), (2, "Bob", 30));

        var affected = db.Execute("UPDATE Users SET Age = @age WHERE Id = @id", new { age = 26, id = 1 });

        Assert.Equal(1, affected);
        Assert.Single(logger.Entries);
        Assert.Contains("UPDATE Users SET Age = @age WHERE Id = @id", logger.Entries[0].Sql);
    }

    [Fact]
    public void Execute_DeleteCommand_ReturnsRowsAffected()
    {
        var (db, _) = CreateDatabase((1, "Alice", 25), (2, "Bob", 30));

        var affected = db.Execute("DELETE FROM Users WHERE Id = @id", new { id = 2 });

        Assert.Equal(1, affected);
    }

    [Fact]
    public void Execute_NullOrEmptyCommand_ThrowsArgumentException()
    {
        var (db, _) = CreateDatabase();

        Assert.Throws<ArgumentException>(() => db.Execute(""));
        Assert.Throws<ArgumentException>(() => db.Execute("   "));
        Assert.Throws<ArgumentException>(() => db.Execute(null!));
    }

    [Fact]
    public async Task ExecuteAsync_UpdateCommand_ReturnsRowsAffected()
    {
        var (db, _) = CreateDatabase((1, "Alice", 25));

        var affected = await db.ExecuteAsync("UPDATE Users SET Age = @age WHERE Id = @id", new { age = 26, id = 1 });

        Assert.Equal(1, affected);
    }

    [Fact]
    public async Task ExecuteAsync_CanceledToken_ThrowsOperationCanceledException()
    {
        var (db, _) = CreateDatabase((1, "Alice", 25));

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            db.ExecuteAsync("UPDATE Users SET Age = 26 WHERE Id = 1", cancellationToken: cts.Token));
    }

    private class TestLogger : ILogger
    {
        public List<LogEntry> Entries { get; } = new();
        public bool IsEnabled { get; set; } = true;
        public void Log(LogEntry entry) => Entries.Add(entry);
    }
}
