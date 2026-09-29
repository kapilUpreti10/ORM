using System.Data;
using MiniORM.Attributes;
using MiniORM.Exceptions;
using MiniORM.UnitTests.Execution;
using Xunit;

namespace MiniORM.UnitTests.Query;

public class ProjectionTests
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

        [Column("user_age")]
        public int Age { get; set; }
    }

    private static Database CreateDatabase(params (int Id, string Name, int Age)[] rows)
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
        return new Database(connection, provider);
    }

    private static Database CreateCustomDatabase(params (int Id, string Name, int Age)[] rows)
    {
        var table = new DataTable("Users");
        table.Columns.Add("user_id", typeof(int));
        table.Columns.Add("full_name", typeof(string));
        table.Columns.Add("user_age", typeof(int));

        foreach (var (id, name, age) in rows)
        {
            table.Rows.Add(id, name, age);
        }

        var provider = new FakeDbProvider(table);
        var connection = new FakeDbConnection(table);
        connection.Open();
        return new Database(connection, provider);
    }

    [Fact]
    public void Select_SingleColumn_HydratesOnlySelectedProperty()
    {
        var db = CreateDatabase((1, "Alice", 25), (2, "Bob", 30));

        var users = db.Query<TestUser>()
            .Select("Name")
            .List();

        Assert.Equal(2, users.Count);
        Assert.Equal("Alice", users[0].Name);
        Assert.Equal(0, users[0].Id);
        Assert.Equal(0, users[0].Age);
        Assert.Equal("Bob", users[1].Name);
    }

    [Fact]
    public void Select_MultipleColumns_HydratesSelectedProperties()
    {
        var db = CreateDatabase((1, "Alice", 25), (2, "Bob", 30));

        var users = db.Query<TestUser>()
            .Select("Id", "Name")
            .List();

        Assert.Equal(2, users.Count);
        Assert.Equal(1, users[0].Id);
        Assert.Equal("Alice", users[0].Name);
        Assert.Equal(0, users[0].Age);
    }

    [Fact]
    public void Select_WithCustomColumnMapping_HydratesPropertiesCorrectly()
    {
        var db = CreateCustomDatabase((1, "Alice", 25));

        var users = db.Query<CustomColumnUser>()
            .Select("Name")
            .List();

        Assert.Single(users);
        Assert.Equal("Alice", users[0].Name);
        Assert.Equal(0, users[0].Id);
    }

    [Fact]
    public void Select_CombinedWithWhereAndOrderBy_ReturnsExpectedResults()
    {
        var db = CreateDatabase((1, "Alice", 25), (2, "Bob", 30), (3, "Charlie", 20));

        var users = db.Query<TestUser>()
            .Select("Name", "Age")
            .Where("Age >= @minAge", new { minAge = 25 })
            .OrderBy("Age DESC")
            .List();

        Assert.Equal(2, users.Count);
        Assert.Equal("Bob", users[0].Name);
        Assert.Equal(30, users[0].Age);
        Assert.Equal("Alice", users[1].Name);
        Assert.Equal(25, users[1].Age);
    }

    [Fact]
    public async Task SelectAsync_HydratesSelectedProperties()
    {
        var db = CreateDatabase((1, "Alice", 25));

        var users = await db.Query<TestUser>()
            .Select("Id", "Age")
            .ListAsync();

        Assert.Single(users);
        Assert.Equal(1, users[0].Id);
        Assert.Equal(25, users[0].Age);
        Assert.Equal(string.Empty, users[0].Name);
    }

    [Fact]
    public void Select_InvalidIdentifier_ThrowsQueryException()
    {
        var db = CreateDatabase((1, "Alice", 25));

        Assert.Throws<QueryException>(() =>
            db.Query<TestUser>().Select("Name; DROP TABLE Users;--").List());
    }
}
