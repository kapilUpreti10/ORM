namespace MiniORM.Exceptions;

/// <summary>
/// Exception thrown when there is an error mapping between entity and database.
/// </summary>
public class MappingException : OrmException
{
    /// <summary>
    /// Gets the entity type involved in the mapping error, if applicable.
    /// </summary>
    public Type? EntityType { get; }

    /// <summary>
    /// Gets the property name involved in the mapping error, if applicable.
    /// </summary>
    public string? PropertyName { get; }

    /// <summary>
    /// Creates a new MappingException with the specified message.
    /// </summary>
    /// <param name="message">The error message.</param>
    public MappingException(string message) : base(message)
    {
    }

    /// <summary>
    /// Creates a new MappingException with the specified message and entity type.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="entityType">The entity type involved.</param>
    public MappingException(string message, Type entityType)
        : base(message)
    {
        EntityType = entityType;
    }

    /// <summary>
    /// Creates a new MappingException with the specified message, entity type, and property name.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="entityType">The entity type involved.</param>
    /// <param name="propertyName">The property name involved.</param>
    public MappingException(string message, Type entityType, string propertyName)
        : base(message)
    {
        EntityType = entityType;
        PropertyName = propertyName;
    }

    /// <summary>
    /// Creates a new MappingException with the specified message and inner exception.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The inner exception.</param>
    public MappingException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>
    /// Creates a new MappingException with the specified message, entity type, and inner exception.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="entityType">The entity type involved.</param>
    /// <param name="innerException">The inner exception.</param>
    public MappingException(string message, Type entityType, Exception innerException)
        : base(message, innerException)
    {
        EntityType = entityType;
    }
}
