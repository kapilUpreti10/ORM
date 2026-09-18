using System.Data;
using MiniORM.UnitTests.Execution;
using Xunit;

namespace MiniORM.UnitTests.Crud;

public class CrudUpdateTests
{
    private class TestUser
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Age { get; set; }
    }

    private static (Database db, DataTable table) CreateDatabase(params (int Id, string Name, int Age)[] rows)
    {
        var table = new DataTable("UpdateUsers");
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
    public void Update_ExistingEntity_UpdatesRowAndReturnsTrue()
    {
        var (db, table) = CreateDatabase((1, "Alice", 25));
        var user = new TestUser { Id = 1, Name = "Alice Smith", Age = 26 };

        var updated = db.Update(user);

        Assert.True(updated);
        Assert.Equal("Alice Smith", table.Rows[0]["Name"]);
        Assert.Equal(26, table.Rows[0]["Age"]);
        Assert.Equal(1, table.Rows[0]["Id"]);
    }

    [Fact]
    public void Update_MissingEntity_ReturnsFalse()
    {
        var (db, table) = CreateDatabase((1, "Alice", 25));
        var user = new TestUser { Id = 99, Name = "Missing", Age = 10 };

        var updated = db.Update(user);

        Assert.False(updated);
        Assert.Equal("Alice", table.Rows[0]["Name"]);
    }

    [Fact]
    public void Update_NullEntity_ThrowsArgumentNull()
    {
        var (db, _) = CreateDatabase((1, "Alice", 25));

        Assert.Throws<ArgumentNullException>(() => db.Update<TestUser>(null!));
    }

    [Fact]
    public void Update_InsideTransaction_UpdatesRow()
    {
        var (db, table) = CreateDatabase((1, "Alice", 25));
        bool updated = false;

        db.Transaction(() =>
        {
            updated = db.Update(new TestUser { Id = 1, Name = "Alice Updated", Age = 27 });
        });

        Assert.True(updated);
        Assert.Equal("Alice Updated", table.Rows[0]["Name"]);
        Assert.Equal(27, table.Rows[0]["Age"]);
    }

    [Fact]
    public void Update_WhenEntityHasNoKey_ThrowsMappingException()
    {
        var table = new DataTable("NoKeyTable");
        table.Columns.Add("Name", typeof(string));
        table.Rows.Add("Alice");

        var provider = new FakeDbProvider(table);
        var connection = new FakeDbConnection(table);
        connection.Open();
        var db = new Database(connection, provider);

        Assert.Throws<MiniORM.Exceptions.MappingException>(() => db.Update(new NoKeyEntity { Name = "Bob" }));
    }

    private class NoKeyEntity
    {
        public string Name { get; set; } = string.Empty;
    }
}