using System.Reflection;
using MiniORM.Attributes;
using MiniORM.Metadata;

namespace MiniORM.Mapping;

/// <summary>
/// Resolves foreign key relationships for an entity.
/// Resolution order: explicit <see cref="ForeignKeyAttribute"/> first, then naming convention.
/// </summary>
internal static class ForeignKeyResolver
{
    private const string IdSuffix = "Id";

    /// <summary>
    /// Builds foreign key metadata for all foreign key candidates on the given entity.
    /// </summary>
    /// <param name="entityType">The entity type declaring the foreign keys.</param>
    /// <param name="properties">The already-resolved property metadata for the entity.</param>
    /// <returns>The resolved foreign keys, empty when the entity has none.</returns>
    public static IReadOnlyList<ForeignKeyMetadata> Resolve(
        Type entityType,
        IReadOnlyList<PropertyMetadata> properties)
    {
        if (properties.Count == 0)
        {
            return Array.Empty<ForeignKeyMetadata>();
        }

        var foreignKeys = new List<ForeignKeyMetadata>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var property in properties)
        {
            if (!ShouldConsider(property))
            {
                continue;
            }

            var attribute = property.Property.GetCustomAttribute<ForeignKeyAttribute>(inherit: true);
            if (attribute is not null)
            {
                if (seen.Add(property.PropertyName))
                {
                    foreignKeys.Add(BuildExplicitForeignKey(entityType, property, attribute));
                }

                continue;
            }

            var conventionName = TryGetConventionReferencedName(property.PropertyName);
            if (conventionName is null)
            {
                continue;
            }

            if (seen.Add(property.PropertyName))
            {
                foreignKeys.Add(BuildConventionForeignKey(entityType, property, conventionName));
            }
        }

        return foreignKeys;
    }

    /// <summary>
    /// Gets the entity name a foreign key property points to by naming convention.
    /// A property named <c>UserId</c> implies <c>User</c>; <c>Id</c> alone implies nothing.
    /// </summary>
    /// <param name="propertyName">The property name to inspect.</param>
    /// <returns>The referenced entity name, or null if the name does not follow the convention.</returns>
    public static string? TryGetConventionReferencedName(string propertyName)
    {
        if (string.IsNullOrWhiteSpace(propertyName) || !propertyName.EndsWith(IdSuffix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var entityName = propertyName[..^IdSuffix.Length];
        return entityName.Length == 0 ? null : entityName;
    }

    /// <summary>
    /// Determines whether a property is a foreign key candidate, either because it is
    /// annotated with <see cref="ForeignKeyAttribute"/> or because its name follows the
    /// <c>{Entity}Id</c> convention.
    /// </summary>
    /// <param name="property">The property to inspect.</param>
    /// <returns>True if the property can act as a foreign key.</returns>
    public static bool IsForeignKeyCandidate(PropertyInfo property)
    {
        return IsScalarKeyType(property.PropertyType) &&
               (property.GetCustomAttribute<ForeignKeyAttribute>(inherit: true) is not null ||
                TryGetConventionReferencedName(property.Name) is not null);
    }

    private static bool IsScalarKeyType(Type propertyType)
    {
        var type = Nullable.GetUnderlyingType(propertyType) ?? propertyType;

        if (type.IsPrimitive || type.IsEnum)
        {
            return true;
        }

        if (type == typeof(string) || type == typeof(Guid) || type == typeof(DateTime) ||
            type == typeof(decimal) || type == typeof(DateTimeOffset) || type == typeof(TimeSpan) ||
            type == typeof(byte[]))
        {
            return true;
        }

        // Reference types other than the known scalars are navigation properties, not foreign keys.
        return type.IsValueType;
    }

    private static bool ShouldConsider(PropertyMetadata property)
    {
        if (property.IsKey)
        {
            return false;
        }

        return IsScalarKeyType(property.PropertyType);
    }

    private static ForeignKeyMetadata BuildExplicitForeignKey(
        Type entityType,
        PropertyMetadata property,
        ForeignKeyAttribute attribute)
    {
        var referencedType = attribute.ReferencedEntityType;
        var referencedPropertyName = attribute.ReferencedPropertyName;
        string? referencedColumnName = attribute.ReferencedColumnName;

        if (referencedType is not null && referencedColumnName is null && referencedPropertyName is not null)
        {
            referencedColumnName = TryResolveReferencedColumnName(referencedType, referencedPropertyName);
        }

        if (referencedType is not null && referencedColumnName is null)
        {
            referencedColumnName = TryResolvePrimaryKeyColumnName(referencedType);
        }

        return new ForeignKeyMetadata(
            entityType,
            property,
            referencedType?.Name ?? referencedPropertyName ?? property.PropertyName,
            referencedType,
            referencedPropertyName,
            referencedColumnName,
            isExplicit: true);
    }

    private static ForeignKeyMetadata BuildConventionForeignKey(
        Type entityType,
        PropertyMetadata property,
        string referencedEntityName)
    {
        return new ForeignKeyMetadata(
            entityType,
            property,
            referencedEntityName,
            referencedEntityType: null,
            referencedPropertyName: null,
            referencedColumnName: null,
            isExplicit: false);
    }

    private static string? TryResolveReferencedColumnName(Type referencedType, string propertyName)
    {
        var referencedProperty = referencedType
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .FirstOrDefault(p => p.Name.Equals(propertyName, StringComparison.OrdinalIgnoreCase));

        if (referencedProperty is null)
        {
            return null;
        }

        return referencedProperty.GetCustomAttribute<ColumnAttribute>(inherit: true)?.Name
               ?? ColumnResolver.ResolveColumnName(referencedProperty, null);
    }

    private static string? TryResolvePrimaryKeyColumnName(Type referencedType)
    {
        var keyName = KeyResolver.ResolveKeyProperty(
            referencedType,
            referencedType.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(ColumnResolver.ShouldMap).ToList(),
            configuredKeyPropertyName: null)?.Name;

        return keyName is null ? null : TryResolveReferencedColumnName(referencedType, keyName);
    }
}
