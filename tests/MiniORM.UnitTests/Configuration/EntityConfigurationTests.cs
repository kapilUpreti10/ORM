using MiniORM.Configuration;
using MiniORM.Exceptions;
using Xunit;

namespace MiniORM.UnitTests.Configuration;

public class EntityConfigurationTests
{
    private class User
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Age { get; set; }
    }

    [Fact]
    public void Table_SetsTableName()
    {
        var config = new EntityConfiguration<User>().Table("app_users");

        Assert.Equal("app_users", config.TableName);
    }

    [Fact]
    public void Table_EmptyName_Throws()
    {
        var config = new EntityConfiguration<User>();

        Assert.Throws<ConfigurationException>(() => config.Table(" "));
    }

    [Fact]
    public void Table_UnsafeIdentifier_Throws()
    {
        var config = new EntityConfiguration<User>();

        Assert.Throws<ConfigurationException>(() => config.Table("Users; DROP TABLE Users"));
    }

    [Fact]
    public void Schema_SetsSchemaName()
    {
        var config = new EntityConfiguration<User>().Schema("dbo");

        Assert.Equal("dbo", config.SchemaName);
    }

    [Fact]
    public void Schema_EmptyName_Throws()
    {
        var config = new EntityConfiguration<User>();

        Assert.Throws<ConfigurationException>(() => config.Schema(""));
    }

    [Fact]
    public void Schema_UnsafeIdentifier_Throws()
    {
        var config = new EntityConfiguration<User>();

        Assert.Throws<ConfigurationException>(() => config.Schema("dbo; DROP"));
    }

    [Fact]
    public void Key_UsingString_SetsKeyPropertyName()
    {
        var config = new EntityConfiguration<User>().Key("Id");

        Assert.Equal("Id", config.KeyPropertyName);
    }

    [Fact]
    public void Key_UsingExpression_SetsKeyPropertyName()
    {
        var config = new EntityConfiguration<User>().Key(u => u.Id);

        Assert.Equal("Id", config.KeyPropertyName);
    }

    [Fact]
    public void Key_PropertyDoesNotExist_Throws()
    {
        var config = new EntityConfiguration<User>();

        Assert.Throws<ConfigurationException>(() => config.Key("Missing"));
    }

    [Fact]
    public void Column_UsingStrings_MapsProperty()
    {
        var config = new EntityConfiguration<User>().Column("Name", "full_name");

        Assert.Equal("full_name", config.ColumnMappings["Name"]);
    }

    [Fact]
    public void Column_UsingExpression_MapsProperty()
    {
        var config = new EntityConfiguration<User>().Column(u => u.Name, "full_name");

        Assert.Equal("full_name", config.ColumnMappings["Name"]);
    }

    [Fact]
    public void Column_PropertyDoesNotExist_Throws()
    {
        var config = new EntityConfiguration<User>();

        Assert.Throws<ConfigurationException>(() => config.Column("Missing", "col"));
    }

    [Fact]
    public void Column_UnsafeColumnName_Throws()
    {
        var config = new EntityConfiguration<User>();

        Assert.Throws<ConfigurationException>(() => config.Column("Name", "Name; DROP"));
    }

    [Fact]
    public void Column_EmptyColumnName_Throws()
    {
        var config = new EntityConfiguration<User>();

        Assert.Throws<ConfigurationException>(() => config.Column("Name", ""));
    }

    [Fact]
    public void Validate_FullyValidConfiguration_DoesNotThrow()
    {
        var config = new EntityConfiguration<User>()
            .Table("app_users")
            .Schema("dbo")
            .Key(u => u.Id)
            .Column(u => u.Name, "full_name");

        config.Validate();
    }

    [Fact]
    public void Validate_WithNoSettings_DoesNotThrow()
    {
        new EntityConfiguration<User>().Validate();
    }

    [Fact]
    public void Chaining_MultipleCalls_ReturnSameInstance()
    {
        var config = new EntityConfiguration<User>();

        var result = config.Table("users").Schema("dbo").Key(u => u.Id).Column(u => u.Name, "full_name");

        Assert.Same(config, result);
    }
}
