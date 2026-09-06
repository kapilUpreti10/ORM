using System.Data;
using System.Data.Common;
using MiniORM.Exceptions;
using MiniORM.Providers;
using MiniORM.SqlServer;

namespace MiniORM.UnitTests;

public class DatabaseTests
{
    private readonly ISqlProvider _provider = new SqlServerProvider();

    [Fact]
    public void Constructor_Throws_WhenConnectionStringIsEmpty()
    {
        Assert.Throws<ArgumentException>(() => new Database("", _provider));
    }

    [Fact]
    public void Constructor_Throws_WhenProviderIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new Database("Server=localhost;", null!));
    }

    [Fact]
    public void Dispose_DisposesOwnedResources()
    {
        var db = new Database("Server=localhost;Database=TestDb;Integrated Security=True;TrustServerCertificate=True;", _provider);
        db.Dispose();

        Assert.Throws<ObjectDisposedException>(() => db.GetOpenConnection());
    }

    [Fact]
    public async Task DisposeAsync_DisposesOwnedResources()
    {
        var db = new Database("Server=localhost;Database=TestDb;Integrated Security=True;TrustServerCertificate=True;", _provider);
        await db.DisposeAsync();

        Assert.Throws<ObjectDisposedException>(() => db.GetOpenConnection());
    }
}
