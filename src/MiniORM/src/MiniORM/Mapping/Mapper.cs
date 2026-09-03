using MiniORM.Metadata;

namespace MiniORM.Mapping;

/// <summary>
/// Coordinates entity mapping operations.
/// Provides a unified API for the rest of the ORM to access mapping information.
/// </summary>
internal static class Mapper
{
    /// <summary>
    /// Gets the table name for an entity type.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <returns>The table name.</returns>
    public static string GetTableName<T>() where T : class
    {
        var metadata = MetadataCache.Get<T>();
        return metadata.TableName;
    }

    /// <summary>
    /// Gets the schema name for an entity type.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <returns>The schema name, or null for default schema.</returns>
    public static string? GetSchema<T>() where T : class
    {
        var metadata = MetadataCache.Get<T>();
        return metadata.Schema;
    }

    /// <summary>
    /// Gets the primary key property name for an entity type.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <returns>The primary key property name, or null if no key is defined.</returns>
    public static string? GetKeyName<T>() where T : class
    {
        var metadata = MetadataCache.Get<T>();
        return metadata.KeyProperty?.PropertyName;
    }

    /// <summary>
    /// Gets the primary key column name for an entity type.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <returns>The primary key column name, or null if no key is defined.</returns>
    public static string? GetKeyColumn<T>() where T : class
    {
        var metadata = MetadataCache.Get<T>();
        return metadata.KeyProperty?.ColumnName;
    }

    /// <summary>
    /// Gets all column names for an entity type.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <returns>List of column names.</returns>
    public static IReadOnlyList<string> GetColumns<T>() where T : class
    {
        var metadata = MetadataCache.Get<T>();
        return metadata.GetColumnNames().ToList();
    }

    /// <summary>
    /// Gets non-key column names for an entity type (for INSERT operations).
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <returns>List of non-key column names.</returns>
    public static IReadOnlyList<string> GetNonKeyColumns<T>() where T : class
    {
        var metadata = MetadataCache.Get<T>();
        return metadata.GetNonKeyColumnNames().ToList();
    }

    /// <summary>
    /// Gets the full entity metadata for an entity type.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <returns>Complete entity metadata.</returns>
    public static EntityMetadata GetMetadata<T>() where T : class
    {
        return MetadataCache.Get<T>();
    }

    /// <summary>
    /// Gets the full entity metadata for an entity type.
    /// </summary>
    /// <param name="entityType">The entity type.</param>
    /// <returns>Complete entity metadata.</returns>
    public static EntityMetadata GetMetadata(Type entityType)
    {
        return MetadataCache.Get(entityType);
    }
}
