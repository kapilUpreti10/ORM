using System.Data.Common;

namespace MiniORM.Materialization;

/// <summary>
/// Caches column ordinals for a DbDataReader to allow fast integer index lookups.
/// </summary>
internal sealed class ColumnOrdinalMap
{
    private readonly Dictionary<string, int> _ordinals;

    /// <summary>
    /// Initializes a new instance of the <see cref="ColumnOrdinalMap"/> class from a reader.
    /// </summary>
    /// <param name="reader">The active DbDataReader.</param>
    public ColumnOrdinalMap(DbDataReader reader)
    {
        if (reader is null) throw new ArgumentNullException(nameof(reader));

        _ordinals = new Dictionary<string, int>(reader.FieldCount, StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < reader.FieldCount; i++)
        {
            var columnName = reader.GetName(i);
            if (!string.IsNullOrEmpty(columnName) && !_ordinals.ContainsKey(columnName))
            {
                _ordinals[columnName] = i;
            }
        }
    }

    /// <summary>
    /// Gets the ordinal index for a column name.
    /// </summary>
    /// <param name="columnName">The column name.</param>
    /// <param name="ordinal">The output ordinal index.</param>
    /// <returns>True if found; otherwise false.</returns>
    public bool TryGetOrdinal(string columnName, out int ordinal)
    {
        if (string.IsNullOrEmpty(columnName))
        {
            ordinal = -1;
            return false;
        }

        return _ordinals.TryGetValue(columnName, out ordinal);
    }
}
