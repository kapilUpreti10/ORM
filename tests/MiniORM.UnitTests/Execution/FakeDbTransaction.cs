using System.Data;
using System.Data.Common;

namespace MiniORM.UnitTests.Execution;

/// <summary>
/// Fake DbTransaction for in-memory testing.
/// </summary>
internal sealed class FakeDbTransaction : DbTransaction
{
    private readonly FakeDbConnection _connection;
    private IsolationLevel _isolationLevel = IsolationLevel.ReadCommitted;

    public FakeDbTransaction(FakeDbConnection connection)
    {
        _connection = connection;
    }

    public override IsolationLevel IsolationLevel => _isolationLevel;
    protected override DbConnection DbConnection => _connection;

    public override void Commit() { }
    public override Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public override void Rollback() { }
    public override Task RollbackAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    protected override void Dispose(bool disposing) { }
}
