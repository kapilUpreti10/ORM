using System.Text.RegularExpressions;
using MiniORM.Exceptions;

namespace MiniORM.Sql;

/// <summary>
/// Validates SQL identifiers such as table names and column names.
/// Values should be parameterized; identifiers must be validated and quoted.
/// </summary>
public static partial class IdentifierValidator
{
    /// <summary>
    /// Allows simple identifiers such as User, Users, user_name, and UserId.
    /// It intentionally does not allow spaces, semicolons, comments, or SQL keywords mixed with commands.
    /// </summary>
    private static readonly Regex SimpleIdentifierPattern = CreateSimpleIdentifierRegex();

    /// <summary>
    /// Validates a single SQL identifier.
    /// </summary>
    /// <param name="identifier">Identifier to validate.</param>
    /// <exception cref="QueryException">Thrown when the identifier is unsafe.</exception>
    public static void ValidateSimpleIdentifier(string identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier))
        {
            throw new QueryException("SQL identifier cannot be empty.");
        }

        if (!SimpleIdentifierPattern.IsMatch(identifier))
        {
            throw new QueryException($"Unsafe SQL identifier '{identifier}'. Identifiers may only contain letters, numbers, and underscores, and cannot start with a number.");
        }
    }

    /// <summary>
    /// Validates an ORDER BY fragment in the simple public API.
    /// Accepted examples: "Name", "Name ASC", "Age DESC".
    /// </summary>
    /// <param name="orderBy">The order by fragment.</param>
    /// <returns>The parsed column name and descending flag.</returns>
    public static (string Column, bool Descending) ParseOrderBy(string orderBy)
    {
        if (string.IsNullOrWhiteSpace(orderBy))
        {
            throw new QueryException("ORDER BY value cannot be empty.");
        }

        var parts = orderBy.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length is < 1 or > 2)
        {
            throw new QueryException($"Invalid ORDER BY value '{orderBy}'. Use a column name with optional ASC or DESC.");
        }

        ValidateSimpleIdentifier(parts[0]);

        var descending = false;
        if (parts.Length == 2)
        {
            if (parts[1].Equals("ASC", StringComparison.OrdinalIgnoreCase))
            {
                descending = false;
            }
            else if (parts[1].Equals("DESC", StringComparison.OrdinalIgnoreCase))
            {
                descending = true;
            }
            else
            {
                throw new QueryException($"Invalid ORDER BY direction '{parts[1]}'. Use ASC or DESC.");
            }
        }

        return (parts[0], descending);
    }

    [GeneratedRegex("^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.Compiled)]
    private static partial Regex CreateSimpleIdentifierRegex();
}
