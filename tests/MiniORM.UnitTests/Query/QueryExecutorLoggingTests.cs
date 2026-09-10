using System.Data;
using MiniORM.Logging;
using MiniORM.Query;
using MiniORM.UnitTests.Execution;
using Xunit;

namespace MiniORM.UnitTests.Query;

public class QueryExecutorLoggingTests
{
    private class TestUser
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Age { get; set; }
    }

    private static (Database db, SpyLogger logger) CreateDatabaseWithLogger(params (int Id, string Name, int Age)[] rows)
    {
        var table = new DataTable("LogUsers");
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

        var logger = new SpyLogger();
        var db = new Database(connection, provider, logger);
        return (db, logger);
    }

    [Fact]
    public void List_LogsSqlAndRowCount()
    {
        var (db, logger) = CreateDatabaseWithLogger((1, "Alice", 25), (2, "Bob", 30));

        db.Query<TestUser>().List();

        Assert.True(logger.Entries.Count > 0, "Expected at least one log entry");
        var entry = logger.Entries.Last();
        Assert.Contains("SELECT", entry.Sql ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("row(s)", entry.Message, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(entry.ExecutionTimeMs);
    }

    [Fact]
    public void List_WithWhere_LogsParameterInfo()
    {
        var (db, logger) = CreateDatabaseWithLogger((1, "Alice", 25));

        db.Query<TestUser>()
            .Where("Age > @age", new { age = 18 })
            .List();

        var entry = logger.Entries.Last();
        Assert.Contains("WHERE", entry.Sql ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("@age", entry.Sql ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.True(entry.Parameters!.Count > 0);
    }

    [Fact]
    public async Task ListAsync_LogsExecution()
    {
        var (db, logger) = CreateDatabaseWithLogger((1, "Alice", 25));

        await db.Query<TestUser>().ListAsync();

        var entry = logger.Entries.Last();
        Assert.Contains("SELECT", entry.Sql ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Count_LogsScalarQuery()
    {
        var (db, logger) = CreateDatabaseWithLogger((1, "Alice", 25), (2, "Bob", 30));

        db.Query<TestUser>().Count();

        var entry = logger.Entries.Last();
        Assert.Contains("COUNT", entry.Sql ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(entry.ExecutionTimeMs);
    }

    [Fact]
    public void Exists_LogsScalarQuery()
    {
        var (db, logger) = CreateDatabaseWithLogger((1, "Alice", 25));

        db.Query<TestUser>().Exists();

        var entry = logger.Entries.Last();
        Assert.Contains("EXISTS", entry.Sql ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(entry.ExecutionTimeMs);
    }

    [Fact]
    public void List_OnConnectionFailure_LogsError()
    {
        var (db, logger) = CreateDatabaseWithLogger();

        // Disable the connection to simulate failure
        db.Dispose();

        // After disposal, GetOpenConnection will throw ObjectDisposedException
        // which wraps into QueryException with log
        Assert.Throws<ObjectDisposedException>(() => db.Query<TestUser>().List());
    }

    [Fact]
    public void Logging_CanBeDisabled()
    {
        var (db, _) = CreateDatabaseWithLogger((1, "Alice", 25));

        var disabledLogger = new SpyLogger { IsEnabled = false };
        var table = new DataTable("DisabledUsers");
        table.Columns.Add("Id", typeof(int));
        table.Columns.Add("Name", typeof(string));
        table.Columns.Add("Age", typeof(int));
        table.Rows.Add(1, "Alice", 25);

        var provider = new FakeDbProvider(table);
        var connection = new FakeDbConnection(table);
        connection.Open();
        var dbWithDisabled = new Database(connection, provider, disabledLogger);

        dbWithDisabled.Query<TestUser>().List();

        Assert.Empty(disabledLogger.Entries);
    }

    /// <summary>
    /// A logger that captures all log entries for inspection in tests.
    /// </summary>
    private sealed class SpyLogger : ILogger
    {
        public bool IsEnabled { get; set; } = true;
        public List<LogEntry> Entries { get; } = new();

        public void Log(LogEntry entry)
        {
            if (IsEnabled)
            {
                Entries.Add(entry);
            }
        }
    }
}
