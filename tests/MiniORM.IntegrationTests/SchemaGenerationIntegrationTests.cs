using System.Data;
using MiniORM.Configuration;
using MiniORM.Logging;
using MiniORM.UnitTests.Execution;
using Xunit;

namespace MiniORM.IntegrationTests;

[Collection("ConfigurationState")]
public class SchemaGenerationIntegrationTests : IDisposable
{
    private class Product
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public int? DiscountPercent { get; set; }
    }

    public void Dispose()
    {
        DatabaseConfiguration.ClearConfigurations();
    }

    private static (Database db, DataTable table, TestLogger logger) CreateDatabase()
    {
        var table = new DataTable("Products");
        var provider = new FakeDbProvider(table);
        var connection = new FakeDbConnection(table);
        connection.Open();
        var logger = new TestLogger();
        return (new Database(connection, provider, logger), table, logger);
    }

    [Fact]
    public void CreateTables_ThenInsert_WorksEndToEnd()
    {
        var (db, table, _) = CreateDatabase();

        db.CreateTables(typeof(Product));
        db.Insert(new Product { Name = "Widget", Price = 9.99m, IsActive = true, CreatedAt = new DateTime(2024, 1, 1) });

        Assert.Equal(1, table.Rows.Count);
        Assert.Equal("Widget", table.Rows[0]["Name"]);
    }

    [Fact]
    public void CreateTables_MapsAllSupportedColumnTypes()
    {
        var (db, table, _) = CreateDatabase();

        db.CreateTables(typeof(Product));

        Assert.Equal(typeof(int), table.Columns["Id"].DataType);
        Assert.Equal(typeof(string), table.Columns["Name"].DataType);
        Assert.Equal(typeof(decimal), table.Columns["Price"].DataType);
        Assert.Equal(typeof(bool), table.Columns["IsActive"].DataType);
        Assert.Equal(typeof(DateTime), table.Columns["CreatedAt"].DataType);
        Assert.Equal(typeof(int), table.Columns["DiscountPercent"].DataType);
    }

    [Fact]
    public void CreateTables_GeneratedDdl_ContainsExpectedTypeMappings()
    {
        var (db, _, logger) = CreateDatabase();

        db.CreateTables(typeof(Product));

        var sql = Assert.Single(logger.Entries).Sql;
        Assert.Contains("[Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY", sql);
        Assert.Contains("[Name] NVARCHAR(4000) NULL", sql);
        Assert.Contains("[Price] DECIMAL(18,4) NOT NULL", sql);
        Assert.Contains("[IsActive] BIT NOT NULL", sql);
        Assert.Contains("[CreatedAt] DATETIME2 NOT NULL", sql);
        Assert.Contains("[DiscountPercent] INT NULL", sql);
    }

    [Fact]
    public async Task CreateTablesAsync_ThenQuery_WorksEndToEnd()
    {
        var (db, table, _) = CreateDatabase();

        await db.CreateTablesAsync(new[] { typeof(Product) });
        db.Insert(new Product { Name = "Gadget", Price = 19.5m });
        var results = db.Sql<Product>("SELECT [Name] FROM [Products] WHERE [Name] = @name", new { name = "Gadget" });

        Assert.Single(results);
        Assert.Equal("Gadget", results[0].Name);
    }

    [Fact]
    public void CreateTables_MultipleEntityTypes_GeneratesStatementForEach()
    {
        var (db, _, logger) = CreateDatabase();

        db.CreateTables(typeof(Product), typeof(Product));

        var entry = Assert.Single(logger.Entries);
        Assert.Contains("Created 2 table(s).", entry.Message);
        Assert.Equal(2, entry.Sql!.Split("CREATE TABLE", StringSplitOptions.RemoveEmptyEntries).Length);
    }

    [Fact]
    public void CreateTables_RespectsConfiguredTableName()
    {
        DatabaseConfiguration.Configure<Product>(x => x.Table("Catalog"));
        var (db, _, logger) = CreateDatabase();

        db.CreateTables(typeof(Product));

        Assert.Contains("CREATE TABLE [Catalog]", Assert.Single(logger.Entries).Sql);
    }

    [Fact]
    public void CreateTables_RespectsConfiguredSchema()
    {
        DatabaseConfiguration.Configure<Product>(x => x.Table("Catalog").Schema("dbo"));
        var (db, _, logger) = CreateDatabase();

        db.CreateTables(typeof(Product));

        Assert.Contains("CREATE TABLE [dbo].[Catalog]", Assert.Single(logger.Entries).Sql);
    }

    [Fact]
    public void CreateTables_RespectsConfiguredColumnNames()
    {
        DatabaseConfiguration.Configure<Product>(x => x.Column("Name", "ProductName"));
        var (db, table, _) = CreateDatabase();

        db.CreateTables(typeof(Product));

        Assert.True(table.Columns.Contains("ProductName"));
        Assert.False(table.Columns.Contains("Name"));
    }

    [Fact]
    public void CreateTables_CalledTwice_DoesNotDuplicateColumns()
    {
        var (db, table, _) = CreateDatabase();

        db.CreateTables(typeof(Product));
        db.CreateTables(typeof(Product));

        Assert.Equal(6, table.Columns.Count);
    }

    [Fact]
    public void CreateTables_ThenUpdateAndDelete_RoundTrips()
    {
        var (db, table, _) = CreateDatabase();
        db.CreateTables(typeof(Product));

        var product = new Product { Name = "Original", Price = 5m };
        db.Insert(product);
        product.Price = 7m;
        Assert.True(db.Update(product));
        Assert.True(db.Delete<Product>(product));

        Assert.Equal(0, table.Rows.Count);
    }

    private class TestLogger : ILogger
    {
        public List<LogEntry> Entries { get; } = new();
        public bool IsEnabled { get; set; } = true;
        public void Log(LogEntry entry) => Entries.Add(entry);
    }
}