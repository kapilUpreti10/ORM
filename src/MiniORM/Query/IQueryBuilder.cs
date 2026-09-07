namespace MiniORM.Query;

/// <summary>
/// Defines methods for constructing and manipulating query models.
/// </summary>
internal interface IQueryBuilder
{
    /// <summary>
    /// Creates an initial, empty QueryModel for an entity type.
    /// </summary>
    QueryModel CreateInitialModel(Type entityType);

    /// <summary>
    /// Adds a WHERE clause condition and parameters to the query model.
    /// </summary>
    QueryModel AddWhere(QueryModel model, string condition, object? parameters);

    /// <summary>
    /// Parses an ORDER BY column expression (e.g. "Name DESC" or "Age ASC, Name") and adds to query model.
    /// </summary>
    QueryModel AddOrderBy(QueryModel model, string columnExpression);

    /// <summary>
    /// Sets the row skip count for pagination.
    /// </summary>
    QueryModel SetSkip(QueryModel model, int count);

    /// <summary>
    /// Sets the row take count for pagination.
    /// </summary>
    QueryModel SetTake(QueryModel model, int count);

    /// <summary>
    /// Sets the selected columns for projection.
    /// </summary>
    QueryModel SetSelect(QueryModel model, params string[] columns);
}
