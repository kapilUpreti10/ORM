namespace MiniORM.Metadata;

/// <summary>
/// Describes how an entity class maps to a database table.
/// Contains all property mappings and primary key information.
/// </summary>
internal sealed class EntityMetadata
{
    public Type EntityType { get; }
    public string TableName { get; }
    public string? Schema { get; }
    public IReadOnlyList<PropertyMetadata> Properties { get; }
    public PropertyMetadata? KeyProperty { get; }
    public IReadOnlyList<PropertyMetadata> NonKeyProperties { get; }

    /// <summary>
    /// Gets the foreign keys declared by this entity.
    /// Empty when the entity has no foreign key properties.
    /// </summary>
    public IReadOnlyList<ForeignKeyMetadata> ForeignKeys { get; }

    public EntityMetadata(
        Type entityType,
        string tableName,
        IReadOnlyList<PropertyMetadata> properties,
        string? schema = null,
        IReadOnlyList<ForeignKeyMetadata>? foreignKeys = null)
    {
        EntityType = entityType ?? throw new ArgumentNullException(nameof(entityType));
        TableName = tableName ?? throw new ArgumentNullException(nameof(tableName));
        Properties = properties ?? throw new ArgumentNullException(nameof(properties));
        Schema = schema;
        ForeignKeys = foreignKeys ?? Array.Empty<ForeignKeyMetadata>();

        KeyProperty = properties.FirstOrDefault(p => p.IsKey);
        NonKeyProperties = properties.Where(p => !p.IsKey).ToList();

        if (KeyProperty is null && properties.Any())
        {
            // Try to find by convention: property named "Id" or "{EntityName}Id"
            KeyProperty = properties.FirstOrDefault(p =>
                p.PropertyName.Equals("Id", StringComparison.OrdinalIgnoreCase) ||
                p.PropertyName.Equals($"{entityType.Name}Id", StringComparison.OrdinalIgnoreCase));

            if (KeyProperty is not null)
            {
                NonKeyProperties = properties.Where(p => p != KeyProperty).ToList();
            }
        }
    }

    /// <summary>
    /// Gets the column names for all mapped properties.
    /// </summary>
    public IEnumerable<string> GetColumnNames() => Properties.Select(p => p.ColumnName);

    /// <summary>
    /// Gets the column names for non-key properties (for INSERT).
    /// </summary>
    public IEnumerable<string> GetNonKeyColumnNames() => NonKeyProperties.Select(p => p.ColumnName);

    /// <summary>
    /// Gets a property by its column name.
    /// </summary>
    public PropertyMetadata? GetPropertyByColumnName(string columnName)
    {
        return Properties.FirstOrDefault(p =>
            p.ColumnName.Equals(columnName, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Gets a property by its property name.
    /// </summary>
    public PropertyMetadata? GetPropertyByPropertyName(string propertyName)
    {
        return Properties.FirstOrDefault(p =>
            p.PropertyName.Equals(propertyName, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Checks whether this entity declares at least one foreign key.
    /// </summary>
    public bool HasForeignKeys => ForeignKeys.Count > 0;

    /// <summary>
    /// Gets the foreign key declared on the given property.
    /// </summary>
    /// <param name="propertyName">The foreign key property name.</param>
    /// <returns>The foreign key metadata, or null if the property is not a foreign key.</returns>
    public ForeignKeyMetadata? GetForeignKey(string propertyName)
    {
        return ForeignKeys.FirstOrDefault(fk =>
            fk.ForeignKeyProperty.PropertyName.Equals(propertyName, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Gets the foreign key that points to the given entity type.
    /// </summary>
    /// <param name="referencedEntityType">The referenced (principal) entity type.</param>
    /// <returns>The foreign key metadata, or null if no foreign key points to that type.</returns>
    public ForeignKeyMetadata? GetForeignKeyTo(Type referencedEntityType)
    {
        return ForeignKeys.FirstOrDefault(fk => fk.ReferencedEntityType == referencedEntityType);
    }

    /// <summary>
    /// Gets the first foreign key whose referenced entity name matches the given name,
    /// ignoring case. Useful when the referenced type is not resolvable at runtime.
    /// </summary>
    /// <param name="referencedEntityName">The referenced entity name (for example, "User").</param>
    /// <returns>The foreign key metadata, or null if none matches.</returns>
    public ForeignKeyMetadata? GetForeignKeyByReferencedName(string referencedEntityName)
    {
        if (string.IsNullOrWhiteSpace(referencedEntityName))
        {
            return null;
        }

        return ForeignKeys.FirstOrDefault(fk =>
            fk.ReferencedEntityName.Equals(referencedEntityName, StringComparison.OrdinalIgnoreCase));
    }
}
