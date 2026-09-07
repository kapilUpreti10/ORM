using Xunit;
using MiniORM.Providers;
using MiniORM.Query;
using MiniORM.SqlServer;

namespace MiniORM.UnitTests.Query;

public class QueryFluentApiTests
{
    private class Customer
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;
        public int Age { get; set; }
    }

    private readonly Database _db;

    public QueryFluentApiTests()
    {
        _db = new Database("Server=localhost;Database=TestDb;Integrated Security=True;TrustServerCertificate=True;", new SqlServerProvider());
    }

    [Fact]
    public void Database_Query_ReturnsQueryInstance()
    {
        var query = _db.Query<Customer>();

        Assert.NotNull(query);
        Assert.IsType<Query<Customer>>(query);

        var concrete = (Query<Customer>)query;
        Assert.Equal(typeof(Customer), concrete.Model.EntityType);
    }

    [Fact]
    public void Database_Query_WhenDisposed_ThrowsObjectDisposedException()
    {
        var db = new Database("Server=localhost;Database=TestDb;Integrated Security=True;TrustServerCertificate=True;", new SqlServerProvider());
        db.Dispose();

        Assert.Throws<ObjectDisposedException>(() => db.Query<Customer>());
    }

    [Fact]
    public void FluentChain_BuildsAccumulatedQueryModel()
    {
        var query = (Query<Customer>)_db.Query<Customer>()
            .Where("Age > @age", new { age = 18 })
            .Where("Country = @country", new { country = "Nepal" })
            .OrderBy("Name")
            .OrderBy("Age DESC")
            .Skip(10)
            .Take(20)
            .Select("Id", "Name", "Country");

        var model = query.Model;

        Assert.Equal(typeof(Customer), model.EntityType);
        Assert.Equal(2, model.WhereClauses.Count);
        Assert.Equal("Age > @age", model.WhereClauses[0].Condition);
        Assert.Equal("Country = @country", model.WhereClauses[1].Condition);

        Assert.Equal(2, model.OrderByClauses.Count);
        Assert.Equal("Name", model.OrderByClauses[0].Column);
        Assert.False(model.OrderByClauses[0].Descending);
        Assert.Equal("Age", model.OrderByClauses[1].Column);
        Assert.True(model.OrderByClauses[1].Descending);

        Assert.Equal(10, model.SkipCount);
        Assert.Equal(20, model.TakeCount);
        Assert.Equal(new[] { "Id", "Name", "Country" }, model.SelectedColumns);
    }

    [Fact]
    public void FluentChain_IsImmutable_BranchingQueriesMaintainState()
    {
        var baseQuery = _db.Query<Customer>().Where("Age > @age", new { age = 18 });

        var queryBranchA = (Query<Customer>)baseQuery.OrderBy("Name").Take(5);
        var queryBranchB = (Query<Customer>)baseQuery.Where("Country = @country", new { country = "Nepal" }).Skip(10);

        var baseModel = ((Query<Customer>)baseQuery).Model;
        var modelA = queryBranchA.Model;
        var modelB = queryBranchB.Model;

        // Base query remains untouched with 1 where clause and no order/skip/take
        Assert.Single(baseModel.WhereClauses);
        Assert.Empty(baseModel.OrderByClauses);
        Assert.Null(baseModel.TakeCount);

        // Branch A has 1 where clause, 1 order by clause, take 5
        Assert.Single(modelA.WhereClauses);
        Assert.Single(modelA.OrderByClauses);
        Assert.Equal(5, modelA.TakeCount);

        // Branch B has 2 where clauses, skip 10
        Assert.Equal(2, modelB.WhereClauses.Count);
        Assert.Equal(10, modelB.SkipCount);
    }
}
