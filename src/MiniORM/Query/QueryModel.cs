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
        return new QueryModel(EntityType)
        {
            SelectedColumns = columns,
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
        return new QueryModel(EntityType)
        {
            SelectedColumns = SelectedColumns,
            WhereClauses = WhereClauses,
            OrderByClauses = OrderByClauses,
            SkipCount = SkipCount,
            TakeCount = count
        };
    }
}
