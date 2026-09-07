namespace MiniORM.Query;

/// <summary>
/// Represents the internal state of a query being built.
/// This is an immutable model that accumulates query clauses.
/// </summary>
internal sealed class QueryModel
{
    public Type EntityType { get; init; }
    public IReadOnlyList<string>? SelectedColumns { get; init; }
    public IReadOnlyList<(string Condition, object? Parameters)> WhereClauses { get; init; } = Array.Empty<(string, object?)>();
    public IReadOnlyList<(string Column, bool Descending)> OrderByClauses { get; init; } = Array.Empty<(string, bool)>();
    public int? SkipCount { get; init; }
    public int? TakeCount { get; init; }

    public QueryModel(Type entityType)
    {
        EntityType = entityType ?? throw new ArgumentNullException(nameof(entityType));
    }

    /// <summary>
    /// Creates a copy of this model with additional WHERE clause.
    /// </summary>
    public QueryModel WithWhere(string condition, object? parameters)
    {
        if (string.IsNullOrWhiteSpace(condition))
        {
            throw new ArgumentException("WHERE condition cannot be null or empty.", nameof(condition));
        }

        var clauses = new List<(string, object?)>(WhereClauses)
        {
            (condition, parameters)
        };

        return new QueryModel(EntityType)
        {
            SelectedColumns = SelectedColumns,
            WhereClauses = clauses,
            OrderByClauses = OrderByClauses,
            SkipCount = SkipCount,
            TakeCount = TakeCount
        };
    }

    /// <summary>
    /// Creates a copy of this model with additional ORDER BY clause.
    /// </summary>
    public QueryModel WithOrderBy(string column, bool descending)
    {
        if (string.IsNullOrWhiteSpace(column))
        {
            throw new ArgumentException("ORDER BY column cannot be null or empty.", nameof(column));
        }

        var clauses = new List<(string, bool)>(OrderByClauses)
        {
            (column, descending)
        };

        return new QueryModel(EntityType)
        {
            SelectedColumns = SelectedColumns,
            WhereClauses = WhereClauses,
            OrderByClauses = clauses,
            SkipCount = SkipCount,
            TakeCount = TakeCount
        };
    }

    /// <summary>
    /// Creates a copy of this model with column selection.
    /// </summary>
    public QueryModel WithSelect(IReadOnlyList<string> columns)
    {
        if (columns is null || columns.Count == 0)
        {
            throw new ArgumentException("Selected columns cannot be null or empty.", nameof(columns));
        }

        foreach (var col in columns)
        {
            if (string.IsNullOrWhiteSpace(col))
            {
                throw new ArgumentException("Column names cannot be null or empty.", nameof(columns));
            }
        }

        return new QueryModel(EntityType)
        {
            SelectedColumns = new List<string>(columns),
            WhereClauses = WhereClauses,
            OrderByClauses = OrderByClauses,
            SkipCount = SkipCount,
            TakeCount = TakeCount
        };
    }

    /// <summary>
    /// Creates a copy of this model with SKIP applied.
    /// </summary>
    public QueryModel WithSkip(int count)
    {
        if (count < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(count), "Skip count cannot be negative.");
        }

        return new QueryModel(EntityType)
        {
            SelectedColumns = SelectedColumns,
            WhereClauses = WhereClauses,
            OrderByClauses = OrderByClauses,
            SkipCount = count,
            TakeCount = TakeCount
        };
    }

    /// <summary>
    /// Creates a copy of this model with TAKE applied.
    /// </summary>
    public QueryModel WithTake(int count)
    {
        if (count < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(count), "Take count cannot be negative.");
        }

        return new QueryModel(EntityType)
        {
            SelectedColumns = SelectedColumns,
            WhereClauses = WhereClauses,
            OrderByClauses = OrderByClauses,
            SkipCount = SkipCount,
            TakeCount = count
        };
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var parts = new List<string> { $"Entity: {EntityType.Name}" };

        if (SelectedColumns is not null && SelectedColumns.Count > 0)
        {
            parts.Add($"Select: {string.Join(", ", SelectedColumns)}");
        }

        if (WhereClauses.Count > 0)
        {
            parts.Add($"Where: {string.Join(" AND ", WhereClauses.Select(w => w.Condition))}");
        }

        if (OrderByClauses.Count > 0)
        {
            parts.Add($"OrderBy: {string.Join(", ", OrderByClauses.Select(o => $"{o.Column} {(o.Descending ? "DESC" : "ASC")}"))}");
        }

        if (SkipCount.HasValue)
        {
            parts.Add($"Skip: {SkipCount.Value}");
        }

        if (TakeCount.HasValue)
        {
            parts.Add($"Take: {TakeCount.Value}");
        }

        return string.Join(" | ", parts);
    }
}
