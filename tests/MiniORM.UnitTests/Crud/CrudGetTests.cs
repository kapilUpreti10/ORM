using System.Data;
using MiniORM.Mapping;
using MiniORM.Attributes;
using MiniORM.UnitTests.Execution;
using Xunit;

namespace MiniORM.UnitTests.Crud;

public class CrudGetTests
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

    private static (Database db, DataTable table) CreateDatabase(params (int Id, string Name, int Age)[] rows)
    {
        var table = new DataTable("GetUsers");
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
    public void Get_ExistingId_ReturnsEntity()
    {
        var (db, _) = CreateDatabase((1, "Alice", 25), (2, "Bob", 30));

        var user = db.Get<TestUser>(1);

        Assert.NotNull(user);
        Assert.Equal(1, user!.Id);
        Assert.Equal("Alice", user.Name);
        Assert.Equal(25, user.Age);
    }

    [Fact]
    public void Get_MissingId_ReturnsNull()
    {
        var (db, _) = CreateDatabase((1, "Alice", 25));

        var user = db.Get<TestUser>(99);

        Assert.Null(user);
    }

    [Fact]
    public void Get_EmptyTable_ReturnsNull()
    {
        var (db, _) = CreateDatabase();

        var user = db.Get<TestUser>(1);

        Assert.Null(user);
    }

    [Fact]
    public void Get_NullId_ThrowsArgumentNull()
    {
        var (db, _) = CreateDatabase((1, "Alice", 25));

        Assert.Throws<ArgumentNullException>(() => db.Get<TestUser>(null!));
    }

    [Fact]
    public void Get_WithCustomColumnNames_UsesConfiguredColumns()
    {
        var table = new DataTable("Users");
        table.Columns.Add("user_id", typeof(int));
        table.Columns.Add("full_name", typeof(string));
        table.Rows.Add(7, "Carol");

        var provider = new FakeDbProvider(table);
        var connection = new FakeDbConnection(table);
        connection.Open();
        var db = new Database(connection, provider);

        var user = db.Get<CustomColumnUser>(7);

        Assert.NotNull(user);
        Assert.Equal(7, user!.Id);
        Assert.Equal("Carol", user.Name);
    }

    [Fact]
    public void Get_WhenEntityHasNoKey_ThrowsMappingException()
    {
        var table = new DataTable("NoKeyTable");
        table.Columns.Add("Name", typeof(string));
        table.Rows.Add("Alice");

        var provider = new FakeDbProvider(table);
        var connection = new FakeDbConnection(table);
        connection.Open();
        var db = new Database(connection, provider);

        Assert.Throws<MiniORM.Exceptions.MappingException>(() => db.Get<NoKeyEntity>(1));
    }

    private class NoKeyEntity
    {
        public string Name { get; set; } = string.Empty;
    }
}