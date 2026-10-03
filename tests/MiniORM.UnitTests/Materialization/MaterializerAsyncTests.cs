using System.Data;
using MiniORM.Materialization;
using MiniORM.Metadata;
using MiniORM.UnitTests.Execution;
using Xunit;

namespace MiniORM.UnitTests.Materialization;

[Collection("ConfigurationState")]
public class MaterializerAsyncTests
{
    private class TestProduct
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
    }

    private static (FakeDbDataReader reader, EntityMetadata metadata) CreateTestEnvironment(params (int Id, string Name, decimal Price)[] items)
    {
        var dt = new DataTable();
        dt.Columns.Add("Id", typeof(int));
        dt.Columns.Add("Name", typeof(string));
        dt.Columns.Add("Price", typeof(decimal));

        foreach (var item in items)
        {
            dt.Rows.Add(item.Id, item.Name, item.Price);
        }

        var rows = dt.Rows.Cast<DataRow>().ToArray();
        var reader = new FakeDbDataReader(rows, dt.Columns);
        var metadata = MetadataCache.Get<TestProduct>();

        return (reader, metadata);
    }

    [Fact]
    public async Task MaterializeAllAsync_NullReader_ThrowsArgumentNullException()
    {
        var materializer = new Materializer<TestProduct>();
        var metadata = MetadataCache.Get<TestProduct>();

        await Assert.ThrowsAsync<ArgumentNullException>(() => materializer.MaterializeAllAsync(null!, metadata));
    }

    [Fact]
    public async Task MaterializeAllAsync_NullMetadata_ThrowsArgumentNullException()
    {
        var materializer = new Materializer<TestProduct>();
        var (reader, _) = CreateTestEnvironment();

        await Assert.ThrowsAsync<ArgumentNullException>(() => materializer.MaterializeAllAsync(reader, null!));
    }

    [Fact]
    public async Task MaterializeAllAsync_ValidDataReader_MaterializesAllEntities()
    {
        var (reader, metadata) = CreateTestEnvironment(
            (1, "Laptop", 999.99m),
            (2, "Mouse", 29.99m));

        var materializer = new Materializer<TestProduct>();
        var results = await materializer.MaterializeAllAsync(reader, metadata);

        Assert.NotNull(results);
        Assert.Equal(2, results.Count);
        Assert.Equal("Laptop", results[0].Name);
        Assert.Equal(999.99m, results[0].Price);
        Assert.Equal("Mouse", results[1].Name);
        Assert.Equal(29.99m, results[1].Price);
    }

    [Fact]
    public async Task MaterializeAllAsync_CancellationTokenCanceled_ThrowsOperationCanceledException()
    {
        var (reader, metadata) = CreateTestEnvironment((1, "Phone", 499.99m));
        var materializer = new Materializer<TestProduct>();
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => materializer.MaterializeAllAsync(reader, metadata, cts.Token));
    }
}