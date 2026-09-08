using System.Data.Common;

namespace MiniORM.Sql;

/// <summary>
/// Represents the result of SQL generation, containing the SQL query text and associated parameters.
/// </summary>
public sealed class SqlResult
{
    /// <summary>
    /// Gets the generated SQL string.
    /// </summary>
    public string Sql { get; }

    /// <summary>
    /// Gets the collection of DbParameters for the SQL query.
    /// </summary>
    public IReadOnlyList<DbParameter> Parameters { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="SqlResult"/> class.
    /// </summary>
    /// <param name="sql">The SQL query string.</param>
    /// <param name="parameters">The list of DbParameter objects.</param>
    public SqlResult(string sql, IReadOnlyList<DbParameter>? parameters = null)
    {
        Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        Parameters = parameters ?? Array.Empty<DbParameter>();
    }
}
