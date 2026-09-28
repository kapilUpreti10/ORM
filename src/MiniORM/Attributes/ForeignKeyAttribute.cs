namespace MiniORM.Attributes;

/// <summary>
/// Marks a property as a foreign key referencing another entity.
/// MiniORM does not create navigation properties or lazy-loading proxies, so this
/// attribute only carries metadata used to build explicit relationship queries
/// (see <c>IDatabase.Related&lt;T&gt;()</c>).
/// </summary>
/// <example>
/// public class Order
/// {
///     public int Id { get; set; }
///
///     [ForeignKey(typeof(User), nameof(User.Id))]
///     public int UserId { get; set; }
/// }
/// </example>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public class ForeignKeyAttribute : Attribute
{
    /// <summary>
    /// Gets the entity type this foreign key points to.
    /// When null, the related entity type is inferred by convention
    /// (for example, a property named <c>UserId</c> implies <c>User</c>).
    /// </summary>
    public Type? ReferencedEntityType { get; }

    /// <summary>
    /// Gets the name of the property on the referenced entity that this key points to.
    /// When null, the primary key of the referenced entity is used.
    /// </summary>
    public string? ReferencedPropertyName { get; }

    /// <summary>
    /// Gets the column name on the referenced entity that this key points to.
    /// When null, the resolved referenced property's column name is used.
    /// </summary>
    public string? ReferencedColumnName { get; }

    /// <summary>
    /// Creates a new ForeignKeyAttribute pointing at the referenced entity's primary key.
    /// </summary>
    /// <param name="referencedEntityType">The entity type this foreign key points to.</param>
    public ForeignKeyAttribute(Type referencedEntityType)
    {
        ReferencedEntityType = referencedEntityType ?? throw new ArgumentNullException(nameof(referencedEntityType));
    }

    /// <summary>
    /// Creates a new ForeignKeyAttribute pointing at a specific property of the referenced entity.
    /// </summary>
    /// <param name="referencedEntityType">The entity type this foreign key points to.</param>
    /// <param name="referencedPropertyName">The property name on the referenced entity.</param>
    public ForeignKeyAttribute(Type referencedEntityType, string referencedPropertyName)
        : this(referencedEntityType)
    {
        ReferencedPropertyName = referencedPropertyName ?? throw new ArgumentNullException(nameof(referencedPropertyName));
    }

    /// <summary>
    /// Creates a new ForeignKeyAttribute pointing at a specific column of the referenced entity.
    /// </summary>
    /// <param name="referencedEntityType">The entity type this foreign key points to.</param>
    /// <param name="referencedPropertyName">The property name on the referenced entity.</param>
    /// <param name="referencedColumnName">The column name on the referenced entity.</param>
    public ForeignKeyAttribute(Type referencedEntityType, string referencedPropertyName, string referencedColumnName)
        : this(referencedEntityType, referencedPropertyName)
    {
        ReferencedColumnName = referencedColumnName ?? throw new ArgumentNullException(nameof(referencedColumnName));
    }
}
