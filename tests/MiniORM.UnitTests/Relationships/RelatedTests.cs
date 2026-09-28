using System.Data;
using System.Linq.Expressions;
using MiniORM.Attributes;
using MiniORM.Exceptions;
using MiniORM.Logging;
using MiniORM.UnitTests.Execution;
using Xunit;

namespace MiniORM.UnitTests.Relationships;

public class RelatedTests
{
    public class User
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public class Order
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public decimal Total { get; set; }

        [NotMapped]
        public string InternalNote { get; set; } = string.Empty;
    }

    public class OrderItem
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public string Sku { get; set; } = string.Empty;
    }

    public class Product
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public class NoRelationship
    {
        public int Id { get; set; }
        public string Label { get; set; } = string.Empty;
    }

    public class CustomColumnOrder
    {
        public int Id { get; set; }

        [Column("owner_id")]
        public int UserId { get; set; }
    }

    public class ExplicitOrder
    {
        public int Id { get; set; }

        [ForeignKey(typeof(User))]
        public int OwnerRef { get; set; }
    }

    public class NoKeyParent
    {
        public string Label { get; set; } = string.Empty;
    }

    private static (Database Db, CountingLogger Logger) CreateDatabase(
        params (int Id, int UserId, decimal Total)[] rows)
    {
        var table = new DataTable("Orders");
        table.Columns.Add("Id", typeof(int));
        table.Columns.Add("UserId", typeof(int));
        table.Columns.Add("Total", typeof(decimal));

        foreach (var (id, userId, total) in rows)
        {
            table.Rows.Add(id, userId, total);
        }

        var connection = new FakeDbConnection(table);
        connection.Open();

        var logger = new CountingLogger();
        var db = new Database(connection, new FakeDbProvider(table), logger);
        return (db, logger);
    }

    private static (Database Db, CountingLogger Logger) CreateCustomColumnDatabase(
        params (int Id, int UserId)[] rows)
    {
        var table = new DataTable("Orders");
        table.Columns.Add("Id", typeof(int));
        table.Columns.Add("owner_id", typeof(int));

        foreach (var (id, userId) in rows)
        {
            table.Rows.Add(id, userId);
        }

        var connection = new FakeDbConnection(table);
        connection.Open();

        var logger = new CountingLogger();
        var db = new Database(connection, new FakeDbProvider(table), logger);
        return (db, logger);
    }

    [Fact]
    public void Related_WithExplicitSelectors_ReturnsOnlyMatchingRows()
    {
        var (db, _) = CreateDatabase((1, 10, 5m), (2, 10, 15m), (3, 20, 25m));

        var orders = db.Related<Order, User>(new User { Id = 10 }, u => u.Id, o => o.UserId);

        Assert.Equal(2, orders.Count);
        Assert.All(orders, o => Assert.Equal(10, o.UserId));
        Assert.Equal(new[] { 5m, 15m }, orders.Select(o => o.Total).ToArray());
    }

    [Fact]
    public void Related_WithNoMatchingRows_ReturnsEmpty()
    {
        var (db, _) = CreateDatabase((1, 10, 5m), (2, 20, 15m));

        var orders = db.Related<Order, User>(new User { Id = 99 }, u => u.Id, o => o.UserId);

        Assert.Empty(orders);
    }

    [Fact]
    public void Related_WithEmptyTable_ReturnsEmpty()
    {
        var (db, _) = CreateDatabase();

        var orders = db.Related<Order, User>(new User { Id = 1 }, u => u.Id, o => o.UserId);

        Assert.Empty(orders);
    }

    [Fact]
    public void Related_IssuesExactlyOneSelect()
    {
        var (db, logger) = CreateDatabase((1, 10, 5m), (2, 10, 15m), (3, 10, 25m));

        db.Related<Order, User>(new User { Id = 10 }, u => u.Id, o => o.UserId);

        var selects = logger.SqlEntries.Where(sql => sql.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase)).ToList();
        Assert.Single(selects);
    }

    [Fact]
    public void Related_GeneratesParameterisedForeignKeyPredicate()
    {
        var (db, logger) = CreateDatabase((1, 10, 5m));

        db.Related<Order, User>(new User { Id = 10 }, u => u.Id, o => o.UserId);

        var sql = Assert.Single(logger.SqlEntries);
        Assert.Contains("[UserId] = @related_Order_UserId", sql);
        Assert.DoesNotContain("= 10", sql);
    }

    [Fact]
    public void Related_ConventionOverload_ResolvesForeignKeyByConvention()
    {
        var (db, _) = CreateDatabase((1, 10, 5m), (2, 20, 15m));

        var orders = db.Related<Order, User>(new User { Id = 20 });

        Assert.Single(orders);
        Assert.Equal(20, orders[0].UserId);
    }

    [Fact]
    public void Related_ConventionOverload_UsesParentPrimaryKey()
    {
        var (db, logger) = CreateDatabase((1, 7, 5m), (2, 8, 15m));

        db.Related<Order, User>(new User { Id = 7 });

        Assert.Contains("[UserId] = @related_Order_UserId", Assert.Single(logger.SqlEntries));
    }

    [Fact]
    public void Related_ExplicitAttributeOverload_ResolvesForeignKey()
    {
        var table = new DataTable("Orders");
        table.Columns.Add("Id", typeof(int));
        table.Columns.Add("OwnerRef", typeof(int));
        table.Rows.Add(1, 10);
        table.Rows.Add(2, 20);

        var connection = new FakeDbConnection(table);
        connection.Open();
        var db = new Database(connection, new FakeDbProvider(table), new CountingLogger());

        var orders = db.Related<ExplicitOrder, User>(new User { Id = 10 });

        Assert.Single(orders);
        Assert.Equal(10, orders[0].OwnerRef);
    }

    [Fact]
    public void Related_CustomColumnName_UsesMappedColumn()
    {
        var (db, logger) = CreateCustomColumnDatabase((1, 10), (2, 20));

        var orders = db.Related<CustomColumnOrder, User>(new User { Id = 20 });

        Assert.Single(orders);
        Assert.Contains("[owner_id] = ", Assert.Single(logger.SqlEntries));
    }

    [Fact]
    public void Related_SupportsChainedRelationships()
    {
        var table = new DataTable("OrderItems");
        table.Columns.Add("Id", typeof(int));
        table.Columns.Add("OrderId", typeof(int));
        table.Columns.Add("Sku", typeof(string));
        table.Rows.Add(1, 100, "A");
        table.Rows.Add(2, 100, "B");
        table.Rows.Add(3, 200, "C");

        var connection = new FakeDbConnection(table);
        connection.Open();
        var db = new Database(connection, new FakeDbProvider(table), new CountingLogger());

        var items = db.Related<OrderItem, Order>(new Order { Id = 100 });

        Assert.Equal(2, items.Count);
        Assert.All(items, i => Assert.Equal(100, i.OrderId));
    }

    [Fact]
    public void Related_NullParent_ThrowsArgumentNullException()
    {
        var (db, _) = CreateDatabase((1, 10, 5m));

        Assert.Throws<ArgumentNullException>(() =>
            db.Related<Order, User>(null!, u => u.Id, o => o.UserId));
        Assert.Throws<ArgumentNullException>(() =>
            db.Related<Order, User>(null!));
    }

    [Fact]
    public void Related_NonForeignKeySelector_ThrowsMappingException()
    {
        var (db, _) = CreateDatabase((1, 10, 5m));

        var ex = Assert.Throws<MappingException>(() =>
            db.Related<Order, User>(new User { Id = 10 }, u => u.Id, o => o.Total));

        Assert.Equal(nameof(Order.Total), ex.PropertyName);
        Assert.Equal(typeof(Order), ex.EntityType);
    }

    [Fact]
    public void Related_UnmappedSelectorProperty_ThrowsMappingException()
    {
        var (db, _) = CreateDatabase((1, 10, 5m));

        var ex = Assert.Throws<MappingException>(() =>
            db.Related<Order, User>(new User { Id = 10 }, u => u.Id, o => o.InternalNote));

        Assert.Equal(nameof(Order.InternalNote), ex.PropertyName);
        Assert.Equal(typeof(Order), ex.EntityType);
    }

    [Fact]
    public void Related_NoMatchingForeignKey_ThrowsMappingException()
    {
        var (db, _) = CreateDatabase((1, 10, 5m));

        var ex = Assert.Throws<MappingException>(() =>
            db.Related<NoRelationship, User>(new User { Id = 10 }));

        Assert.Equal(typeof(NoRelationship), ex.EntityType);
        Assert.Contains("no foreign key referencing 'User'", ex.Message);
    }

    [Fact]
    public void Related_ParentWithoutKey_ThrowsMappingException()
    {
        var (db, _) = CreateDatabase((1, 10, 5m));

        Assert.Throws<MappingException>(() =>
            db.Related<NoRelationship, NoKeyParent>(new NoKeyParent { Label = "x" }));
    }

    [Fact]
    public void Related_NonPropertyExpression_ThrowsArgumentException()
    {
        var (db, _) = CreateDatabase((1, 10, 5m));

        Assert.Throws<ArgumentException>(() =>
            db.Related<Order, User>(new User { Id = 10 }, u => u.Id + 1, o => o.UserId));
    }

    [Fact]
    public async Task RelatedAsync_WithExplicitSelectors_ReturnsOnlyMatchingRows()
    {
        var (db, _) = CreateDatabase((1, 10, 5m), (2, 10, 15m), (3, 20, 25m));

        var orders = await db.RelatedAsync<Order, User>(new User { Id = 10 }, u => u.Id, o => o.UserId);

        Assert.Equal(2, orders.Count);
        Assert.All(orders, o => Assert.Equal(10, o.UserId));
    }

    [Fact]
    public async Task RelatedAsync_ConventionOverload_ResolvesForeignKeyByConvention()
    {
        var (db, _) = CreateDatabase((1, 10, 5m), (2, 20, 15m));

        var orders = await db.RelatedAsync<Order, User>(new User { Id = 10 });

        Assert.Single(orders);
        Assert.Equal(10, orders[0].UserId);
    }

    [Fact]
    public async Task RelatedAsync_WithNoMatchingRows_ReturnsEmpty()
    {
        var (db, _) = CreateDatabase((1, 10, 5m));

        var orders = await db.RelatedAsync<Order, User>(new User { Id = 99 }, u => u.Id, o => o.UserId);

        Assert.Empty(orders);
    }

    [Fact]
    public async Task RelatedAsync_IssuesExactlyOneSelect()
    {
        var (db, logger) = CreateDatabase((1, 10, 5m), (2, 10, 15m));

        await db.RelatedAsync<Order, User>(new User { Id = 10 }, u => u.Id, o => o.UserId);

        var selects = logger.SqlEntries.Where(sql => sql.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase)).ToList();
        Assert.Single(selects);
    }

    [Fact]
    public async Task RelatedAsync_HonoursCancellationToken()
    {
        var (db, _) = CreateDatabase((1, 10, 5m));

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            db.RelatedAsync<Order, User>(new User { Id = 10 }, u => u.Id, o => o.UserId, cts.Token));
    }

    [Fact]
    public async Task RelatedAsync_NullParent_ThrowsArgumentNullException()
    {
        var (db, _) = CreateDatabase((1, 10, 5m));

        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            db.RelatedAsync<Order, User>(null!, u => u.Id, o => o.UserId));
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            db.RelatedAsync<Order, User>(null!));
    }

    [Fact]
    public async Task RelatedAsync_NoMatchingForeignKey_ThrowsMappingException()
    {
        var (db, _) = CreateDatabase((1, 10, 5m));

        await Assert.ThrowsAsync<MappingException>(() =>
            db.RelatedAsync<NoRelationship, User>(new User { Id = 10 }));
    }

    private sealed class CountingLogger : ILogger
    {
        private readonly List<string> _sqlEntries = new();

        public IReadOnlyList<string> SqlEntries => _sqlEntries;

        public bool IsEnabled { get; set; } = true;

        public void Log(LogEntry entry)
        {
            if (!string.IsNullOrWhiteSpace(entry.Sql))
            {
                _sqlEntries.Add(entry.Sql!);
            }
        }
    }
}
