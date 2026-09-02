using System.Linq.Expressions;

namespace MiniORM.Configuration;

/// <summary>
/// Provides fluent configuration for an entity type.
/// </summary>
/// <typeparam name="T">The entity type to configure.</typeparam>
public class EntityConfiguration<T> where T : class
{
    private string? _tableName;
    private string? _schema;
    private string? _keyProperty;
    private readonly Dictionary<string, string> _columnMappings = new();

    /// <summary>
    /// Specifies the table name for this entity.
    /// </summary>
    /// <param name="name">Table name.</param>
    /// <returns>This configuration instance for chaining.</returns>
    public EntityConfiguration<T> Table(string name)
    {
        _tableName = name ?? throw new ArgumentNullException(nameof(name));
        return this;
    }

    /// <summary>
    /// Specifies the schema for this entity's table.
    /// </summary>
    /// <param name="schema">Schema name.</param>
    /// <returns>This configuration instance for chaining.</returns>
    public EntityConfiguration<T> Schema(string schema)
    {
        _schema = schema ?? throw new ArgumentNullException(nameof(schema));
        return this;
    }

    /// <summary>
    /// Specifies the property that is the primary key.
    /// </summary>
    /// <param name="propertyName">Name of the key property.</param>
    /// <returns>This configuration instance for chaining.</returns>
    public EntityConfiguration<T> Key(string propertyName)
    {
        _keyProperty = propertyName ?? throw new ArgumentNullException(nameof(propertyName));
        return this;
    }

    /// <summary>
    /// Specifies the property that is the primary key using an expression.
    /// </summary>
    /// <param name="propertyExpression">Expression selecting the key property.</param>
    /// <returns>This configuration instance for chaining.</returns>
    public EntityConfiguration<T> Key<TProperty>(Expression<Func<T, TProperty>> propertyExpression)
    {
        if (propertyExpression.Body is MemberExpression memberExpr)
        {
            _keyProperty = memberExpr.Member.Name;
            return this;
        }

        throw new ArgumentException("Expression must be a simple property access.", nameof(propertyExpression));
    }

    /// <summary>
    /// Maps a property to a specific column name.
    /// </summary>
    /// <param name="propertyName">Name of the property.</param>
    /// <param name="columnName">Name of the database column.</param>
    /// <returns>This configuration instance for chaining.</returns>
    public EntityConfiguration<T> Column(string propertyName, string columnName)
    {
        if (string.IsNullOrWhiteSpace(propertyName))
            throw new ArgumentNullException(nameof(propertyName));
        if (string.IsNullOrWhiteSpace(columnName))
            throw new ArgumentNullException(nameof(columnName));

        _columnMappings[propertyName] = columnName;
        return this;
    }

    /// <summary>
    /// Maps a property to a specific column name using an expression.
    /// </summary>
    /// <param name="propertyExpression">Expression selecting the property.</param>
    /// <param name="columnName">Name of the database column.</param>
    /// <returns>This configuration instance for chaining.</returns>
    public EntityConfiguration<T> Column<TProperty>(Expression<Func<T, TProperty>> propertyExpression, string columnName)
    {
        if (propertyExpression.Body is MemberExpression memberExpr)
        {
            _columnMappings[memberExpr.Member.Name] = columnName ?? throw new ArgumentNullException(nameof(columnName));
            return this;
        }

        throw new ArgumentException("Expression must be a simple property access.", nameof(propertyExpression));
    }

    // Internal properties for the configuration system to read
    internal string? TableName => _tableName;
    internal string? SchemaName => _schema;
    internal string? KeyPropertyName => _keyProperty;
    internal IReadOnlyDictionary<string, string> ColumnMappings => _columnMappings;
}
