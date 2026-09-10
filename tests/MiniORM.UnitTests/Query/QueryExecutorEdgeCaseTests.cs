using System.Data;
using MiniORM.Query;
using MiniORM.UnitTests.Execution;
using Xunit;

namespace MiniORM.UnitTests.Query;

public class QueryExecutorEdgeCaseTests
{
    private class TestUser
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Age { get; set; }
    }

    private static (Database db, DataTable table) CreateDatabase(params (int Id, string Name, int Age)[] rows)
    {
        var table = new DataTable("EdgeUsers");
        table.Columns.Add("Id", typeof(int));
        table.Columns.Add("Name", typeof(string));
        table.Columns.Add("Age", typeof(int));

        foreach (var (id, name, age) in rows)
            table.Rows.Add(id, name, age);

        var provider = new FakeDbProvider(table);
        var connection = new FakeDbConnection(table);
        connection.Open();
        var db = new Database(connection, provider);
        return (db, table);
    }

    [Fact]
    public void Skip_WithOrderBy_ReturnsAllButFirst()
    {
        var (db, _) = CreateDatabase((1, "Alice", 25), (2, "Bob", 30), (3, "Charlie", 35));

        var result = db.Query<TestUser>().OrderBy("Id").Skip(1).List();

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public void Skip_GreaterThanRowCount_ReturnsEmpty()
    {
        var (db, _) = CreateDatabase((1, "Alice", 25));

        var result = db.Query<TestUser>().OrderBy("Id").Skip(5).List();

        Assert.Empty(result);
    }

    [Fact]
    public void Take_Zero_ReturnsEmpty()
    {
        var (db, _) = CreateDatabase((1, "Alice", 25), (2, "Bob", 30));

        var result = db.Query<TestUser>().Take(0).List();

        Assert.Empty(result);
    }

    [Fact]
    public void SkipAndTake_ReturnsPage()
    {
        var (db, _) = CreateDatabase((1, "Alice", 25), (2, "Bob", 30), (3, "Charlie", 35), (4, "Dave", 40));

        var result = db.Query<TestUser>().OrderBy("Id").Skip(1).Take(2).List();

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public void FirstOrDefault_EmptyTable_ReturnsNull()
    {
        var (db, _) = CreateDatabase();

        var result = db.Query<TestUser>().FirstOrDefault();

        Assert.Null(result);
    }

    [Fact]
    public void FirstOrDefault_ReturnsFirstMatching()
    {
        var (db, _) = CreateDatabase((1, "Alice", 25), (2, "Bob", 30));

        var result = db.Query<TestUser>().Where("Age > @age", new { age = 27 }).FirstOrDefault();

        Assert.NotNull(result);
        Assert.Equal("Bob", result!.Name);
    }

    [Fact]
    public void SingleOrDefault_EmptyTable_ReturnsNull()
    {
        var (db, _) = CreateDatabase();

        var result = db.Query<TestUser>().SingleOrDefault();

        Assert.Null(result);
    }

    [Fact]
    public void SingleOrDefault_MultipleRows_Throws()
    {
        var (db, _) = CreateDatabase((1, "Alice", 25), (2, "Bob", 30));

        Assert.Throws<InvalidOperationException>(() => db.Query<TestUser>().SingleOrDefault());
    }

    [Fact]
    public void Where_NoMatches_ReturnsEmpty()
    {
        var (db, _) = CreateDatabase((1, "Alice", 25), (2, "Bob", 30));

        var result = db.Query<TestUser>().Where("Age > @age", new { age = 50 }).List();

        Assert.Empty(result);
    }

    [Fact]
    public void OrderBy_DescendingReturnsReversed()
    {
        var (db, _) = CreateDatabase((1, "Alice", 25), (2, "Bob", 30), (3, "Charlie", 35));

        var result = db.Query<TestUser>().OrderBy("Age DESC").List();

        Assert.Equal("Charlie", result[0].Name);
        Assert.Equal("Alice", result[2].Name);
    }

    [Fact]
    public void OrderBy_MultipleColumns_AppliesBoth()
    {
        var (db, _) = CreateDatabase((1, "Alice", 30), (2, "Bob", 25), (3, "Carol", 25));

        var result = db.Query<TestUser>().OrderBy("Age, Name DESC").List();

        Assert.Equal("Carol", result[0].Name);
        Assert.Equal("Bob", result[1].Name);
        Assert.Equal("Alice", result[2].Name);
    }

    [Fact]
    public void NullParameter_IsHandled()
    {
        var (db, _) = CreateDatabase((1, "Alice", 25), (2, "Bob", 30));

        var result = db.Query<TestUser>().Where("Name = @name", new { name = (string?)null }).List();

        Assert.Empty(result);
    }

    [Fact]
    public void Query_CanBeReused_MultipleTimes()
    {
        var (db, _) = CreateDatabase((1, "Alice", 25), (2, "Bob", 30));

        var query = db.Query<TestUser>().Where("Age > @age", new { age = 18 });

        var first = query.List();
        var second = query.Count();

        Assert.Equal(2, first.Count);
        Assert.Equal(2, second);
    }

    [Fact]
    public async Task SkipTakeAsync_ReturnsPage()
    {
        var (db, _) = CreateDatabase((1, "Alice", 25), (2, "Bob", 30), (3, "Charlie", 35));

        var result = await db.Query<TestUser>().OrderBy("Id").Skip(1).Take(1).ListAsync();

        Assert.Single(result);
    }
}