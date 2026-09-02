namespace MiniORM.Exceptions;

/// <summary>
/// Base exception for all MiniORM-related errors.
/// </summary>
public class OrmException : Exception
{
    /// <summary>
    /// Creates a new OrmException with the specified message.
    /// </summary>
    /// <param name="message">The error message.</param>
    public OrmException(string message) : base(message)
    {
    }

    /// <summary>
    /// Creates a new OrmException with the specified message and inner exception.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The inner exception.</param>
    public OrmException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
