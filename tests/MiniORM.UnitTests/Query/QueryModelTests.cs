using Xunit;
using MiniORM.Query;

namespace MiniORM.UnitTests.Query;

public class QueryModelTests
{
    private class TestEntity
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    [Fact]
    public void Constructor_NullEntityType_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new QueryModel(null!));
    }

    [Fact]
    public void Constructor_ValidEntityType_InitializesDefaults()
    {
        var model = new QueryModel(typeof(TestEntity));

        Assert.Equal(typeof(TestEntity), model.EntityType);
        Assert.Null(model.SelectedColumns);
        Assert.Empty(model.WhereClauses);
        Assert.Empty(model.OrderByClauses);
        Assert.Null(model.SkipCount);
        Assert.Null(model.TakeCount);
    }

    [Fact]
    public void WithWhere_ValidCondition_ReturnsNewModelWithWhereClause()
    {
        var original = new QueryModel(typeof(TestEntity));
        var updated = original.WithWhere("Age > @age", new { age = 18 });

        Assert.NotSame(original, updated);
        Assert.Empty(original.WhereClauses);
        Assert.Single(updated.WhereClauses);
        Assert.Equal("Age > @age", updated.WhereClauses[0].Condition);
    }

    [Fact]
    public void WithWhere_InvalidCondition_ThrowsArgumentException()
    {
        var model = new QueryModel(typeof(TestEntity));

        Assert.Throws<ArgumentException>(() => model.WithWhere("", null));
        Assert.Throws<ArgumentException>(() => model.WithWhere("   ", null));
    }

    [Fact]
    public void WithOrderBy_ValidColumn_ReturnsNewModelWithOrderByClause()
    {
        var original = new QueryModel(typeof(TestEntity));
        var updated = original.WithOrderBy("Name", true);

        Assert.NotSame(original, updated);
        Assert.Empty(original.OrderByClauses);
        Assert.Single(updated.OrderByClauses);
        Assert.Equal("Name", updated.OrderByClauses[0].Column);
        Assert.True(updated.OrderByClauses[0].Descending);
    }

    [Fact]
    public void WithOrderBy_InvalidColumn_ThrowsArgumentException()
    {
        var model = new QueryModel(typeof(TestEntity));

        Assert.Throws<ArgumentException>(() => model.WithOrderBy("", false));
    }

    [Fact]
    public void WithSelect_ValidColumns_ReturnsNewModelWithColumns()
    {
        var original = new QueryModel(typeof(TestEntity));
        var updated = original.WithSelect(new[] { "Id", "Name" });

        Assert.NotSame(original, updated);
        Assert.Null(original.SelectedColumns);
        Assert.Equal(new[] { "Id", "Name" }, updated.SelectedColumns);
    }

    [Fact]
    public void WithSelect_InvalidColumns_ThrowsArgumentException()
    {
        var model = new QueryModel(typeof(TestEntity));

        Assert.Throws<ArgumentException>(() => model.WithSelect(Array.Empty<string>()));
        Assert.Throws<ArgumentException>(() => model.WithSelect(new[] { "" }));
    }

    [Fact]
    public void WithSkipAndTake_ValidCounts_SetsValues()
    {
        var model = new QueryModel(typeof(TestEntity))
            .WithSkip(10)
            .WithTake(5);

        Assert.Equal(10, model.SkipCount);
        Assert.Equal(5, model.TakeCount);
    }

    [Fact]
    public void WithSkipAndTake_NegativeCounts_ThrowsArgumentOutOfRangeException()
    {
        var model = new QueryModel(typeof(TestEntity));

        Assert.Throws<ArgumentOutOfRangeException>(() => model.WithSkip(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => model.WithTake(-1));
    }

    [Fact]
    public void ToString_ReturnsFormattedSummary()
    {
        var model = new QueryModel(typeof(TestEntity))
            .WithSelect(new[] { "Id", "Name" })
            .WithWhere("Age > @age", new { age = 20 })
            .WithOrderBy("Name", false)
            .WithSkip(5)
            .WithTake(10);

        var str = model.ToString();

        Assert.Contains("Entity: TestEntity", str);
        Assert.Contains("Select: Id, Name", str);
        Assert.Contains("Where: Age > @age", str);
        Assert.Contains("OrderBy: Name ASC", str);
        Assert.Contains("Skip: 5", str);
        Assert.Contains("Take: 10", str);
    }
}
