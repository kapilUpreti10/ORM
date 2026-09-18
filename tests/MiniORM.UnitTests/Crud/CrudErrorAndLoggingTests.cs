using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using MiniORM.Exceptions;
using MiniORM.Logging;
using MiniORM.UnitTests.Execution;
using Xunit;

namespace MiniORM.UnitTests.Crud;

public class CrudErrorAndLoggingTests
{
    private class TestUser
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Age { get; set; }
    }

    private class ThrowingCommand : DbCommand
    {
        private string _commandText = string.Empty;

        [AllowNull]
        public override string CommandText
        {
            get => _commandText;
            set => _commandText = value ?? string.Empty;
        }

        public override int CommandTimeout { get; set; }
        public override CommandType CommandType { get; set; }
        public override bool DesignTimeVisible { get; set; }
        public override UpdateRowSource UpdatedRowSource { get; set; }
        protected override DbConnection? DbConnection { get; set; }
        protected override DbParameterCollection DbParameterCollection { get; } = new FakeDbParameterCollection();
        protected override DbTransaction? DbTransaction { get; set; }

        public override void Cancel() { }
        public override void Prepare() { }
        public override int ExecuteNonQuery() => throw new FakeDbException("db error");
        public override object? ExecuteScalar() => throw new FakeDbException("db error");
        protected override DbParameter CreateDbParameter() => new FakeDbParameter();
        protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior) => throw new FakeDbException("db error");
    }

    private class ThrowingConnection : DbConnection
    {
        private ConnectionState _state = ConnectionState.Open;

        [AllowNull]
        public override string ConnectionString { get; set; } = string.Empty;
        public override string Database => "Throwing";
        public override string DataSource => "InMemory";
        public override string ServerVersion => "1.0";
        public override ConnectionState State => _state;

        public override void Open() => _state = ConnectionState.Open;
        public override void Close() => _state = ConnectionState.Closed;
        public override void ChangeDatabase(string databaseName) { }
        protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) => new FakeDbTransaction(this);
        protected override DbCommand CreateDbCommand() => new ThrowingCommand();
    }

    private static Database CreateThrowingDatabase()
    {
        var table = new DataTable("ThrowUsers");
        table.Columns.Add("Id", typeof(int));
        table.Columns.Add("Name", typeof(string));
        table.Columns.Add("Age", typeof(int));

        var provider = new FakeDbProvider(table);
        var connection = new ThrowingConnection();
        connection.Open();
        return new Database(connection, provider);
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
    public void Insert_WhenDbThrows_WrapsInDatabaseException()
    {
        var db = CreateThrowingDatabase();

        var ex = Assert.Throws<DatabaseException>(() => db.Insert(new TestUser { Name = "Alice", Age = 25 }));

        Assert.Contains("insert", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(ex.InnerException);
    }

    [Fact]
    public async Task InsertAsync_WhenDbThrows_WrapsInDatabaseException()
    {
        var db = CreateThrowingDatabase();

        var ex = await Assert.ThrowsAsync<DatabaseException>(() => db.InsertAsync(new TestUser { Name = "Alice", Age = 25 }));

        Assert.NotNull(ex.InnerException);
    }

    [Fact]
    public void Get_WhenDbThrows_WrapsInDatabaseException()
    {
        var db = CreateThrowingDatabase();

        var ex = Assert.Throws<DatabaseException>(() => db.Get<TestUser>(1));

        Assert.Contains("load", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(ex.InnerException);
    }

    [Fact]
    public void Update_WhenDbThrows_WrapsInDatabaseException()
    {
        var db = CreateThrowingDatabase();

        var ex = Assert.Throws<DatabaseException>(() => db.Update(new TestUser { Id = 1, Name = "Alice", Age = 25 }));

        Assert.Contains("update", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(ex.InnerException);
    }

    [Fact]
    public void Delete_WhenDbThrows_WrapsInDatabaseException()
    {
        var db = CreateThrowingDatabase();

        var ex = Assert.Throws<DatabaseException>(() => db.Delete<TestUser>(1));

        Assert.Contains("delete", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(ex.InnerException);
    }

    [Fact]
    public void Insert_LogsOperationWithTiming()
    {
        var (db, logger) = CreateDatabaseWithLogger();

        db.Insert(new TestUser { Name = "Alice", Age = 25 });

        Assert.True(logger.Entries.Count > 0);
        var entry = logger.Entries.Last();
        Assert.Contains("INSERT INTO", entry.Sql ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(entry.ExecutionTimeMs);
    }

    [Fact]
    public void Get_LogsOperationWithTiming()
    {
        var (db, logger) = CreateDatabaseWithLogger((1, "Alice", 25));

        db.Get<TestUser>(1);

        var entry = logger.Entries.Last();
        Assert.Contains("SELECT", entry.Sql ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(entry.ExecutionTimeMs);
    }

    [Fact]
    public void Update_LogsOperationWithTiming()
    {
        var (db, logger) = CreateDatabaseWithLogger((1, "Alice", 25));

        db.Update(new TestUser { Id = 1, Name = "Alice Smith", Age = 26 });

        var entry = logger.Entries.Last();
        Assert.Contains("UPDATE", entry.Sql ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(entry.ExecutionTimeMs);
    }

    [Fact]
    public void Delete_LogsOperationWithTiming()
    {
        var (db, logger) = CreateDatabaseWithLogger((1, "Alice", 25));

        db.Delete<TestUser>(1);

        var entry = logger.Entries.Last();
        Assert.Contains("DELETE", entry.Sql ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(entry.ExecutionTimeMs);
    }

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

    private sealed class FakeDbException : DbException
    {
        public FakeDbException(string message) : base(message) { }
    }
}