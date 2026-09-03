namespace MiniORM.Attributes;

/// <summary>
/// Specifies the database column name for a property.
/// </summary>
/// <example>
/// [Column("user_name")]
/// public string Name { get; set; }
/// </example>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public class ColumnAttribute : Attribute
{
    /// <summary>
    /// Gets the database column name.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Creates a new ColumnAttribute with the specified column name.
    /// </summary>
    /// <param name="name">The database column name.</param>
    public ColumnAttribute(string name)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
    }
}
