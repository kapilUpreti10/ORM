using System.Collections.Concurrent;

namespace MiniORM.Configuration;

/// <summary>
/// Stores user-provided fluent configurations for entity types.
/// </summary>
internal static class ConfigurationCache
{
    private static readonly ConcurrentDictionary<Type, object> Configurations = new();

    /// <summary>
    /// Stores a configuration for an entity type.
    /// </summary>
    public static void Set<T>(EntityConfiguration<T> configuration) where T : class
    {
        Configurations[typeof(T)] = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    /// <summary>
    /// Gets a configuration for an entity type if one exists.
    /// </summary>
    public static EntityConfiguration<T>? Get<T>() where T : class
    {
        return Configurations.TryGetValue(typeof(T), out var configuration)
            ? (EntityConfiguration<T>)configuration
            : null;
    }

    /// <summary>
    /// Gets a configuration by entity type if one exists.
    /// </summary>
    public static object? Get(Type entityType)
    {
        return Configurations.TryGetValue(entityType, out var configuration)
            ? configuration
            : null;
    }

    /// <summary>
    /// Clears all stored configurations.
    /// Mainly useful for tests.
    /// </summary>
    public static void Clear()
    {
        Configurations.Clear();
    }
}
