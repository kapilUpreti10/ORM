using MiniORM.Materialization;
using Xunit;

namespace MiniORM.UnitTests.Materialization;

public class ValueConverterTests
{
    [Fact]
    public void ConvertValue_HandlesDBNullAsNull()
    {
        var result = ValueConverter.ConvertValue(DBNull.Value, typeof(string));
        Assert.Null(result);
    }

    [Fact]
    public void ConvertValue_HandlesNullAsNull()
    {
        var result = ValueConverter.ConvertValue(null, typeof(int?));
        Assert.Null(result);
    }

    [Fact]
    public void ConvertValue_ConvertsCompatibleType()
    {
        var result = ValueConverter.ConvertValue(42L, typeof(int));
        Assert.Equal(42, result);
    }

    [Fact]
    public void ConvertValue_ConvertsNullableType()
    {
        var result = ValueConverter.ConvertValue(7, typeof(int?));
        Assert.Equal(7, result);
    }
}
