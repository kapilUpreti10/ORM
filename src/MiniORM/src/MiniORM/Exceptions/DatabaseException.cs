namespace MiniORM.Exceptions;

/// <summary>
/// Exception thrown when database execution fails.
/// </summary>
public class DatabaseException : OrmException
{
    /// <summary>
    /// Gets the SQL statement that caused the error, if available.
    /// </summary>
    public string? Sql { get; }

    /// <summary>
    /// Creates a new DatabaseException with the specified message.
    /// </summary>
    /// <param name="message">The error message.</param>
    public DatabaseException(string message) : base(message)
    {
    }

    /// <summary>
    /// Creates a new DatabaseException with the specified message and SQL statement.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="sql">The SQL statement that caused the error.</param>
    public DatabaseException(string message, string sql)
        : base(message)
    {
        Sql = sql;
    }

    /// <summary>
    /// Creates a new DatabaseException with the specified message, SQL statement, and inner exception.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="sql">The SQL statement that caused the error.</param>
    /// <param name="innerException">The inner exception.</param>
    public DatabaseException(string message, string sql, Exception innerException)
        : base(message, innerException)
    {
        Sql = sql;
    }

    /// <summary>
    /// Creates a new DatabaseException with the specified message and inner exception.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The inner exception.</param>
    public DatabaseException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
