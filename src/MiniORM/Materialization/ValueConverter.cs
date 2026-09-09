namespace MiniORM.Materialization;

/// <summary>
/// Helper for converting database values to C# property types.
/// Supports primitives, Nullable, Enums, Guids, and DateTimes.
/// </summary>
internal static partial class ValueConverter
{
    /// <summary>
    /// Converts a raw database value to the target property type.
    /// </summary>
    /// <param name="value">The raw value from DataReader.</param>
    /// <param name="targetType">The target property Type.</param>
    /// <returns>The converted value or null.</returns>
    public static object? ConvertValue(object? value, Type targetType)
    {
        if (targetType is null) throw new ArgumentNullException(nameof(targetType));

        if (value is null || value == DBNull.Value)
        {
            return null;
        }

        var underlyingType = Nullable.GetUnderlyingType(targetType) ?? targetType;

        if (underlyingType.IsInstanceOfType(value))
        {
            return value;
        }

        if (underlyingType.IsEnum)
        {
            if (value is string strValue)
            {
                return Enum.Parse(underlyingType, strValue, ignoreCase: true);
            }
            var numericValue = Convert.ChangeType(value, Enum.GetUnderlyingType(underlyingType));
            return Enum.ToObject(underlyingType, numericValue);
        }

        if (underlyingType == typeof(Guid))
        {
            if (value is string guidStr)
            {
                return Guid.Parse(guidStr);
            }
            if (value is byte[] guidBytes)
            {
                return new Guid(guidBytes);
            }
        }

        return Convert.ChangeType(value, underlyingType);
    }
}
