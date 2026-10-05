using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using MiniORM.Exceptions;
using MiniORM.Query;
using MiniORM.UnitTests.Execution;
using Xunit;

namespace MiniORM.UnitTests.Query;

public class QueryExecutorErrorHandlingTests
{
    private class TestUser
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Age { get; set; }
    }

    private class ThrowingCommand : DbCommand
    {
        private string _commandText = string.Empty;

        [AllowNull]
        public override string CommandText
        {
            get => _commandText;
            set => _commandText = value ?? string.Empty;
        }

        public override int CommandTimeout { get; set; }
        public override CommandType CommandType { get; set; }
        public override bool DesignTimeVisible { get; set; }
        public override UpdateRowSource UpdatedRowSource { get; set; }
        protected override DbConnection? DbConnection { get; set; }
        protected override DbParameterCollection DbParameterCollection { get; } = new FakeDbParameterCollection();
        protected override DbTransaction? DbTransaction { get; set; }

        public override void Cancel() { }
        public override void Prepare() { }
        public override int ExecuteNonQuery() => throw new FakeDbException("boom");
        public override object? ExecuteScalar() => throw new FakeDbException("boom");
        protected override DbParameter CreateDbParameter() => new FakeDbParameter();
        protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior) => throw new FakeDbException("boom");
    }

    private class ThrowingConnection : DbConnection
    {
        private ConnectionState _state = ConnectionState.Open;
        private string _connectionString = string.Empty;

        [AllowNull]
        public override string ConnectionString
        {
            get => _connectionString;
            set => _connectionString = value ?? string.Empty;
        }
        public override string Database => "Throwing";
        public override string DataSource => "InMemory";
        public override string ServerVersion => "1.0";
        public override ConnectionState State => _state;

        public override void Open() => _state = ConnectionState.Open;
        public override void Close() => _state = ConnectionState.Closed;
        public override void ChangeDatabase(string databaseName) { }
        protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) => new FakeDbTransaction(this);
        protected override DbCommand CreateDbCommand() => new ThrowingCommand();
    }

    private static Database CreateThrowingDatabase()
    {
        var table = new DataTable("ThrowUsers");
        table.Columns.Add("Id", typeof(int));
        table.Columns.Add("Name", typeof(string));
        table.Columns.Add("Age", typeof(int));
        table.Rows.Add(1, "Alice", 25);

        var provider = new FakeDbProvider(table);
        var connection = new ThrowingConnection();
        connection.Open();
        return new Database(connection, provider);
    }

    [Fact]
    public void List_WhenDbThrows_WrapsInQueryException()
    {
        var db = CreateThrowingDatabase();

        var ex = Assert.Throws<QueryException>(() => db.Query<TestUser>().List());

        Assert.Contains("query", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(ex.InnerException);
    }

    [Fact]
    public async Task ListAsync_WhenDbThrows_WrapsInQueryException()
    {
        var db = CreateThrowingDatabase();

        var ex = await Assert.ThrowsAsync<QueryException>(() => db.Query<TestUser>().ListAsync());

        Assert.NotNull(ex.InnerException);
    }

    [Fact]
    public void Count_WhenDbThrows_WrapsInQueryException()
    {
        var db = CreateThrowingDatabase();

        var ex = Assert.Throws<QueryException>(() => db.Query<TestUser>().Count());

        Assert.NotNull(ex.InnerException);
    }

    [Fact]
    public async Task CountAsync_WhenDbThrows_WrapsInQueryException()
    {
        var db = CreateThrowingDatabase();

        var ex = await Assert.ThrowsAsync<QueryException>(() => db.Query<TestUser>().CountAsync());

        Assert.NotNull(ex.InnerException);
    }

    [Fact]
    public void Exists_WhenDbThrows_WrapsInQueryException()
    {
        var db = CreateThrowingDatabase();

        var ex = Assert.Throws<QueryException>(() => db.Query<TestUser>().Exists());

        Assert.NotNull(ex.InnerException);
    }

    [Fact]
    public void First_EmptyTable_ThrowsInvalidOperation()
    {
        var (db, _) = CreateDatabaseWithTestData();

        Assert.Throws<InvalidOperationException>(() => db.Query<TestUser>().First());
    }

    [Fact]
    public void Single_EmptyTable_ThrowsInvalidOperation()
    {
        var (db, _) = CreateDatabaseWithTestData();

        Assert.Throws<InvalidOperationException>(() => db.Query<TestUser>().Single());
    }

    [Fact]
    public void Single_MultipleRows_ThrowsInvalidOperation()
    {
        var (db, _) = CreateDatabaseWithTestData((1, "Alice", 25), (2, "Bob", 30));

        Assert.Throws<InvalidOperationException>(() => db.Query<TestUser>().Single());
    }

    [Fact]
    public void QueryExecution_WhenNotDatabaseInstance_ThrowsQueryException()
    {
        var mockDb = new MockIdatabase();

        var ex = Assert.Throws<QueryException>(() => mockDb.Query<TestUser>().List());

        Assert.Contains("Database", ex.Message);
    }

    private static (Database db, DataTable table) CreateDatabaseWithTestData(params (int Id, string Name, int Age)[] rows)
    {
        var table = new DataTable("ErrorUsers");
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
}

internal sealed class FakeDbException : DbException
{
    public FakeDbException(string message) : base(message) { }
}

internal sealed class MockIdatabase : IDatabase
{
    public IQuery<T> Query<T>() where T : class => new Query<T>(this);

    public void Dispose() { }
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    public T? Get<T>(object id) where T : class => default;
    public Task<T?> GetAsync<T>(object id, CancellationToken cancellationToken = default) where T : class => Task.FromResult<T?>(default);
    public IReadOnlyList<TRelated> Related<TRelated, TParent>(TParent parent, Expression<Func<TParent, object?>> parentKeySelector, Expression<Func<TRelated, object?>> foreignKeySelector) where TRelated : class where TParent : class => Array.Empty<TRelated>();
    public Task<IReadOnlyList<TRelated>> RelatedAsync<TRelated, TParent>(TParent parent, Expression<Func<TParent, object?>> parentKeySelector, Expression<Func<TRelated, object?>> foreignKeySelector, CancellationToken cancellationToken = default) where TRelated : class where TParent : class => Task.FromResult<IReadOnlyList<TRelated>>(Array.Empty<TRelated>());
    public IReadOnlyList<TRelated> Related<TRelated, TParent>(TParent parent) where TRelated : class where TParent : class => Array.Empty<TRelated>();
    public Task<IReadOnlyList<TRelated>> RelatedAsync<TRelated, TParent>(TParent parent, CancellationToken cancellationToken = default) where TRelated : class where TParent : class => Task.FromResult<IReadOnlyList<TRelated>>(Array.Empty<TRelated>());
    public void Insert<T>(T entity) where T : class { }
    public Task InsertAsync<T>(T entity, CancellationToken cancellationToken = default) where T : class => Task.CompletedTask;
    public bool Update<T>(T entity) where T : class => false;
    public Task<bool> UpdateAsync<T>(T entity, CancellationToken cancellationToken = default) where T : class => Task.FromResult(false);
    public bool Delete<T>(object id) where T : class => false;
    public Task<bool> DeleteAsync<T>(object id, CancellationToken cancellationToken = default) where T : class => Task.FromResult(false);
    public void CreateTables(params Type[] entityTypes) { }
    public Task CreateTablesAsync(IReadOnlyList<Type> entityTypes, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public bool Delete<T>(T entity) where T : class => false;
    public Task<bool> DeleteAsync<T>(T entity, CancellationToken cancellationToken = default) where T : class => Task.FromResult(false);
    public int InsertMany<T>(IEnumerable<T> entities) where T : class => 0;
    public Task<int> InsertManyAsync<T>(IEnumerable<T> entities, CancellationToken cancellationToken = default) where T : class => Task.FromResult(0);
    public int UpdateMany<T>(IEnumerable<T> entities) where T : class => 0;
    public Task<int> UpdateManyAsync<T>(IEnumerable<T> entities, CancellationToken cancellationToken = default) where T : class => Task.FromResult(0);
    public int DeleteMany<T>(IEnumerable<T> entities) where T : class => 0;
    public Task<int> DeleteManyAsync<T>(IEnumerable<T> entities, CancellationToken cancellationToken = default) where T : class => Task.FromResult(0);
    public IReadOnlyList<T> Sql<T>(string sql, object? parameters = null) where T : class => Array.Empty<T>();
    public Task<IReadOnlyList<T>> SqlAsync<T>(string sql, object? parameters = null, CancellationToken cancellationToken = default) where T : class => Task.FromResult<IReadOnlyList<T>>(Array.Empty<T>());
    public int Execute(string sql, object? parameters = null) => 0;
    public Task<int> ExecuteAsync(string sql, object? parameters = null, CancellationToken cancellationToken = default) => Task.FromResult(0);
    public void Transaction(Action action) { }
    public Task TransactionAsync(Func<Task> action, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public global::MiniORM.Transactions.TransactionScope BeginTransaction() => throw new NotImplementedException();
    public Task<global::MiniORM.Transactions.TransactionScope> BeginTransactionAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
}
