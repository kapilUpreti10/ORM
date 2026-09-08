using MiniORM.Metadata;
using MiniORM.Query;

namespace MiniORM.Sql;

/// <summary>
/// Defines the contract for generating SQL statements and parameters from a QueryModel and EntityMetadata.
/// </summary>
internal interface ISqlGenerator
{
    /// <summary>
    /// Generates a SELECT query statement and parameters from the given query model and entity metadata.
    /// </summary>
    /// <param name="queryModel">The query model.</param>
    /// <param name="metadata">The entity metadata.</param>
    /// <returns>A <see cref="SqlResult"/> containing SQL string and parameters.</returns>
    SqlResult GenerateSelect(QueryModel queryModel, EntityMetadata metadata);

    /// <summary>
    /// Generates a COUNT query statement and parameters from the given query model and entity metadata.
    /// </summary>
    /// <param name="queryModel">The query model.</param>
    /// <param name="metadata">The entity metadata.</param>
    /// <returns>A <see cref="SqlResult"/> containing SQL string and parameters.</returns>
    SqlResult GenerateCount(QueryModel queryModel, EntityMetadata metadata);

    /// <summary>
    /// Generates an EXISTS query statement and parameters from the given query model and entity metadata.
    /// </summary>
    /// <param name="queryModel">The query model.</param>
    /// <param name="metadata">The entity metadata.</param>
    /// <returns>A <see cref="SqlResult"/> containing SQL string and parameters.</returns>
    SqlResult GenerateExists(QueryModel queryModel, EntityMetadata metadata);
}
