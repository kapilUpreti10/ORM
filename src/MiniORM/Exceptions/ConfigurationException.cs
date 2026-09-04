namespace MiniORM.Exceptions;

/// <summary>
/// Exception thrown when there is an error in entity configuration.
/// </summary>
public class ConfigurationException : OrmException
{
    /// <summary>
    /// Gets the entity type involved in the configuration error, if applicable.
    /// </summary>
    public Type? EntityType { get; }

    /// <summary>
    /// Creates a new ConfigurationException with the specified message.
    /// </summary>
    /// <param name="message">The error message.</param>
    public ConfigurationException(string message) : base(message)
    {
    }

    /// <summary>
    /// Creates a new ConfigurationException with the specified message and entity type.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="entityType">The entity type involved.</param>
    public ConfigurationException(string message, Type entityType)
        : base(message)
    {
        EntityType = entityType;
    }

    /// <summary>
    /// Creates a new ConfigurationException with the specified message and inner exception.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The inner exception.</param>
    public ConfigurationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
