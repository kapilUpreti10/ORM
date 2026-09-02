namespace MiniORM.Attributes;

/// <summary>
/// Specifies the table name for an entity class.
/// </summary>
/// <example>
/// [Table("users")]
/// public class User { ... }
/// </example>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
public class TableAttribute : Attribute
{
    /// <summary>
    /// Gets the name of the table in the database.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets or sets the schema name (optional).
    /// </summary>
    public string? Schema { get; set; }

    /// <summary>
    /// Creates a new TableAttribute with the specified table name.
    /// </summary>
    /// <param name="name">The name of the table in the database.</param>
    public TableAttribute(string name)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
    }
}
