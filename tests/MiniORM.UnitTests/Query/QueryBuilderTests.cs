using Xunit;
using MiniORM.Query;

namespace MiniORM.UnitTests.Query;

public class QueryBuilderTests
{
    private class DummyEntity
    {
        public int Id { get; set; }
    }

    private readonly QueryBuilder _builder = new();

    [Fact]
    public void CreateInitialModel_ReturnsNewQueryModel()
    {
        var model = _builder.CreateInitialModel(typeof(DummyEntity));

        Assert.NotNull(model);
        Assert.Equal(typeof(DummyEntity), model.EntityType);
    }

    [Fact]
    public void AddWhere_AppendsCondition()
    {
        var model = _builder.CreateInitialModel(typeof(DummyEntity));
        var updated = _builder.AddWhere(model, "Id = @id", new { id = 1 });

        Assert.Single(updated.WhereClauses);
        Assert.Equal("Id = @id", updated.WhereClauses[0].Condition);
    }

    [Fact]
    public void AddOrderBy_SingleColumnDefault_Ascending()
    {
        var model = _builder.CreateInitialModel(typeof(DummyEntity));
        var updated = _builder.AddOrderBy(model, "Name");

        Assert.Single(updated.OrderByClauses);
        Assert.Equal("Name", updated.OrderByClauses[0].Column);
        Assert.False(updated.OrderByClauses[0].Descending);
    }

    [Fact]
    public void AddOrderBy_SingleColumnWithDesc_Descending()
    {
        var model = _builder.CreateInitialModel(typeof(DummyEntity));
        var updated = _builder.AddOrderBy(model, "CreatedDate DESC");

        Assert.Single(updated.OrderByClauses);
        Assert.Equal("CreatedDate", updated.OrderByClauses[0].Column);
        Assert.True(updated.OrderByClauses[0].Descending);
    }

    [Fact]
    public void AddOrderBy_CommaSeparatedColumns_ParsesAll()
    {
        var model = _builder.CreateInitialModel(typeof(DummyEntity));
        var updated = _builder.AddOrderBy(model, "Name ASC, Age DESC, Id");

        Assert.Equal(3, updated.OrderByClauses.Count);
        Assert.Equal("Name", updated.OrderByClauses[0].Column);
        Assert.False(updated.OrderByClauses[0].Descending);

        Assert.Equal("Age", updated.OrderByClauses[1].Column);
        Assert.True(updated.OrderByClauses[1].Descending);

        Assert.Equal("Id", updated.OrderByClauses[2].Column);
        Assert.False(updated.OrderByClauses[2].Descending);
    }

    [Fact]
    public void AddOrderBy_InvalidDirection_ThrowsArgumentException()
    {
        var model = _builder.CreateInitialModel(typeof(DummyEntity));

        Assert.Throws<ArgumentException>(() => _builder.AddOrderBy(model, "Name INVALID"));
    }

    [Fact]
    public void SetSkipAndTake_UpdatesModel()
    {
        var model = _builder.CreateInitialModel(typeof(DummyEntity));
        var updated = _builder.SetTake(_builder.SetSkip(model, 15), 50);

        Assert.Equal(15, updated.SkipCount);
        Assert.Equal(50, updated.TakeCount);
    }

    [Fact]
    public void SetSelect_UpdatesSelectedColumns()
    {
        var model = _builder.CreateInitialModel(typeof(DummyEntity));
        var updated = _builder.SetSelect(model, "Id", "Name");

        Assert.Equal(new[] { "Id", "Name" }, updated.SelectedColumns);
    }
}
