namespace MiniORM.Logging;

/// <summary>
/// Represents a log entry from the ORM.
/// </summary>
public readonly struct LogEntry
{
    /// <summary>
    /// Gets the timestamp when the log entry was created.
    /// </summary>
    public DateTime Timestamp { get; init; }

    /// <summary>
    /// Gets the log message.
    /// </summary>
    public string Message { get; init; }

    /// <summary>
    /// Gets the SQL statement if applicable.
    /// </summary>
    public string? Sql { get; init; }

    /// <summary>
    /// Gets the parameter values if applicable.
    /// </summary>
    public Dictionary<string, object?>? Parameters { get; init; }

    /// <summary>
    /// Gets the execution time in milliseconds if applicable.
    /// </summary>
    public long? ExecutionTimeMs { get; init; }

    /// <summary>
    /// Creates a new log entry.
    /// </summary>
    /// <param name="message">The log message.</param>
    /// <param name="sql">Optional SQL statement.</param>
    /// <param name="parameters">Optional parameter values.</param>
    /// <param name="executionTimeMs">Optional execution time in milliseconds.</param>
    public LogEntry(string message, string? sql = null, Dictionary<string, object?>? parameters = null, long? executionTimeMs = null)
    {
        Timestamp = DateTime.UtcNow;
        Message = message ?? throw new ArgumentNullException(nameof(message));
        Sql = sql;
        Parameters = parameters;
        ExecutionTimeMs = executionTimeMs;
    }
}
