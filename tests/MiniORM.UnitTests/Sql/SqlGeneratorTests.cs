using MiniORM.Attributes;
using MiniORM.Metadata;
using MiniORM.Query;
using MiniORM.Sql;
using MiniORM.SqlServer;
using Xunit;

namespace MiniORM.UnitTests.Sql;

public class SqlGeneratorTests
{
    private readonly SqlServerProvider _provider = new();
    private readonly SqlGenerator _generator;

    public SqlGeneratorTests()
    {
        _generator = new SqlGenerator(_provider);
    }

    [Table("users")]
    private class TestUser
    {
        [Key]
        public int Id { get; set; }

        [Column("user_name")]
        public string Name { get; set; } = string.Empty;

        public int Age { get; set; }
    }

    [Table("products", Schema = "catalog")]
    private class TestProduct
    {
        [Key]
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
    }

    [Fact]
    public void GenerateSelect_BasicEntity_GeneratesSelectAllColumns()
    {
        var metadata = MetadataBuilder.Build(typeof(TestUser));
        var model = new QueryModel(typeof(TestUser));

        var result = _generator.GenerateSelect(model, metadata);

        Assert.Equal("SELECT [Id], [user_name], [Age] FROM [users]", result.Sql);
        Assert.Empty(result.Parameters);
    }

    [Fact]
    public void GenerateSelect_WithCustomSchema_GeneratesSchemaQualifiedTableName()
    {
        var metadata = MetadataBuilder.Build(typeof(TestProduct));
        var model = new QueryModel(typeof(TestProduct));

        var result = _generator.GenerateSelect(model, metadata);

        Assert.Equal("SELECT [Id], [Title] FROM [catalog].[products]", result.Sql);
    }

    [Fact]
    public void GenerateSelect_WithSelectedColumns_GeneratesColumnProjection()
    {
        var metadata = MetadataBuilder.Build(typeof(TestUser));
        var model = new QueryModel(typeof(TestUser)).WithSelect(new[] { "Name", "Age" });

        var result = _generator.GenerateSelect(model, metadata);

        Assert.Equal("SELECT [user_name], [Age] FROM [users]", result.Sql);
    }

    [Fact]
    public void GenerateSelect_WithWhereClauseAndParameters_GeneratesWhereAndParameters()
    {
        var metadata = MetadataBuilder.Build(typeof(TestUser));
        var model = new QueryModel(typeof(TestUser)).WithWhere("Age > @age", new { age = 18 });

        var result = _generator.GenerateSelect(model, metadata);

        Assert.Equal("SELECT [Id], [user_name], [Age] FROM [users] WHERE Age > @age", result.Sql);
        Assert.Single(result.Parameters);
        Assert.Equal("@age", result.Parameters[0].ParameterName);
        Assert.Equal(18, result.Parameters[0].Value);
    }

    [Fact]
    public void GenerateSelect_WithMultipleWhereClauses_GeneratesCombinedWhere()
    {
        var metadata = MetadataBuilder.Build(typeof(TestUser));
        var model = new QueryModel(typeof(TestUser))
            .WithWhere("Age > @age", new { age = 18 })
            .WithWhere("user_name = @name", new { name = "John" });

        var result = _generator.GenerateSelect(model, metadata);

        Assert.Equal("SELECT [Id], [user_name], [Age] FROM [users] WHERE (Age > @age) AND (user_name = @name)", result.Sql);
        Assert.Equal(2, result.Parameters.Count);
    }

    [Fact]
    public void GenerateSelect_WithOrderBy_GeneratesOrderByClause()
    {
        var metadata = MetadataBuilder.Build(typeof(TestUser));
        var model = new QueryModel(typeof(TestUser))
            .WithOrderBy("Name", descending: false)
            .WithOrderBy("Age", descending: true);

        var result = _generator.GenerateSelect(model, metadata);

        Assert.Equal("SELECT [Id], [user_name], [Age] FROM [users] ORDER BY [user_name] ASC, [Age] DESC", result.Sql);
    }

    [Fact]
    public void GenerateSelect_WithSkipAndTake_GeneratesPaginationSql()
    {
        var metadata = MetadataBuilder.Build(typeof(TestUser));
        var model = new QueryModel(typeof(TestUser))
            .WithOrderBy("Name", descending: false)
            .WithSkip(10)
            .WithTake(5);

        var result = _generator.GenerateSelect(model, metadata);

        Assert.Equal("SELECT [Id], [user_name], [Age] FROM [users] ORDER BY [user_name] ASC OFFSET 10 ROWS FETCH NEXT 5 ROWS ONLY", result.Sql);
    }

    [Fact]
    public void GenerateCount_WithWhere_GeneratesCountQuery()
    {
        var metadata = MetadataBuilder.Build(typeof(TestUser));
        var model = new QueryModel(typeof(TestUser)).WithWhere("Age > @age", new { age = 21 });

        var result = _generator.GenerateCount(model, metadata);

        Assert.Equal("SELECT COUNT(*) FROM [users] WHERE Age > @age", result.Sql);
        Assert.Single(result.Parameters);
        Assert.Equal(21, result.Parameters[0].Value);
    }

    [Fact]
    public void GenerateExists_WithWhere_GeneratesExistsQuery()
    {
        var metadata = MetadataBuilder.Build(typeof(TestUser));
        var model = new QueryModel(typeof(TestUser)).WithWhere("Age > @age", new { age = 21 });

        var result = _generator.GenerateExists(model, metadata);

        Assert.Equal("SELECT CASE WHEN EXISTS (SELECT 1 FROM [users] WHERE Age > @age) THEN 1 ELSE 0 END", result.Sql);
        Assert.Single(result.Parameters);
    }

    [Fact]
    public void GenerateSelect_Throws_WhenNullArgumentsPassed()
    {
        var metadata = MetadataBuilder.Build(typeof(TestUser));
        var model = new QueryModel(typeof(TestUser));

        Assert.Throws<ArgumentNullException>(() => _generator.GenerateSelect(null!, metadata));
        Assert.Throws<ArgumentNullException>(() => _generator.GenerateSelect(model, null!));
    }
}
