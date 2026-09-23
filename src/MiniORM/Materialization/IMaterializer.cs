using System.Data.Common;
using MiniORM.Metadata;

namespace MiniORM.Materialization;

/// <summary>
/// Defines the contract for materializing ADO.NET DbDataReader rows into domain entity objects.
/// </summary>
/// <typeparam name="T">The entity type.</typeparam>
internal interface IMaterializer<T> where T : class
{
    /// <summary>
    /// Materializes the current row of the DataReader into an entity instance of type <typeparamref name="T"/>.
    /// </summary>
    /// <param name="reader">The active database data reader positioned at a row.</param>
    /// <param name="metadata">The entity metadata mapping definition.</param>
    /// <returns>A hydrated entity instance.</returns>
    T MaterializeRow(DbDataReader reader, EntityMetadata metadata);

    /// <summary>
    /// Materializes all remaining rows in the DataReader into a list of entity instances.
    /// </summary>
    /// <param name="reader">The active database data reader.</param>
    /// <param name="metadata">The entity metadata mapping definition.</param>
    /// <returns>A list of hydrated entity instances.</returns>
    IReadOnlyList<T> MaterializeAll(DbDataReader reader, EntityMetadata metadata);

    /// <summary>
    /// Materializes all remaining rows in the DataReader into a list of entity instances (async).
    /// </summary>
    /// <param name="reader">The active database data reader.</param>
    /// <param name="metadata">The entity metadata mapping definition.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A list of hydrated entity instances.</returns>
    Task<IReadOnlyList<T>> MaterializeAllAsync(DbDataReader reader, EntityMetadata metadata, CancellationToken cancellationToken = default);
}
