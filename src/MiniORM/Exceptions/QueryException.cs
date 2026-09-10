namespace MiniORM.Exceptions;

/// <summary>
/// Exception thrown when a query cannot be built, validated, or executed.
/// </summary>
public class QueryException : OrmException
{
    /// <summary>
    /// Gets the query text that caused the error, if available.
    /// </summary>
    public string? QueryText { get; }

    /// <summary>
    /// Creates a new QueryException with the specified message.
    /// </summary>
    /// <param name="message">The error message.</param>
    public QueryException(string message) : base(message)
    {
    }

    /// <summary>
    /// Creates a new QueryException with the specified message and query text.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="queryText">The query text that caused the error.</param>
    public QueryException(string message, string queryText)
        : base(message)
    {
        QueryText = queryText;
    }

    /// <summary>
    /// Creates a new QueryException with the specified message and inner exception.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The inner exception.</param>
    public QueryException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>
    /// Creates a new QueryException with the specified message, query text, and inner exception.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="queryText">The query text that caused the error.</param>
    /// <param name="innerException">The inner exception.</param>
    public QueryException(string message, string queryText, Exception innerException)
        : base(message, innerException)
    {
        QueryText = queryText;
    }
}
