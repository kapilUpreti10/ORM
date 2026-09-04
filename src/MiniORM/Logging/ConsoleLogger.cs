namespace MiniORM.Logging;

/// <summary>
/// Simple console logger for development and debugging.
/// </summary>
public class ConsoleLogger : ILogger
{
    /// <inheritdoc />
    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// Gets or sets whether parameter values should be logged.
    /// Disabled by default to avoid accidentally logging sensitive data.
    /// </summary>
    public bool LogParameterValues { get; set; }

    /// <inheritdoc />
    public void Log(LogEntry entry)
    {
        if (!IsEnabled)
        {
            return;
        }

        Console.WriteLine($"[{entry.Timestamp:O}] {entry.Message}");

        if (!string.IsNullOrWhiteSpace(entry.Sql))
        {
            Console.WriteLine("SQL:");
            Console.WriteLine(entry.Sql);
        }

        if (LogParameterValues && entry.Parameters is { Count: > 0 })
        {
            Console.WriteLine("Parameters:");
            foreach (var parameter in entry.Parameters)
            {
                Console.WriteLine($"  {parameter.Key} = {parameter.Value ?? "NULL"}");
            }
        }
        else if (entry.Parameters is { Count: > 0 })
        {
            Console.WriteLine($"Parameters: {entry.Parameters.Count} parameter(s), values hidden");
        }

        if (entry.ExecutionTimeMs is not null)
        {
            Console.WriteLine($"Time: {entry.ExecutionTimeMs} ms");
        }
    }
}
