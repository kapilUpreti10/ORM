using System.Collections.Concurrent;
using System.Data.Common;
using System.Reflection;
using MiniORM.Providers;

namespace MiniORM.Sql;

/// <summary>
/// Helper class for building ADO.NET DbParameters from anonymous objects, dictionaries, or values.
/// </summary>
public static class ParameterBuilder
{
    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> PropertyCache = new();

    /// <summary>
    /// Creates a list of DbParameter objects from an anonymous object, dictionary, or parameter list.
    /// </summary>
    /// <param name="provider">The SQL provider dialect.</param>
    /// <param name="parameters">The parameter source object.</param>
    /// <returns>A collection of DbParameters.</returns>
    public static IReadOnlyList<DbParameter> CreateParameters(ISqlProvider provider, object? parameters)
    {
        if (parameters is null)
        {
            return Array.Empty<DbParameter>();
        }

        if (parameters is IEnumerable<DbParameter> dbParams)
        {
            return dbParams.ToList();
        }

        if (parameters is IDictionary<string, object?> dict)
        {
            var result = new List<DbParameter>(dict.Count);
            foreach (var kvp in dict)
            {
                result.Add(CreateParameter(provider, kvp.Key, kvp.Value));
            }
            return result;
        }

        var type = parameters.GetType();
        var properties = PropertyCache.GetOrAdd(type, t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance));

        var paramList = new List<DbParameter>(properties.Length);
        foreach (var prop in properties)
        {
            var value = prop.GetValue(parameters);
            paramList.Add(CreateParameter(provider, prop.Name, value));
        }

        return paramList;
    }

    /// <summary>
    /// Creates a single DbParameter formatted according to the provider.
    /// </summary>
    /// <param name="provider">The SQL provider dialect.</param>
    /// <param name="name">The parameter name.</param>
    /// <param name="value">The parameter value.</param>
    /// <returns>A DbParameter.</returns>
    public static DbParameter CreateParameter(ISqlProvider provider, string name, object? value)
    {
        var formattedName = FormatParameterName(provider, name);
        return provider.CreateParameter(formattedName, value ?? DBNull.Value);
    }

    /// <summary>
    /// Formats parameter name with appropriate prefix if missing.
    /// </summary>
    /// <param name="provider">The SQL provider dialect.</param>
    /// <param name="name">The raw parameter name.</param>
    /// <returns>The formatted parameter name.</returns>
    public static string FormatParameterName(ISqlProvider provider, string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Parameter name cannot be empty.", nameof(name));
        }

        var prefix = provider.ParameterPrefix;
        if (name.StartsWith(prefix, StringComparison.Ordinal))
        {
            return name;
        }

        return prefix + name;
    }
}
