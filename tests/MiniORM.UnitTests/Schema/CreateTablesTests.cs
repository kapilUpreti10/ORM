using System.Data;
using MiniORM.Logging;
using MiniORM.UnitTests.Execution;

namespace MiniORM.UnitTests.Schema;

public class CreateTablesTests
{
    private class User
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int? Age { get; set; }
    }

    private static (Database Db, DataTable Table, TestLogger Logger) CreateDatabase()
    {
        var table = new DataTable("Users");
        var provider = new FakeDbProvider(table);
        var connection = new FakeDbConnection(table);
        connection.Open();
        var logger = new TestLogger();
        var db = new Database(connection, provider, logger);
        return (db, table, logger);
    }

    [Fact]
    public void CreateTables_AddsColumnsToTable()
    {
        var (db, table, _) = CreateDatabase();

        db.CreateTables(typeof(User));

        Assert.True(table.Columns.Contains("Id"));
        Assert.True(table.Columns.Contains("Name"));
        Assert.True(table.Columns.Contains("Age"));
    }

    [Fact]
    public void CreateTables_MapsClrTypesToDataColumnTypes()
    {
        var (db, table, _) = CreateDatabase();

        db.CreateTables(typeof(User));

        Assert.Equal(typeof(int), table.Columns["Id"].DataType);
        Assert.Equal(typeof(string), table.Columns["Name"].DataType);
        Assert.Equal(typeof(int), table.Columns["Age"].DataType);
    }

    [Fact]
    public void CreateTables_LogsGeneratedDdl()
    {
        var (db, _, logger) = CreateDatabase();

        db.CreateTables(typeof(User));

        var entry = Assert.Single(logger.Entries);
        Assert.Contains("Created 1 table(s).", entry.Message);
        Assert.Contains("CREATE TABLE [Users]", entry.Sql);
        Assert.Contains("[Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY", entry.Sql);
    }

    [Fact]
    public void CreateTables_IsIdempotent_WhenCalledTwice()
    {
        var (db, table, _) = CreateDatabase();

        db.CreateTables(typeof(User));
        db.CreateTables(typeof(User));

        Assert.Equal(3, table.Columns.Count);
    }

    [Fact]
    public async Task CreateTablesAsync_AddsColumnsToTable()
    {
        var (db, table, logger) = CreateDatabase();

        await db.CreateTablesAsync(new[] { typeof(User) });

        Assert.True(table.Columns.Contains("Id"));
        Assert.Contains("Created 1 table(s).", Assert.Single(logger.Entries).Message);
    }

    [Fact]
    public void CreateTables_NoEntityTypes_Throws()
    {
        var (db, _, _) = CreateDatabase();

        Assert.Throws<ArgumentException>(() => db.CreateTables());
    }

    [Fact]
    public void CreateTables_AbstractType_Throws()
    {
        var (db, _, _) = CreateDatabase();

        Assert.Throws<ArgumentException>(() => db.CreateTables(typeof(AbstractEntity)));
    }

    [Fact]
    public void CreateTables_StructType_Throws()
    {
        var (db, _, _) = CreateDatabase();

        Assert.Throws<ArgumentException>(() => db.CreateTables(typeof(int)));
    }

    [Fact]
    public async Task CreateTablesAsync_NoEntityTypes_Throws()
    {
        var (db, _, _) = CreateDatabase();

        await Assert.ThrowsAsync<ArgumentException>(() => db.CreateTablesAsync(Array.Empty<Type>()));
    }

    private abstract class AbstractEntity
    {
        public int Id { get; set; }
    }

    private class TestLogger : ILogger
    {
        public List<LogEntry> Entries { get; } = new();
        public bool IsEnabled { get; set; } = true;
        public void Log(LogEntry entry) => Entries.Add(entry);
    }
}