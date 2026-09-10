using System.Data;
using MiniORM.Query;
using MiniORM.UnitTests.Execution;
using Xunit;

namespace MiniORM.UnitTests.Query;

public class QueryExecutorTransactionTests
{
    private class TestUser
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Age { get; set; }
    }

    private static (Database db, DataTable table) CreateDatabase(params (int Id, string Name, int Age)[] rows)
    {
        var table = new DataTable("TxUsers");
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
    public void Query_InsideTransaction_ReturnsResults()
    {
        var (db, _) = CreateDatabase((1, "Alice", 25), (2, "Bob", 30));

IReadOnlyList<TestUser>? results = null;
        db.Transaction(() =>
        {
            results = db.Query<TestUser>().List();
        });

        Assert.NotNull(results);
        Assert.Equal(2, results!.Count);
    }

    [Fact]
    public void Query_InsideTransaction_WithWhereFilters()
    {
        var (db, _) = CreateDatabase((1, "Alice", 25), (2, "Bob", 30), (3, "Charlie", 35));

        IReadOnlyList<TestUser>? results = null;
        db.Transaction(() =>
        {
            results = db.Query<TestUser>()
                .Where("Age > @age", new { age = 28 })
                .OrderBy("Name")
                .List();
        });

        Assert.NotNull(results);
        Assert.Equal(2, results!.Count);
        Assert.Equal("Bob", results[0].Name);
        Assert.Equal("Charlie", results[1].Name);
    }

    [Fact]
    public void Count_InsideTransaction_ReturnsCorrectCount()
    {
        var (db, _) = CreateDatabase((1, "Alice", 25), (2, "Bob", 30));

        int count = 0;
        db.Transaction(() =>
        {
            count = db.Query<TestUser>().Count();
        });

        Assert.Equal(2, count);
    }

    [Fact]
    public void FirstOrDefault_InsideTransaction_ReturnsEntity()
    {
        var (db, _) = CreateDatabase((1, "Alice", 25), (2, "Bob", 30));

        TestUser? user = null;
        db.Transaction(() =>
        {
            user = db.Query<TestUser>().FirstOrDefault();
        });

        Assert.NotNull(user);
        Assert.Equal("Alice", user!.Name);
    }

    [Fact]
    public void ChainedQueries_InsideTransaction_AllSucceed()
    {
        var (db, _) = CreateDatabase((1, "Alice", 25), (2, "Bob", 30), (3, "Charlie", 35));

        IReadOnlyList<TestUser>? all = null;
        IReadOnlyList<TestUser>? adults = null;
        int adultCount = 0;
        bool hasAlice = false;
        TestUser? firstAdult = null;

        db.Transaction(() =>
        {
            all = db.Query<TestUser>().List();
            adults = db.Query<TestUser>().Where("Age > @age", new { age = 18 }).List();
            adultCount = db.Query<TestUser>().Where("Age > @age", new { age = 18 }).Count();
            hasAlice = db.Query<TestUser>().Where("Name = @name", new { name = "Alice" }).Exists();
            firstAdult = db.Query<TestUser>().Where("Age > @age", new { age = 18 }).OrderBy("Name").First();
        });

        Assert.Equal(3, all!.Count);
        Assert.Equal(3, adults!.Count);
        Assert.Equal(3, adultCount);
        Assert.True(hasAlice);
        Assert.Equal("Alice", firstAdult!.Name);
    }
}
