using Xunit;
using MiniORM.Providers;
using MiniORM.Query;
using MiniORM.SqlServer;

namespace MiniORM.UnitTests.Query;

public class QueryPhase4Tests
{
    private class Order
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public decimal TotalAmount { get; set; }
        public DateTime OrderDate { get; set; }
    }

    private readonly Database _db = new Database("Server=localhost;Database=TestDb;", new SqlServerProvider());

    [Fact]
    public void ComplexQueryBuilding_PreservesAllClausesAndOrder()
    {
        var q = (Query<Order>)_db.Query<Order>()
            .Where("CustomerId = @customerId", new { customerId = 42 })
            .Where("TotalAmount >= @minAmount", new { minAmount = 100.00m })
            .OrderBy("OrderDate DESC, TotalAmount ASC")
            .Skip(50)
            .Take(25)
            .Select("Id", "TotalAmount", "OrderDate");

        var model = q.Model;

        Assert.Equal(typeof(Order), model.EntityType);
        Assert.Equal(2, model.WhereClauses.Count);
        Assert.Equal("CustomerId = @customerId", model.WhereClauses[0].Condition);
        Assert.Equal("TotalAmount >= @minAmount", model.WhereClauses[1].Condition);

        Assert.Equal(2, model.OrderByClauses.Count);
        Assert.Equal("OrderDate", model.OrderByClauses[0].Column);
        Assert.True(model.OrderByClauses[0].Descending);
        Assert.Equal("TotalAmount", model.OrderByClauses[1].Column);
        Assert.False(model.OrderByClauses[1].Descending);

        Assert.Equal(50, model.SkipCount);
        Assert.Equal(25, model.TakeCount);
        Assert.Equal(new[] { "Id", "TotalAmount", "OrderDate" }, model.SelectedColumns);
    }

    [Fact]
    public void RepeatedSkipTake_OverridesPreviousValue()
    {
        var q = (Query<Order>)_db.Query<Order>()
            .Skip(10)
            .Take(20)
            .Skip(5)
            .Take(15);

        Assert.Equal(5, q.Model.SkipCount);
        Assert.Equal(15, q.Model.TakeCount);
    }

    [Fact]
    public void InvalidInputs_ThrowExpectedExceptions()
    {
        var query = _db.Query<Order>();

        Assert.Throws<ArgumentException>(() => query.Where("", null));
        Assert.Throws<ArgumentException>(() => query.OrderBy(""));
        Assert.Throws<ArgumentOutOfRangeException>(() => query.Skip(-5));
        Assert.Throws<ArgumentOutOfRangeException>(() => query.Take(-10));
        Assert.Throws<ArgumentException>(() => query.Select());
    }
}
