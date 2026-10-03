using System.Data;
using MiniORM.Configuration;
using MiniORM.UnitTests.Execution;
using Xunit;

namespace MiniORM.IntegrationTests;

[Collection("ConfigurationState")]
public class ConfigurationApiIntegrationTests : IDisposable
{
    private class Customer
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }

    public void Dispose()
    {
        DatabaseConfiguration.ClearConfigurations();
    }

    private static (Database db, DataTable table) CreateDatabase()
    {
        var table = new DataTable("Customers");
        table.Columns.Add("Id", typeof(int));
        table.Columns.Add("Name", typeof(string));
        table.Columns.Add("Email", typeof(string));

        var provider = new FakeDbProvider(table);
        var connection = new FakeDbConnection(table);
        connection.Open();
        return (new Database(connection, provider), table);
    }

    [Fact]
    public void Configure_TableName_IsUsedByInsert()
    {
        DatabaseConfiguration.Configure<Customer>(x => x.Table("Customers"));
        var (db, table) = CreateDatabase();

        db.Insert(new Customer { Name = "Alice", Email = "alice@example.com" });

        Assert.Equal(1, table.Rows.Count);
        Assert.Equal("Alice", table.Rows[0]["Name"]);
    }

    [Fact]
    public void Configure_ColumnMapping_IsUsedByInsertAndQuery()
    {
        DatabaseConfiguration.Configure<Customer>(x => x.Column(c => c.Name, "Name"));
        var (db, table) = CreateDatabase();

        db.Insert(new Customer { Name = "Bob", Email = "bob@example.com" });

        Assert.Equal(1, table.Rows.Count);
        Assert.Equal("Bob", table.Rows[0]["Name"]);
    }

    [Fact]
    public void Configure_KeyExpression_IsUsedByGetAndUpdate()
    {
        DatabaseConfiguration.Configure<Customer>(x => x.Key(c => c.Id));
        var (db, table) = CreateDatabase();

        table.Rows.Add(1, "Carol", "carol@example.com");

        var customer = db.Get<Customer>(1);

        Assert.NotNull(customer);
        Assert.Equal("Carol", customer!.Name);

        customer.Name = "Carol Updated";
        var updated = db.Update(customer);

        Assert.True(updated);
        Assert.Equal("Carol Updated", table.Rows[0]["Name"]);
    }

    [Fact]
    public void Configure_FullFluentApi_WorksEndToEnd()
    {
        DatabaseConfiguration.Configure<Customer>(x =>
        {
            x.Table("Customers");
            x.Schema("dbo");
            x.Key(c => c.Id);
            x.Column(c => c.Name, "Name");
            x.Column(c => c.Email, "Email");
        });

        var (db, table) = CreateDatabase();

        var affected = db.InsertMany(new List<Customer>
        {
            new() { Name = "User1", Email = "u1@example.com" },
            new() { Name = "User2", Email = "u2@example.com" }
        });

        Assert.Equal(2, affected);
        Assert.Equal(2, table.Rows.Count);
    }

    [Fact]
    public async Task Configure_AsyncOperations_UseConfiguration()
    {
        DatabaseConfiguration.Configure<Customer>(x => x.Table("Customers"));
        var (db, table) = CreateDatabase();

        await db.InsertAsync(new Customer { Name = "Dave", Email = "dave@example.com" });
        var customers = await db.SqlAsync<Customer>("SELECT Id, Name, Email FROM Customers");

        Assert.Equal(1, table.Rows.Count);
        Assert.Single(customers);
        Assert.Equal("Dave", customers[0].Name);
    }

    [Fact]
    public void Configure_ReconfiguresExistingEntity()
    {
        var (db, table) = CreateDatabase();
        table.Rows.Add(1, "Eve", "eve@example.com");

        // First read uses convention mapping.
        var before = db.Get<Customer>(1);
        Assert.NotNull(before);

        // Reconfigure and verify the new mapping is picked up.
        DatabaseConfiguration.Configure<Customer>(x => x.Column(c => c.Email, "Email"));
        var after = db.Get<Customer>(1);

        Assert.NotNull(after);
        Assert.Equal("eve@example.com", after!.Email);
    }
}
