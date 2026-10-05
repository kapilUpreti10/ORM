using MiniORM.Configuration;
using Xunit;

namespace MiniORM.UnitTests.Configuration;

[Collection("ConfigurationState")]
public class ConfigurationCacheTests : IDisposable
{
    public void Dispose()
    {
        ConfigurationCache.Clear();
    }

    private class User
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    private class Product
    {
        public int ProductId { get; set; }
        public string Title { get; set; } = string.Empty;
    }

    [Fact]
    public void Set_ThenGet_ReturnsConfiguration()
    {
        var configuration = new EntityConfiguration<User>().Table("users");
        ConfigurationCache.Set(configuration);

        var result = ConfigurationCache.Get<User>();

        Assert.Same(configuration, result);
    }

    [Fact]
    public void Get_WhenNotConfigured_ReturnsNull()
    {
        var result = ConfigurationCache.Get<User>();

        Assert.Null(result);
    }

    [Fact]
    public void Set_StoresPerType()
    {
        ConfigurationCache.Set(new EntityConfiguration<User>().Table("users"));
        ConfigurationCache.Set(new EntityConfiguration<Product>().Table("products"));

        Assert.Equal("users", ConfigurationCache.Get<User>()!.TableName);
        Assert.Equal("products", ConfigurationCache.Get<Product>()!.TableName);
    }

    [Fact]
    public void Set_OverwritesPreviousConfiguration()
    {
        ConfigurationCache.Set(new EntityConfiguration<User>().Table("users_v1"));
        ConfigurationCache.Set(new EntityConfiguration<User>().Table("users_v2"));

        Assert.Equal("users_v2", ConfigurationCache.Get<User>()!.TableName);
    }

    [Fact]
    public void Get_ByRuntimeType_ReturnsConfiguration()
    {
        ConfigurationCache.Set(new EntityConfiguration<User>().Table("users"));

        var result = ConfigurationCache.Get(typeof(User));

        Assert.NotNull(result);
    }

    [Fact]
    public void Get_ByRuntimeType_WhenNotConfigured_ReturnsNull()
    {
        var result = ConfigurationCache.Get(typeof(Product));

        Assert.Null(result);
    }

    [Fact]
    public void Clear_RemovesAllConfigurations()
    {
        ConfigurationCache.Set(new EntityConfiguration<User>().Table("users"));
        ConfigurationCache.Set(new EntityConfiguration<Product>().Table("products"));

        ConfigurationCache.Clear();

        Assert.Null(ConfigurationCache.Get<User>());
        Assert.Null(ConfigurationCache.Get<Product>());
    }

    [Fact]
    public void Set_ConcurrentAccess_DoesNotCorruptCache()
    {
        var tasks = Enumerable.Range(0, 16).Select(i => Task.Run(() =>
        {
            ConfigurationCache.Set(new EntityConfiguration<User> { });
            ConfigurationCache.Get<User>();
        }));

        Task.WaitAll(tasks.ToArray());

        Assert.NotNull(ConfigurationCache.Get<User>());
    }

    [Fact]
    public void ClearConfigurations_AlsoClearsMetadataBuiltFromConfiguration()
    {
        DatabaseConfiguration.Configure<User>(x => x.Table("configured_users"));
        Assert.Equal("configured_users", Metadata.MetadataCache.Get<User>().TableName);

        DatabaseConfiguration.ClearConfigurations();

        Assert.Null(ConfigurationCache.Get<User>());
        Assert.Equal("Users", Metadata.MetadataCache.Get<User>().TableName);
    }
}
