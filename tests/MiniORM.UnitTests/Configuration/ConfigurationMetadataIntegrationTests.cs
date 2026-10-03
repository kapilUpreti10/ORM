using MiniORM.Configuration;
using MiniORM.Exceptions;
using MiniORM.Mapping;
using MiniORM.Metadata;
using Xunit;

namespace MiniORM.UnitTests.Configuration;

[Collection("ConfigurationState")]
public class ConfigurationMetadataIntegrationTests : IDisposable
{
    public void Dispose()
    {
        ConfigurationCache.Clear();
        MetadataCache.Clear();
    }

    private class User
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    private class Article
    {
        public int ArticleId { get; set; }
        public string Headline { get; set; } = string.Empty;
    }

    [Fact]
    public void Configure_ThenBuild_UsesConfiguredTable()
    {
        DatabaseConfiguration.Configure<User>(x => x.Table("app_users"));

        var metadata = MetadataBuilder.Build(typeof(User));

        Assert.Equal("app_users", metadata.TableName);
    }

    [Fact]
    public void Configure_ThenBuild_UsesConfiguredSchema()
    {
        DatabaseConfiguration.Configure<User>(x => x.Schema("custom_schema"));

        var metadata = MetadataBuilder.Build(typeof(User));

        Assert.Equal("custom_schema", metadata.Schema);
    }

    [Fact]
    public void Configure_ThenBuild_UsesConfiguredKey()
    {
        DatabaseConfiguration.Configure<Article>(x => x.Key(a => a.ArticleId));

        var metadata = MetadataBuilder.Build(typeof(Article));

        Assert.Equal("ArticleId", metadata.KeyProperty?.PropertyName);
    }

    [Fact]
    public void Configure_ThenBuild_UsesConfiguredColumn()
    {
        DatabaseConfiguration.Configure<User>(x => x.Column(u => u.Name, "full_name"));

        var metadata = MetadataBuilder.Build(typeof(User));
        var nameProperty = metadata.GetPropertyByPropertyName("Name");

        Assert.Equal("full_name", nameProperty?.ColumnName);
    }

    [Fact]
    public void Configure_AfterMetadataCached_InvalidatesCache()
    {
        // Build once so convention-based metadata is cached.
        var before = MetadataCache.Get<User>();
        Assert.Equal("Users", before.TableName);

        DatabaseConfiguration.Configure<User>(x => x.Table("late_config"));

        var after = MetadataCache.Get<User>();
        Assert.Equal("late_config", after.TableName);
    }

    [Fact]
    public void Configure_WithInvalidKey_ThrowsAtConfigureTime()
    {
        Assert.Throws<ConfigurationException>(
            () => DatabaseConfiguration.Configure<User>(x => x.Key("DoesNotExist")));
    }

    [Fact]
    public void Configure_WithUnsafeTableName_ThrowsAtConfigureTime()
    {
        Assert.Throws<ConfigurationException>(
            () => DatabaseConfiguration.Configure<User>(x => x.Table("users; DROP TABLE users")));
    }

    [Fact]
    public void Configure_WithUnsafeColumnName_ThrowsAtConfigureTime()
    {
        Assert.Throws<ConfigurationException>(
            () => DatabaseConfiguration.Configure<User>(x => x.Column(u => u.Name, "name; DROP")));
    }

    [Fact]
    public void Configure_WithNonexistentColumnProperty_ThrowsAtConfigureTime()
    {
        Assert.Throws<ConfigurationException>(
            () => DatabaseConfiguration.Configure<User>(x => x.Column("Missing", "y")));
    }

    [Fact]
    public void Configure_DoesNotStoreInvalidConfiguration()
    {
        try
        {
            DatabaseConfiguration.Configure<User>(x => x.Key("Missing"));
        }
        catch (ConfigurationException)
        {
            // expected
        }

        Assert.Null(ConfigurationCache.Get<User>());
    }

    [Fact]
    public void ClearConfigurations_RemovesCachedConfiguration()
    {
        DatabaseConfiguration.Configure<User>(x => x.Table("users"));
        DatabaseConfiguration.ClearConfigurations();

        Assert.Null(ConfigurationCache.Get<User>());
    }
}
