using System.Linq.Expressions;
using MiniORM.Exceptions;
using MiniORM.Sql;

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
    /// <exception cref="ConfigurationException">Thrown when the table name is empty or unsafe.</exception>
    public EntityConfiguration<T> Table(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ConfigurationException($"Table name for entity '{typeof(T).Name}' cannot be empty.", typeof(T));
        }

        ValidateIdentifier(name, "table name");
        _tableName = name;
        return this;
    }

    /// <summary>
    /// Specifies the schema for this entity's table.
    /// </summary>
    /// <param name="schema">Schema name.</param>
    /// <returns>This configuration instance for chaining.</returns>
    /// <exception cref="ConfigurationException">Thrown when the schema name is empty or unsafe.</exception>
    public EntityConfiguration<T> Schema(string schema)
    {
        if (string.IsNullOrWhiteSpace(schema))
        {
            throw new ConfigurationException($"Schema name for entity '{typeof(T).Name}' cannot be empty.", typeof(T));
        }

        ValidateIdentifier(schema, "schema name");
        _schema = schema;
        return this;
    }

    /// <summary>
    /// Specifies the property that is the primary key.
    /// </summary>
    /// <param name="propertyName">Name of the key property.</param>
    /// <returns>This configuration instance for chaining.</returns>
    /// <exception cref="ConfigurationException">Thrown when the property does not exist on the entity.</exception>
    public EntityConfiguration<T> Key(string propertyName)
    {
        if (string.IsNullOrWhiteSpace(propertyName))
        {
            throw new ConfigurationException($"Key property for entity '{typeof(T).Name}' cannot be empty.", typeof(T));
        }

        EnsurePropertyExists(propertyName, "key");
        _keyProperty = propertyName;
        return this;
    }

    /// <summary>
    /// Specifies the property that is the primary key using an expression.
    /// </summary>
    /// <param name="propertyExpression">Expression selecting the key property.</param>
    /// <returns>This configuration instance for chaining.</returns>
    /// <exception cref="ArgumentException">Thrown when the expression is not a simple property access.</exception>
    public EntityConfiguration<T> Key<TProperty>(Expression<Func<T, TProperty>> propertyExpression)
    {
        return Key(GetMemberName(propertyExpression));
    }

    /// <summary>
    /// Maps a property to a specific column name.
    /// </summary>
    /// <param name="propertyName">Name of the property.</param>
    /// <param name="columnName">Name of the database column.</param>
    /// <returns>This configuration instance for chaining.</returns>
    /// <exception cref="ConfigurationException">Thrown when the property or column name is invalid.</exception>
    public EntityConfiguration<T> Column(string propertyName, string columnName)
    {
        if (string.IsNullOrWhiteSpace(propertyName))
        {
            throw new ConfigurationException($"Property name for column mapping on entity '{typeof(T).Name}' cannot be empty.", typeof(T));
        }

        if (string.IsNullOrWhiteSpace(columnName))
        {
            throw new ConfigurationException($"Column name for property '{propertyName}' on entity '{typeof(T).Name}' cannot be empty.", typeof(T));
        }

        ValidateIdentifier(columnName, "column name");
        EnsurePropertyExists(propertyName, "column mapping");
        _columnMappings[propertyName] = columnName;
        return this;
    }

    /// <summary>
    /// Maps a property to a specific column name using an expression.
    /// </summary>
    /// <param name="propertyExpression">Expression selecting the property.</param>
    /// <param name="columnName">Name of the database column.</param>
    /// <returns>This configuration instance for chaining.</returns>
    /// <exception cref="ArgumentException">Thrown when the expression is not a simple property access.</exception>
    public EntityConfiguration<T> Column<TProperty>(Expression<Func<T, TProperty>> propertyExpression, string columnName)
    {
        return Column(GetMemberName(propertyExpression), columnName);
    }

    /// <summary>
    /// Validates the current configuration state, throwing on any unsafe or invalid value.
    /// Called by <see cref="DatabaseConfiguration.Configure{T}"/> before caching.
    /// </summary>
    /// <exception cref="ConfigurationException">Thrown when the configuration is invalid.</exception>
    public void Validate()
    {
        if (_tableName is not null)
        {
            ValidateIdentifier(_tableName, "table name");
        }

        if (_schema is not null)
        {
            ValidateIdentifier(_schema, "schema name");
        }

        if (_keyProperty is not null)
        {
            EnsurePropertyExists(_keyProperty, "key");
        }

        foreach (var (propertyName, columnName) in _columnMappings)
        {
            ValidateIdentifier(columnName, "column name");
            EnsurePropertyExists(propertyName, "column mapping");
        }
    }

    // Internal properties for the configuration system to read
    internal string? TableName => _tableName;
    internal string? SchemaName => _schema;
    internal string? KeyPropertyName => _keyProperty;
    internal IReadOnlyDictionary<string, string> ColumnMappings => _columnMappings;

    private static string GetMemberName<TProperty>(Expression<Func<T, TProperty>> propertyExpression)
    {
        if (propertyExpression.Body is MemberExpression memberExpr)
        {
            return memberExpr.Member.Name;
        }

        // Handle nullable value types and conversions (e.g. u => u.Id boxed to object)
        if (propertyExpression.Body is UnaryExpression unaryExpr &&
            unaryExpr.Operand is MemberExpression innerMember)
        {
            return innerMember.Member.Name;
        }

        throw new ArgumentException("Expression must be a simple property access.", nameof(propertyExpression));
    }

    private void EnsurePropertyExists(string propertyName, string context)
    {
        var property = typeof(T).GetProperty(propertyName);
        if (property is null)
        {
            throw new ConfigurationException(
                $"Entity '{typeof(T).Name}' has no property '{propertyName}' referenced by {context} configuration.",
                typeof(T));
        }
    }

    private void ValidateIdentifier(string identifier, string label)
    {
        try
        {
            IdentifierValidator.ValidateSimpleIdentifier(identifier);
        }
        catch (QueryException ex)
        {
            throw new ConfigurationException(
                $"Invalid {label} '{identifier}' for entity '{typeof(T).Name}': {ex.Message}",
                typeof(T));
        }
    }
}
