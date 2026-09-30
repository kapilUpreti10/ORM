using System.Data.Common;

namespace MiniORM.Batch;

/// <summary>
/// A single batch command: the generated SQL plus the parameters it expects.
/// </summary>
internal sealed class BatchCommand
{
    public BatchCommand(string sql, IReadOnlyList<DbParameter> parameters)
    {
        Sql = sql;
        Parameters = parameters;
    }

    public string Sql { get; }

    public IReadOnlyList<DbParameter> Parameters { get; }
}
