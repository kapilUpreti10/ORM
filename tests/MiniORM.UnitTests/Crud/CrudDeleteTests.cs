using System.Data;
using MiniORM.UnitTests.Execution;
using Xunit;

namespace MiniORM.UnitTests.Crud;

public class CrudDeleteTests
{
    private class TestUser
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Age { get; set; }
    }

    private static (Database db, DataTable table) CreateDatabase(params (int Id, string Name, int Age)[] rows)
    {
        var table = new DataTable("DeleteUsers");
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
    public void DeleteById_ExistingId_RemovesRowAndReturnsTrue()
    {
        var (db, table) = CreateDatabase((1, "Alice", 25), (2, "Bob", 30));

        var deleted = db.Delete<TestUser>(1);

        Assert.True(deleted);
        Assert.Equal(1, table.Rows.Count);
        Assert.Equal("Bob", table.Rows[0]["Name"]);
    }

    [Fact]
    public void DeleteById_MissingId_ReturnsFalse()
    {
        var (db, table) = CreateDatabase((1, "Alice", 25));

        var deleted = db.Delete<TestUser>(99);

        Assert.False(deleted);
        Assert.Equal(1, table.Rows.Count);
    }

    [Fact]
    public void DeleteById_NullId_ThrowsArgumentNull()
    {
        var (db, _) = CreateDatabase((1, "Alice", 25));

        Assert.Throws<ArgumentNullException>(() => db.Delete<TestUser>(null!));
    }

    [Fact]
    public void DeleteById_AllRows_EmptiesTable()
    {
        var (db, table) = CreateDatabase((1, "Alice", 25), (2, "Bob", 30));

        db.Delete<TestUser>(1);
        db.Delete<TestUser>(2);

        Assert.Equal(0, table.Rows.Count);
    }

    [Fact]
    public void DeleteByEntity_ExistingEntity_RemovesRowAndReturnsTrue()
    {
        var (db, table) = CreateDatabase((1, "Alice", 25), (2, "Bob", 30));

        var deleted = db.Delete(new TestUser { Id = 2, Name = "Bob", Age = 30 });

        Assert.True(deleted);
        Assert.Equal(1, table.Rows.Count);
        Assert.Equal("Alice", table.Rows[0]["Name"]);
    }

    [Fact]
    public void DeleteByEntity_NullEntity_ThrowsArgumentNull()
    {
        var (db, _) = CreateDatabase((1, "Alice", 25));

        Assert.Throws<ArgumentNullException>(() => db.Delete<TestUser>(null!));
    }

    [Fact]
    public void Delete_InsideTransaction_RemovesRow()
    {
        var (db, table) = CreateDatabase((1, "Alice", 25), (2, "Bob", 30));
        bool deleted = false;

        db.Transaction(() =>
        {
            deleted = db.Delete<TestUser>(1);
        });

        Assert.True(deleted);
        Assert.Equal(1, table.Rows.Count);
    }

    [Fact]
    public void Delete_InsertThenDelete_ResultsInEmptyTable()
    {
        var (db, table) = CreateDatabase();

        var user = new TestUser { Name = "John", Age = 25 };
        db.Insert(user);
        Assert.Equal(1, table.Rows.Count);

        db.Delete<TestUser>(user.Id);
        Assert.Equal(0, table.Rows.Count);
    }

    [Fact]
    public void Delete_WhenEntityHasNoKey_ThrowsMappingException()
    {
        var table = new DataTable("NoKeyTable");
        table.Columns.Add("Name", typeof(string));
        table.Rows.Add("Alice");

        var provider = new FakeDbProvider(table);
        var connection = new FakeDbConnection(table);
        connection.Open();
        var db = new Database(connection, provider);

        Assert.Throws<MiniORM.Exceptions.MappingException>(() => db.Delete<NoKeyEntity>(1));
    }

    private class NoKeyEntity
    {
        public string Name { get; set; } = string.Empty;
    }
}