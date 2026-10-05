using System.Data.Common;
using System.Linq.Expressions;
using MiniORM.Exceptions;
using Xunit;
using MiniORM.Providers;
using MiniORM.Query;

namespace MiniORM.UnitTests.Query;

public class QueryTests
{
    private class UserEntity
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Age { get; set; }
    }

    private class TestDb : IDatabase
    {
        public ISqlProvider Provider => null!;
        public Logging.ILogger Logger => null!;
        public DbTransaction? CurrentTransaction => null;

        public DbConnection GetOpenConnection() => throw new NotImplementedException();
        public Task<DbConnection> GetOpenConnectionAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public IQuery<T> Query<T>() where T : class => new Query<T>(this);
        public T? Get<T>(object id) where T : class => throw new NotImplementedException();
        public Task<T?> GetAsync<T>(object id, CancellationToken cancellationToken = default) where T : class => throw new NotImplementedException();
        public IReadOnlyList<TRelated> Related<TRelated, TParent>(TParent parent, Expression<Func<TParent, object?>> parentKeySelector, Expression<Func<TRelated, object?>> foreignKeySelector) where TRelated : class where TParent : class => throw new NotImplementedException();
        public Task<IReadOnlyList<TRelated>> RelatedAsync<TRelated, TParent>(TParent parent, Expression<Func<TParent, object?>> parentKeySelector, Expression<Func<TRelated, object?>> foreignKeySelector, CancellationToken cancellationToken = default) where TRelated : class where TParent : class => throw new NotImplementedException();
        public IReadOnlyList<TRelated> Related<TRelated, TParent>(TParent parent) where TRelated : class where TParent : class => throw new NotImplementedException();
        public Task<IReadOnlyList<TRelated>> RelatedAsync<TRelated, TParent>(TParent parent, CancellationToken cancellationToken = default) where TRelated : class where TParent : class => throw new NotImplementedException();
        public void Insert<T>(T entity) where T : class => throw new NotImplementedException();
        public Task InsertAsync<T>(T entity, CancellationToken cancellationToken = default) where T : class => throw new NotImplementedException();
        public bool Update<T>(T entity) where T : class => throw new NotImplementedException();
        public Task<bool> UpdateAsync<T>(T entity, CancellationToken cancellationToken = default) where T : class => throw new NotImplementedException();
        public bool Delete<T>(object id) where T : class => throw new NotImplementedException();
        public Task<bool> DeleteAsync<T>(object id, CancellationToken cancellationToken = default) where T : class => throw new NotImplementedException();
        public bool Delete<T>(T entity) where T : class => throw new NotImplementedException();
        public Task<bool> DeleteAsync<T>(T entity, CancellationToken cancellationToken = default) where T : class => throw new NotImplementedException();
        public int InsertMany<T>(IEnumerable<T> entities) where T : class => throw new NotImplementedException();
        public Task<int> InsertManyAsync<T>(IEnumerable<T> entities, CancellationToken cancellationToken = default) where T : class => throw new NotImplementedException();
        public int UpdateMany<T>(IEnumerable<T> entities) where T : class => throw new NotImplementedException();
        public Task<int> UpdateManyAsync<T>(IEnumerable<T> entities, CancellationToken cancellationToken = default) where T : class => throw new NotImplementedException();
        public void CreateTables(params Type[] entityTypes) => throw new NotImplementedException();
        public Task CreateTablesAsync(IReadOnlyList<Type> entityTypes, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public int DeleteMany<T>(IEnumerable<T> entities) where T : class => throw new NotImplementedException();
        public Task<int> DeleteManyAsync<T>(IEnumerable<T> entities, CancellationToken cancellationToken = default) where T : class => throw new NotImplementedException();
        public IReadOnlyList<T> Sql<T>(string sql, object? parameters = null) where T : class => throw new NotImplementedException();
        public Task<IReadOnlyList<T>> SqlAsync<T>(string sql, object? parameters = null, CancellationToken cancellationToken = default) where T : class => throw new NotImplementedException();
        public int Execute(string sql, object? parameters = null) => throw new NotImplementedException();
        public Task<int> ExecuteAsync(string sql, object? parameters = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public void Transaction(Action action) => throw new NotImplementedException();
        public Task TransactionAsync(Func<Task> action, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public global::MiniORM.Transactions.TransactionScope BeginTransaction() => throw new NotImplementedException();
        public Task<global::MiniORM.Transactions.TransactionScope> BeginTransactionAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public void Dispose() { }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private readonly IDatabase _db = new TestDb();

    [Fact]
    public void Constructor_NullDatabase_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new Query<UserEntity>(null!));
    }

    [Fact]
    public void Constructor_ValidDatabase_InitializesModel()
    {
        var query = new Query<UserEntity>(_db);

        Assert.NotNull(query.Model);
        Assert.Equal(typeof(UserEntity), query.Model.EntityType);
    }

    [Fact]
    public void Where_ReturnsNewQueryInstanceWithWhereCondition()
    {
        var q1 = new Query<UserEntity>(_db);
        var q2 = (Query<UserEntity>)q1.Where("Age > @age", new { age = 18 });

        Assert.NotSame(q1, q2);
        Assert.Empty(q1.Model.WhereClauses);
        Assert.Single(q2.Model.WhereClauses);
        Assert.Equal("Age > @age", q2.Model.WhereClauses[0].Condition);
    }

    [Fact]
    public void OrderBy_ReturnsNewQueryInstanceWithOrderBy()
    {
        var q1 = new Query<UserEntity>(_db);
        var q2 = (Query<UserEntity>)q1.OrderBy("Name DESC");

        Assert.NotSame(q1, q2);
        Assert.Empty(q1.Model.OrderByClauses);
        Assert.Single(q2.Model.OrderByClauses);
        Assert.Equal("Name", q2.Model.OrderByClauses[0].Column);
        Assert.True(q2.Model.OrderByClauses[0].Descending);
    }

    [Fact]
    public void SkipAndTake_ReturnsNewQueryInstanceWithPagination()
    {
        var q1 = new Query<UserEntity>(_db);
        var q2 = (Query<UserEntity>)q1.Skip(20).Take(10);

        Assert.NotSame(q1, q2);
        Assert.Null(q1.Model.SkipCount);
        Assert.Null(q1.Model.TakeCount);
        Assert.Equal(20, q2.Model.SkipCount);
        Assert.Equal(10, q2.Model.TakeCount);
    }

    [Fact]
    public void Select_ReturnsNewQueryInstanceWithSelectedColumns()
    {
        var q1 = new Query<UserEntity>(_db);
        var q2 = (Query<UserEntity>)q1.Select("Id", "Name");

        Assert.NotSame(q1, q2);
        Assert.Null(q1.Model.SelectedColumns);
        Assert.Equal(new[] { "Id", "Name" }, q2.Model.SelectedColumns);
    }

    [Fact]
    public void ExecutionMethods_ThrowQueryException_WhenNotDatabaseInstance()
    {
        var query = new Query<UserEntity>(_db);

        Assert.Throws<QueryException>(() => query.List());
        Assert.ThrowsAsync<QueryException>(() => query.ListAsync());
        Assert.Throws<QueryException>(() => query.First());
        Assert.ThrowsAsync<QueryException>(() => query.FirstAsync());
        Assert.Throws<QueryException>(() => query.FirstOrDefault());
        Assert.ThrowsAsync<QueryException>(() => query.FirstOrDefaultAsync());
        Assert.Throws<QueryException>(() => query.Single());
        Assert.ThrowsAsync<QueryException>(() => query.SingleAsync());
        Assert.Throws<QueryException>(() => query.Count());
        Assert.ThrowsAsync<QueryException>(() => query.CountAsync());
        Assert.Throws<QueryException>(() => query.Exists());
        Assert.ThrowsAsync<QueryException>(() => query.ExistsAsync());
    }
}
