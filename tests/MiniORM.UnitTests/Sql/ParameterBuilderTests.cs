using MiniORM.Providers;
using MiniORM.Sql;
using MiniORM.SqlServer;

namespace MiniORM.UnitTests.Sql;

public class ParameterBuilderTests
{
    private readonly ISqlProvider _provider = new SqlServerProvider();

    [Fact]
    public void FormatParameterName_AddsPrefix_WhenMissing()
    {
        var formatted = ParameterBuilder.FormatParameterName(_provider, "age");
        Assert.Equal("@age", formatted);
    }

    [Fact]
    public void FormatParameterName_PreservesPrefix_WhenPresent()
    {
        var formatted = ParameterBuilder.FormatParameterName(_provider, "@age");
        Assert.Equal("@age", formatted);
    }

    [Fact]
    public void FormatParameterName_Throws_WhenEmpty()
    {
        Assert.Throws<ArgumentException>(() => ParameterBuilder.FormatParameterName(_provider, ""));
    }

    [Fact]
    public void CreateParameters_ReturnsEmpty_WhenNull()
    {
        var paramsList = ParameterBuilder.CreateParameters(_provider, null);
        Assert.Empty(paramsList);
    }

    [Fact]
    public void CreateParameters_FromAnonymousObject()
    {
        var input = new { Age = 25, Name = "Alice" };
        var paramsList = ParameterBuilder.CreateParameters(_provider, input);

        Assert.Equal(2, paramsList.Count);
        Assert.Equal("@Age", paramsList[0].ParameterName);
        Assert.Equal(25, paramsList[0].Value);
        Assert.Equal("@Name", paramsList[1].ParameterName);
        Assert.Equal("Alice", paramsList[1].Value);
    }

    [Fact]
    public void CreateParameters_FromDictionary()
    {
        var dict = new Dictionary<string, object?>
        {
            { "id", 10 },
            { "email", "test@example.com" }
        };

        var paramsList = ParameterBuilder.CreateParameters(_provider, dict);

        Assert.Equal(2, paramsList.Count);
        Assert.Equal("@id", paramsList[0].ParameterName);
        Assert.Equal(10, paramsList[0].Value);
        Assert.Equal("@email", paramsList[1].ParameterName);
        Assert.Equal("test@example.com", paramsList[1].Value);
    }

    [Fact]
    public void CreateParameters_HandlesNullValueAsDBNull()
    {
        var input = new { Address = (string?)null };
        var paramsList = ParameterBuilder.CreateParameters(_provider, input);

        Assert.Single(paramsList);
        Assert.Equal(DBNull.Value, paramsList[0].Value);
    }
}
