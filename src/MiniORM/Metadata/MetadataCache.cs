using System.Collections.Concurrent;
using MiniORM.Exceptions;

namespace MiniORM.Metadata;

/// <summary>
/// Thread-safe cache for entity metadata.
/// Metadata is built once per entity type and cached for the lifetime of the application.
/// </summary>
internal static class MetadataCache
{
    private static readonly ConcurrentDictionary<Type, EntityMetadata> Cache = new();

    /// <summary>
    /// Gets entity metadata for the specified type.
    /// If not already cached, builds and caches the metadata.
    /// </summary>
    /// <param name="entityType">The entity type.</param>
    /// <returns>The entity metadata.</returns>
    public static EntityMetadata Get(Type entityType)
    {
        return Cache.GetOrAdd(entityType, type =>
        {
            try
            {
                return MetadataBuilder.Build(type);
            }
            catch (MappingException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new MappingException(
                    $"Failed to build metadata for entity '{entityType.Name}'.",
                    entityType,
                    ex);
            }
        });
    }

    /// <summary>
    /// Gets entity metadata for the specified type.
    /// Generic convenience method.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <returns>The entity metadata.</returns>
    public static EntityMetadata Get<T>() where T : class
    {
        return Get(typeof(T));
    }

    /// <summary>
    /// Checks if metadata is cached for the specified type.
    /// </summary>
    /// <param name="entityType">The entity type.</param>
    /// <returns>True if cached, false otherwise.</returns>
    public static bool IsCached(Type entityType)
    {
        return Cache.ContainsKey(entityType);
    }

    /// <summary>
    /// Clears all cached metadata.
    /// Useful for testing or when entity definitions change at runtime.
    /// </summary>
    public static void Clear()
    {
        Cache.Clear();
    }

    /// <summary>
    /// Removes cached metadata for a specific entity type.
    /// </summary>
    /// <param name="entityType">The entity type to remove.</param>
    /// <returns>True if the metadata was removed, false if it wasn't cached.</returns>
    public static bool Remove(Type entityType)
    {
        return Cache.TryRemove(entityType, out _);
    }
}
