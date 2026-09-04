using MiniORM.Attributes;
using MiniORM.Configuration;
using MiniORM.Mapping;
using MiniORM.Metadata;

namespace MiniORM.UnitTests.Mapping;

public class TableNameResolverTests
{
    [Fact]
    public void ResolveTableName_WithTableAttribute_ReturnsAttributeName()
    {
        // Arrange
        var entityType = typeof(UserWithTableAttribute);

        // Act
        var tableName = TableNameResolver.ResolveTableName(entityType);

        // Assert
        Assert.Equal("app_users", tableName);
    }

    [Fact]
    public void ResolveTableName_WithoutAttribute_ReturnsPluralizedName()
    {
        // Arrange
        var entityType = typeof(User);

        // Act
        var tableName = TableNameResolver.ResolveTableName(entityType);

        // Assert
        Assert.Equal("Users", tableName);
    }

    [Fact]
    public void ResolveTableName_WithConfiguration_ReturnsConfiguredName()
    {
        // Arrange
        var configuration = new EntityConfiguration<User>();
        configuration.Table("custom_users");
        var entityType = typeof(User);

        // Act
        var tableName = TableNameResolver.ResolveTableName(entityType, configuration);

        // Assert
        Assert.Equal("custom_users", tableName);
    }

    [Fact]
    public void ResolveTableName_AttributeTakesPrecedenceOverConfiguration()
    {
        // Arrange
        var configuration = new EntityConfiguration<UserWithTableAttribute>();
        configuration.Table("config_users");

        // Act
        var tableName = TableNameResolver.ResolveTableName(typeof(UserWithTableAttribute), configuration);

        // Assert
        Assert.Equal("app_users", tableName); // Attribute wins
    }

    [Fact]
    public void ResolveTableName_PluralizesCorrectly()
    {
        // Test various pluralization rules
        Assert.Equal("People", TableNameResolver.ResolveTableName(typeof(Person)));
        Assert.Equal("Children", TableNameResolver.ResolveTableName(typeof(Child)));
        Assert.Equal("Categories", TableNameResolver.ResolveTableName(typeof(Category)));
        Assert.Equal("Boxes", TableNameResolver.ResolveTableName(typeof(Box)));
        Assert.Equal("Users", TableNameResolver.ResolveTableName(typeof(User)));
    }

    [Fact]
    public void ResolveSchema_WithTableAttribute_ReturnsAttributeSchema()
    {
        // Arrange
        var entityType = typeof(UserWithSchema);

        // Act
        var schema = TableNameResolver.ResolveSchema(entityType);

        // Assert
        Assert.Equal("app", schema);
    }

    [Fact]
    public void ResolveSchema_WithConfiguration_ReturnsConfiguredSchema()
    {
        // Arrange
        var configuration = new EntityConfiguration<User>();
        configuration.Schema("custom_schema");

        // Act
        var schema = TableNameResolver.ResolveSchema(typeof(User), configuration);

        // Assert
        Assert.Equal("custom_schema", schema);
    }

    [Fact]
    public void ResolveSchema_WithoutSchema_ReturnsNull()
    {
        // Arrange
        var entityType = typeof(User);

        // Act
        var schema = TableNameResolver.ResolveSchema(entityType);

        // Assert
        Assert.Null(schema);
    }

    // Test entities
    public class User
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    [Table("app_users")]
    public class UserWithTableAttribute
    {
        public int Id { get; set; }
    }

    [Table("users", Schema = "app")]
    public class UserWithSchema
    {
        public int Id { get; set; }
    }

    public class Person { public int Id { get; set; } }
    public class Child { public int Id { get; set; } }
    public class Category { public int Id { get; set; } }
    public class Box { public int Id { get; set; } }
}
