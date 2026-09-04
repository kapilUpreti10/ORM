namespace MiniORM.Logging;

/// <summary>
/// Interface for logging ORM operations.
/// </summary>
public interface ILogger
{
    /// <summary>
    /// Logs a message from the ORM.
    /// </summary>
    /// <param name="entry">The log entry to write.</param>
    void Log(LogEntry entry);

    /// <summary>
    /// Gets or sets whether logging is enabled.
    /// </summary>
    bool IsEnabled { get; set; }
}
