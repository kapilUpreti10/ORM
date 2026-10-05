using MiniORM.Configuration;

namespace MiniORM;

/// <summary>
/// Provides static configuration methods for entity mappings.
/// </summary>
public static class DatabaseConfiguration
{
    /// <summary>
    /// Configures mapping for an entity type using fluent API.
    /// </summary>
    /// <typeparam name="T">The entity type to configure.</typeparam>
    /// <param name="configure">Action to configure the entity.</param>
    /// <example>
    /// Database.Configure&lt;User&gt;(x =>
    /// {
    ///     x.Table("users");
    ///     x.Key(u => u.Id);
    ///     x.Column(u => u.Name, "user_name");
    /// });
    /// </example>
    public static void Configure<T>(Action<EntityConfiguration<T>> configure) where T : class
    {
        var configuration = new EntityConfiguration<T>();
        configure(configuration);
        configuration.Validate();
        ConfigurationCache.Set(configuration);

        // Metadata may already be cached from a previous operation using convention
        // mapping. Invalidate it so the new configuration takes effect immediately.
        Metadata.MetadataCache.Remove(typeof(T));
    }

    /// <summary>
    /// Clears all stored configurations and any metadata built from them.
    /// Mainly useful for tests.
    /// </summary>
    public static void ClearConfigurations()
    {
        ConfigurationCache.Clear();
        Metadata.MetadataCache.Clear();
    }
}
