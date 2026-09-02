namespace MiniORM.Exceptions;

/// <summary>
/// Exception thrown when a transaction operation fails.
/// </summary>
public class TransactionException : OrmException
{
    /// <summary>
    /// Creates a new TransactionException with the specified message.
    /// </summary>
    /// <param name="message">The error message.</param>
    public TransactionException(string message) : base(message)
    {
    }

    /// <summary>
    /// Creates a new TransactionException with the specified message and inner exception.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The inner exception.</param>
    public TransactionException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
