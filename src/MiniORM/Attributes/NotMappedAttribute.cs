namespace MiniORM.Attributes;

/// <summary>
/// Indicates that a property should not be mapped to a database column.
/// </summary>
/// <example>
/// public class User
/// {
///     public int Id { get; set; }
///
///     [NotMapped]
///     public string FullName { get; set; } // Computed property, not in database
/// }
/// </example>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public class NotMappedAttribute : Attribute
{
}
