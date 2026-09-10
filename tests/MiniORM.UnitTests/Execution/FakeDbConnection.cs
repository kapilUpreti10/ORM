using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;

namespace MiniORM.UnitTests.Execution;

/// <summary>
/// An in-memory fake ADO.NET connection for unit testing query execution.
/// Wraps a DataTable as the backing data source.
/// </summary>
internal sealed class FakeDbConnection : DbConnection
{
    private ConnectionState _state = ConnectionState.Closed;
    private readonly DataTable _dataTable;
    private string _database = string.Empty;

    public FakeDbConnection(DataTable dataTable)
    {
        _dataTable = dataTable ?? throw new ArgumentNullException(nameof(dataTable));
        _database = dataTable.TableName;
    }

    [AllowNull]
    public override string ConnectionString
    {
        get => _database;
        set => _database = value ?? string.Empty;
    }

    public override string Database => _database;

    public override string DataSource => "InMemory";

    public override string ServerVersion => "InMemory.1.0";

    public override ConnectionState State => _state;

    public override void Open()
    {
        _state = ConnectionState.Open;
    }

    public override Task OpenAsync(CancellationToken cancellationToken = default)
    {
        _state = ConnectionState.Open;
        return Task.CompletedTask;
    }

    protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel)
    {
        return new FakeDbTransaction(this);
    }

    public override void ChangeDatabase(string databaseName)
    {
        _database = databaseName;
    }

    public override void Close()
    {
        _state = ConnectionState.Closed;
    }

    protected override DbCommand CreateDbCommand()
    {
        return new FakeDbCommand(this, _dataTable);
    }

    protected override DbProviderFactory? DbProviderFactory => null;

    internal DataTable DataTable => _dataTable;
}
