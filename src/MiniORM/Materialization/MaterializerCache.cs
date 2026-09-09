using System.Collections.Concurrent;

namespace MiniORM.Materialization;

/// <summary>
/// Thread-safe cache storing IMaterializer instances by entity type.
/// </summary>
internal static class MaterializerCache
{
    private static readonly ConcurrentDictionary<Type, object> Cache = new();

    /// <summary>
    /// Gets or creates a materializer instance for type <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <returns>An <see cref="IMaterializer{T}"/> instance.</returns>
    public static IMaterializer<T> Get<T>() where T : class
    {
        return (IMaterializer<T>)Cache.GetOrAdd(typeof(T), _ => new Materializer<T>());
    }

    /// <summary>
    /// Clears the cached materializer instances.
    /// </summary>
    public static void Clear()
    {
        Cache.Clear();
    }
}
