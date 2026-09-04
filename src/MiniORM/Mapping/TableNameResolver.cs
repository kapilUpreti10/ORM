using System.Reflection;
using MiniORM.Attributes;

namespace MiniORM.Mapping;

/// <summary>
/// Resolves table names for entity types using attributes, configuration, or conventions.
/// </summary>
internal static class TableNameResolver
{
    private const BindingFlags ConfigurationBindingFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    /// <summary>
    /// Resolves the table name for an entity type.
    /// Priority: [Table] attribute > fluent configuration > convention (pluralized class name).
    /// </summary>
    /// <param name="entityType">The entity type.</param>
    /// <param name="configuration">Optional fluent configuration.</param>
    /// <returns>The resolved table name.</returns>
    public static string ResolveTableName(Type entityType, object? configuration = null)
    {
        ArgumentNullException.ThrowIfNull(entityType);

        // 1. Check [Table] attribute
        var tableAttribute = entityType.GetCustomAttribute<TableAttribute>();
        if (tableAttribute is not null)
        {
            return tableAttribute.Name;
        }

        // 2. Check fluent configuration
        if (configuration is not null)
        {
            var tableName = GetTableNameFromConfiguration(configuration);
            if (!string.IsNullOrWhiteSpace(tableName))
            {
                return tableName;
            }
        }

        // 3. Fall back to convention: pluralized class name
        return Pluralize(entityType.Name);
    }

    /// <summary>
    /// Resolves the schema name for an entity type.
    /// Priority: [Table] attribute > fluent configuration > null (default schema).
    /// </summary>
    /// <param name="entityType">The entity type.</param>
    /// <param name="configuration">Optional fluent configuration.</param>
    /// <returns>The resolved schema name, or null for default schema.</returns>
    public static string? ResolveSchema(Type entityType, object? configuration = null)
    {
        ArgumentNullException.ThrowIfNull(entityType);

        // 1. Check [Table] attribute
        var tableAttribute = entityType.GetCustomAttribute<TableAttribute>();
        if (tableAttribute is not null && !string.IsNullOrWhiteSpace(tableAttribute.Schema))
        {
            return tableAttribute.Schema;
        }

        // 2. Check fluent configuration
        if (configuration is not null)
        {
            return GetSchemaFromConfiguration(configuration);
        }

        // 3. Default: no schema
        return null;
    }

    /// <summary>
    /// Simple pluralization for common English nouns.
    /// This is intentionally simple - not a full pluralization engine.
    /// </summary>
    private static string Pluralize(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return name;
        }

        // Common irregular plurals
        if (string.Equals(name, "Person", StringComparison.OrdinalIgnoreCase))
        {
            return "People";
        }

        if (string.Equals(name, "Child", StringComparison.OrdinalIgnoreCase))
        {
            return "Children";
        }

        if (string.Equals(name, "Man", StringComparison.OrdinalIgnoreCase))
        {
            return "Men";
        }

        if (string.Equals(name, "Woman", StringComparison.OrdinalIgnoreCase))
        {
            return "Women";
        }

        if (string.Equals(name, "Tooth", StringComparison.OrdinalIgnoreCase))
        {
            return "Teeth";
        }

        if (string.Equals(name, "Foot", StringComparison.OrdinalIgnoreCase))
        {
            return "Feet";
        }

        if (string.Equals(name, "Mouse", StringComparison.OrdinalIgnoreCase))
        {
            return "Mice";
        }

        if (string.Equals(name, "Goose", StringComparison.OrdinalIgnoreCase))
        {
            return "Geese";
        }

        // Words ending in 's', 'x', 'z', 'ch', 'sh' -> add 'es'
        if (name.EndsWith("s", StringComparison.OrdinalIgnoreCase) ||
            name.EndsWith("x", StringComparison.OrdinalIgnoreCase) ||
            name.EndsWith("z", StringComparison.OrdinalIgnoreCase) ||
            name.EndsWith("ch", StringComparison.OrdinalIgnoreCase) ||
            name.EndsWith("sh", StringComparison.OrdinalIgnoreCase))
        {
            return name + "es";
        }

        // Words ending in 'y' preceded by consonant -> 'ies'
        if (name.Length > 1 && name.EndsWith("y", StringComparison.OrdinalIgnoreCase))
        {
            var precedingChar = name[^2];
            if (!IsVowel(precedingChar))
            {
                return name[..^1] + "ies";
            }
        }

        // Words ending in 'f' or 'fe' -> 'ves' (simplified)
        if (name.EndsWith("f", StringComparison.OrdinalIgnoreCase))
        {
            return name[..^1] + "ves";
        }

        if (name.EndsWith("fe", StringComparison.OrdinalIgnoreCase))
        {
            return name[..^2] + "ves";
        }

        // Default: add 's'
        return name + "s";
    }

    private static bool IsVowel(char c)
    {
        return char.ToLowerInvariant(c) is 'a' or 'e' or 'i' or 'o' or 'u';
    }

    private static string? GetTableNameFromConfiguration(object configuration)
    {
        var type = configuration.GetType();
        var tableNameProperty = type.GetProperty("TableName", ConfigurationBindingFlags);
        return tableNameProperty?.GetValue(configuration) as string;
    }

    private static string? GetSchemaFromConfiguration(object configuration)
    {
        var type = configuration.GetType();
        var schemaProperty = type.GetProperty("SchemaName", ConfigurationBindingFlags);
        return schemaProperty?.GetValue(configuration) as string;
    }
}
