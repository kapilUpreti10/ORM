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

    public EntityMetadata(
        Type entityType,
        string tableName,
        IReadOnlyList<PropertyMetadata> properties,
        string? schema = null)
    {
        EntityType = entityType ?? throw new ArgumentNullException(nameof(entityType));
        TableName = tableName ?? throw new ArgumentNullException(nameof(tableName));
        Properties = properties ?? throw new ArgumentNullException(nameof(properties));
        Schema = schema;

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
}
