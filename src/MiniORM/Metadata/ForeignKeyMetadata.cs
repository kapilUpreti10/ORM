using System.Reflection;

namespace MiniORM.Metadata;

/// <summary>
/// Describes a resolved foreign key relationship between an entity and the entity it references.
/// MiniORM never creates navigation properties; this metadata exists so that explicit
/// relationship queries can be built without hand-written WHERE clauses.
/// </summary>
internal sealed class ForeignKeyMetadata
{
    /// <summary>
    /// Gets the entity that declares the foreign key property (the dependent side).
    /// </summary>
    public Type PrincipalType { get; }

    /// <summary>
    /// Gets the property on <see cref="PrincipalType"/> that holds the foreign key value.
    /// </summary>
    public PropertyMetadata ForeignKeyProperty { get; }

    /// <summary>
    /// Gets the entity type this foreign key points to (the principal side).
    /// </summary>
    public Type? ReferencedEntityType { get; }

    /// <summary>
    /// Gets the property name on the referenced entity that the foreign key points to.
    /// Null when the referenced entity type could not be resolved.
    /// </summary>
    public string? ReferencedPropertyName { get; }

    /// <summary>
    /// Gets the column name on the referenced entity that the foreign key points to.
    /// Null when the referenced entity type could not be resolved.
    /// </summary>
    public string? ReferencedColumnName { get; }

    /// <summary>
    /// Gets a value indicating whether the referenced entity type was successfully resolved.
    /// </summary>
    public bool HasResolvedReference => ReferencedEntityType is not null;

    /// <summary>
    /// Gets a value indicating whether this foreign key was declared explicitly
    /// via the <see cref="Attributes.ForeignKeyAttribute"/> rather than inferred by convention.
    /// </summary>
    public bool IsExplicit { get; }

    /// <summary>
    /// Gets the conventional name of the entity this foreign key points to
    /// (for example, <c>UserId</c> implies <c>User</c>), regardless of resolution.
    /// </summary>
    public string ReferencedEntityName { get; }

    /// <summary>
    /// Creates a new ForeignKeyMetadata instance.
    /// </summary>
    /// <param name="principalType">The entity declaring the foreign key property.</param>
    /// <param name="foreignKeyProperty">The property holding the foreign key value.</param>
    /// <param name="referencedEntityName">The conventional name of the referenced entity.</param>
    /// <param name="referencedEntityType">The resolved referenced entity type, if known.</param>
    /// <param name="referencedPropertyName">The referenced property name, if known.</param>
    /// <param name="referencedColumnName">The referenced column name, if known.</param>
    /// <param name="isExplicit">True when declared via ForeignKeyAttribute.</param>
    public ForeignKeyMetadata(
        Type principalType,
        PropertyMetadata foreignKeyProperty,
        string referencedEntityName,
        Type? referencedEntityType = null,
        string? referencedPropertyName = null,
        string? referencedColumnName = null,
        bool isExplicit = false)
    {
        PrincipalType = principalType ?? throw new ArgumentNullException(nameof(principalType));
        ForeignKeyProperty = foreignKeyProperty ?? throw new ArgumentNullException(nameof(foreignKeyProperty));
        ReferencedEntityName = referencedEntityName ?? throw new ArgumentNullException(nameof(referencedEntityName));
        ReferencedEntityType = referencedEntityType;
        ReferencedPropertyName = referencedPropertyName;
        ReferencedColumnName = referencedColumnName;
        IsExplicit = isExplicit;
    }

    /// <summary>
    /// Gets the CLR type of the foreign key value.
    /// </summary>
    public Type ForeignKeyType => ForeignKeyProperty.PropertyType;

    /// <summary>
    /// Gets the <see cref="PropertyInfo"/> of the foreign key property.
    /// </summary>
    public PropertyInfo ForeignKeyPropertyInfo => ForeignKeyProperty.Property;

    /// <summary>
    /// Reads the foreign key value from the given entity instance.
    /// </summary>
    /// <param name="entity">The entity to read from.</param>
    /// <returns>The foreign key value.</returns>
    public object? GetValue(object entity)
    {
        return ForeignKeyProperty.GetValue(entity);
    }
}
