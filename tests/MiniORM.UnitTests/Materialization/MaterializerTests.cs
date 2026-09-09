using System.Data;
using MiniORM.Metadata;
using MiniORM.Materialization;
using Xunit;

namespace MiniORM.UnitTests.Materialization;

internal class TestMaterializerEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Age { get; set; }
    public string? Email { get; set; }
    public bool IsActive { get; set; }
}

public class MaterializerTests
{
    [Fact]
    public void MaterializeRow_HydratesEntityFromReader()
    {
        var table = new DataTable();
        table.Columns.Add("Id", typeof(int));
        table.Columns.Add("Name", typeof(string));
        table.Columns.Add("Age", typeof(int));
        table.Rows.Add(1, "John", 25);

        using var reader = table.CreateDataReader();
        reader.Read();

        var metadata = MetadataBuilder.Build(typeof(TestMaterializerEntity));
        var materializer = new Materializer<TestMaterializerEntity>();

        var entity = materializer.MaterializeRow(reader, metadata);

        Assert.Equal(1, entity.Id);
        Assert.Equal("John", entity.Name);
        Assert.Equal(25, entity.Age);
        Assert.Null(entity.Email);
        Assert.False(entity.IsActive);
    }

    [Fact]
    public void MaterializeAll_HydratesMultipleEntities()
    {
        var table = new DataTable();
        table.Columns.Add("Id", typeof(int));
        table.Columns.Add("Name", typeof(string));
        table.Rows.Add(1, "John");
        table.Rows.Add(2, "Jane");

        using var reader = table.CreateDataReader();

        var metadata = MetadataBuilder.Build(typeof(TestMaterializerEntity));
        var materializer = new Materializer<TestMaterializerEntity>();

        var entities = materializer.MaterializeAll(reader, metadata);

        Assert.Equal(2, entities.Count);
        Assert.Equal("John", entities[0].Name);
        Assert.Equal("Jane", entities[1].Name);
    }

    [Fact]
    public void MaterializeRow_HandlesDBNullAsNull()
    {
        var table = new DataTable();
        table.Columns.Add("Id", typeof(int));
        table.Columns.Add("Name", typeof(string));
        table.Columns.Add("Email", typeof(string));
        table.Rows.Add(1, DBNull.Value, DBNull.Value);

        using var reader = table.CreateDataReader();
        reader.Read();

        var metadata = MetadataBuilder.Build(typeof(TestMaterializerEntity));
        var materializer = new Materializer<TestMaterializerEntity>();

        var entity = materializer.MaterializeRow(reader, metadata);

        Assert.Null(entity.Name);
        Assert.Null(entity.Email);
    }
}
