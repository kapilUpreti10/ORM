using System.Reflection;
using MiniORM.Attributes;
using MiniORM.Configuration;

namespace MiniORM.Mapping;

/// <summary>
/// Resolves column names for entity properties using attributes, configuration, or conventions.
/// </summary>
internal static class ColumnResolver
{
    /// <summary>
    /// Resolves the column name for a property.
    /// Priority: [Column] attribute > fluent configuration > convention (property name as-is).
    /// </summary>
    /// <param name="property">The property info.</param>
    /// <param name="columnMappings">Optional column mappings from fluent configuration.</param>
    /// <returns>The resolved column name.</returns>
    public static string ResolveColumnName(PropertyInfo property, IReadOnlyDictionary<string, string>? columnMappings = null)
    {
        // 1. Check [Column] attribute
        var columnAttribute = property.GetCustomAttribute<ColumnAttribute>();
        if (columnAttribute is not null)
        {
            return columnAttribute.Name;
        }

        // 2. Check fluent configuration column mappings
        if (columnMappings is not null && columnMappings.TryGetValue(property.Name, out var columnName))
        {
            return columnName;
        }

        // 3. Fall back to convention: property name as-is
        return property.Name;
    }

    /// <summary>
    /// Determines whether a property should be mapped to a database column.
    /// Properties with [NotMapped] attribute are excluded.
    /// </summary>
    /// <param name="property">The property to check.</param>
    /// <returns>True if the property should be mapped, false otherwise.</returns>
    public static bool ShouldMap(PropertyInfo property)
    {
        // Exclude properties with [NotMapped] attribute
        if (property.GetCustomAttribute<NotMappedAttribute>() is not null)
        {
            return false;
        }

        // Exclude properties that cannot be read or written
        if (!property.CanRead || !property.CanWrite)
        {
            return false;
        }

        // Exclude static properties
        if (property.GetMethod?.IsStatic == true)
        {
            return false;
        }

        // Exclude indexers
        if (property.GetIndexParameters().Length > 0)
        {
            return false;
        }

        return true;
    }
}
