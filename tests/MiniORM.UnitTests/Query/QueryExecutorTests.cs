using System.Data;
using MiniORM.Exceptions;
using MiniORM.Query;
using MiniORM.UnitTests.Execution;
using Xunit;

namespace MiniORM.UnitTests.Query;

public class QueryExecutorTests
{
    private class TestUser
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Age { get; set; }
    }

    private static (Database db, DataTable table) CreateDatabaseWithTestData(params (int Id, string Name, int Age)[] rows)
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
        var db = new Database(connection, provider);
        return (db, table);
    }

    [Fact]
    public void List_ReturnsAllEntities()
    {
        var (db, _) = CreateDatabaseWithTestData((1, "Alice", 25), (2, "Bob", 30), (3, "Charlie", 35));

        var users = db.Query<TestUser>().List();

        Assert.Equal(3, users.Count);
        Assert.Equal("Alice", users[0].Name);
        Assert.Equal("Bob", users[1].Name);
        Assert.Equal("Charlie", users[2].Name);
    }

    [Fact]
    public void List_WithWhere_FiltersEntities()
    {
        var (db, _) = CreateDatabaseWithTestData((1, "Alice", 25), (2, "Bob", 30), (3, "Charlie", 35));

        var users = db.Query<TestUser>()
            .Where("Age > @age", new { age = 28 })
            .List();

        Assert.Equal(2, users.Count);
        Assert.Contains(users, u => u.Name == "Bob");
        Assert.Contains(users, u => u.Name == "Charlie");
    }

    [Fact]
    public void List_EmptyTable_ReturnsEmptyList()
    {
        var (db, _) = CreateDatabaseWithTestData();

        var users = db.Query<TestUser>().List();

        Assert.Empty(users);
    }

    [Fact]
    public void List_WithOrderBy_SortsResults()
    {
        var (db, _) = CreateDatabaseWithTestData((1, "Charlie", 35), (2, "Alice", 25), (3, "Bob", 30));

        var users = db.Query<TestUser>()
            .OrderBy("Name")
            .List();

        Assert.Equal("Alice", users[0].Name);
        Assert.Equal("Bob", users[1].Name);
        Assert.Equal("Charlie", users[2].Name);
    }

    [Fact]
    public void List_WithTake_LimitsResults()
    {
        var (db, _) = CreateDatabaseWithTestData((1, "Alice", 25), (2, "Bob", 30), (3, "Charlie", 35));

        var users = db.Query<TestUser>().Take(2).List();

        Assert.Equal(2, users.Count);
    }

    [Fact]
    public void List_WithSkipAndTake_SkipsAndTakes()
    {
        var (db, _) = CreateDatabaseWithTestData((1, "Alice", 25), (2, "Bob", 30), (3, "Charlie", 35));

        var users = db.Query<TestUser>()
            .OrderBy("Name")
            .Skip(1)
            .Take(1)
            .List();

        Assert.Single(users);
        Assert.Equal("Bob", users[0].Name);
    }

    [Fact]
    public void FirstOrDefault_WithRows_ReturnsFirst()
    {
        var (db, _) = CreateDatabaseWithTestData((1, "Alice", 25), (2, "Bob", 30));

        var user = db.Query<TestUser>().FirstOrDefault();

        Assert.NotNull(user);
        Assert.Equal("Alice", user!.Name);
    }

    [Fact]
    public void FirstOrDefault_EmptyTable_ReturnsNull()
    {
        var (db, _) = CreateDatabaseWithTestData();

        var user = db.Query<TestUser>().FirstOrDefault();

        Assert.Null(user);
    }

    [Fact]
    public void First_WithRows_ReturnsFirst()
    {
        var (db, _) = CreateDatabaseWithTestData((1, "Alice", 25), (2, "Bob", 30));

        var user = db.Query<TestUser>().First();

        Assert.NotNull(user);
        Assert.Equal("Alice", user.Name);
    }

    [Fact]
    public void First_EmptyTable_ThrowsInvalidOperation()
    {
        var (db, _) = CreateDatabaseWithTestData();

        Assert.Throws<InvalidOperationException>(() => db.Query<TestUser>().First());
    }

    [Fact]
    public void First_WithWhere_ReturnsMatchingFirst()
    {
        var (db, _) = CreateDatabaseWithTestData((1, "Alice", 25), (2, "Bob", 30), (3, "Charlie", 35));

        var user = db.Query<TestUser>()
            .Where("Age > @age", new { age = 28 })
            .OrderBy("Name")
            .First();

        Assert.Equal("Bob", user.Name);
    }

    [Fact]
    public void Single_WithOneResult_ReturnsEntity()
    {
        var (db, _) = CreateDatabaseWithTestData((1, "Alice", 25));

        var user = db.Query<TestUser>().Single();

        Assert.Equal("Alice", user.Name);
    }

    [Fact]
    public void Single_EmptyTable_ThrowsInvalidOperation()
    {
        var (db, _) = CreateDatabaseWithTestData();

        Assert.Throws<InvalidOperationException>(() => db.Query<TestUser>().Single());
    }

    [Fact]
    public void Single_MultipleResults_ThrowsInvalidOperation()
    {
        var (db, _) = CreateDatabaseWithTestData((1, "Alice", 25), (2, "Bob", 30));

        Assert.Throws<InvalidOperationException>(() => db.Query<TestUser>().Single());
    }

    [Fact]
    public void Single_WithWhere_SingleMatch_ReturnsEntity()
    {
        var (db, _) = CreateDatabaseWithTestData((1, "Alice", 25), (2, "Bob", 30), (3, "Charlie", 35));

        var user = db.Query<TestUser>()
            .Where("Age = @age", new { age = 30 })
            .Single();

        Assert.Equal("Bob", user.Name);
    }

    [Fact]
    public void Count_ReturnsCorrectCount()
    {
        var (db, _) = CreateDatabaseWithTestData((1, "Alice", 25), (2, "Bob", 30), (3, "Charlie", 35));

        var count = db.Query<TestUser>().Count();

        Assert.Equal(3, count);
    }

    [Fact]
    public void Count_WithWhere_ReturnsFilteredCount()
    {
        var (db, _) = CreateDatabaseWithTestData((1, "Alice", 25), (2, "Bob", 30), (3, "Charlie", 35));

        var count = db.Query<TestUser>()
            .Where("Age > @age", new { age = 28 })
            .Count();

        Assert.Equal(2, count);
    }

    [Fact]
    public void Count_EmptyTable_ReturnsZero()
    {
        var (db, _) = CreateDatabaseWithTestData();

        var count = db.Query<TestUser>().Count();

        Assert.Equal(0, count);
    }

    [Fact]
    public void Exists_WithRows_ReturnsTrue()
    {
        var (db, _) = CreateDatabaseWithTestData((1, "Alice", 25));

        var exists = db.Query<TestUser>().Exists();

        Assert.True(exists);
    }

    [Fact]
    public void Exists_EmptyTable_ReturnsFalse()
    {
        var (db, _) = CreateDatabaseWithTestData();

        var exists = db.Query<TestUser>().Exists();

        Assert.False(exists);
    }

    [Fact]
    public void Exists_WithWhere_WhenMatchExists_ReturnsTrue()
    {
        var (db, _) = CreateDatabaseWithTestData((1, "Alice", 25), (2, "Bob", 30));

        var exists = db.Query<TestUser>()
            .Where("Age = @age", new { age = 30 })
            .Exists();

        Assert.True(exists);
    }

    [Fact]
    public void Exists_WithWhere_WhenNoMatch_ReturnsFalse()
    {
        var (db, _) = CreateDatabaseWithTestData((1, "Alice", 25), (2, "Bob", 30));

        var exists = db.Query<TestUser>()
            .Where("Age = @age", new { age = 99 })
            .Exists();

        Assert.False(exists);
    }
}
