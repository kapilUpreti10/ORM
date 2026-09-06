using Microsoft.Data.SqlClient;
using MiniORM.SqlServer;

namespace MiniORM.UnitTests.Providers;

public class SqlServerProviderTests
{
    private readonly SqlServerProvider _provider = new();

    [Fact]
    public void Properties_ReturnExpectedValues()
    {
        Assert.Equal("SqlServer", _provider.Name);
        Assert.Equal("@", _provider.ParameterPrefix);
    }

    [Fact]
    public void CreateConnection_ReturnsSqlConnection()
    {
        var connStr = "Server=localhost;Database=TestDb;Integrated Security=True;TrustServerCertificate=True;";
        using var conn = _provider.CreateConnection(connStr);
        Assert.IsType<SqlConnection>(conn);
        Assert.Equal(connStr, conn.ConnectionString);
    }

    [Fact]
    public void CreateConnection_Throws_WhenConnectionStringIsEmpty()
    {
        Assert.Throws<ArgumentException>(() => _provider.CreateConnection(""));
    }

    [Fact]
    public void CreateParameter_ReturnsSqlParameter()
    {
        var param = _provider.CreateParameter("@name", "John");
        Assert.IsType<SqlParameter>(param);
        Assert.Equal("@name", param.ParameterName);
        Assert.Equal("John", param.Value);
    }

    [Fact]
    public void CreateParameter_HandlesNullValue()
    {
        var param = _provider.CreateParameter("@name", null);
        Assert.Equal(DBNull.Value, param.Value);
    }

    [Fact]
    public void QuoteIdentifier_QuotesBrackets()
    {
        Assert.Equal("[Users]", _provider.QuoteIdentifier("Users"));
    }
}
