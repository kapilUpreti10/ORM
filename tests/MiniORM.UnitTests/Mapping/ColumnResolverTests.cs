using System.Reflection;
using MiniORM.Attributes;
using MiniORM.Mapping;

namespace MiniORM.UnitTests.Mapping;

public class ColumnResolverTests
{
    [Fact]
    public void ResolveColumnName_WithColumnAttribute_ReturnsAttributeName()
    {
        // Arrange
        var property = typeof(UserWithColumnAttribute).GetProperty(nameof(UserWithColumnAttribute.UserName))!;

        // Act
        var columnName = ColumnResolver.ResolveColumnName(property);

        // Assert
        Assert.Equal("user_name", columnName);
    }

    [Fact]
    public void ResolveColumnName_WithoutAttribute_ReturnsPropertyName()
    {
        // Arrange
        var property = typeof(User).GetProperty(nameof(User.Name))!;

        // Act
        var columnName = ColumnResolver.ResolveColumnName(property);

        // Assert
        Assert.Equal("Name", columnName);
    }

    [Fact]
    public void ResolveColumnName_WithConfiguration_ReturnsConfiguredName()
    {
        // Arrange
        var property = typeof(User).GetProperty(nameof(User.Email))!;
        var mappings = new Dictionary<string, string>
        {
            { "Email", "email_address" }
        };

        // Act
        var columnName = ColumnResolver.ResolveColumnName(property, mappings);

        // Assert
        Assert.Equal("email_address", columnName);
    }

    [Fact]
    public void ResolveColumnName_AttributeTakesPrecedenceOverConfiguration()
    {
        // Arrange
        var property = typeof(UserWithColumnAttribute).GetProperty(nameof(UserWithColumnAttribute.UserName))!;
        var mappings = new Dictionary<string, string>
        {
            { "UserName", "configured_name" }
        };

        // Act
        var columnName = ColumnResolver.ResolveColumnName(property, mappings);

        // Assert
        Assert.Equal("user_name", columnName); // Attribute wins
    }

    [Fact]
    public void ShouldMap_ReturnsTrueForNormalProperty()
    {
        // Arrange
        var property = typeof(User).GetProperty(nameof(User.Name))!;

        // Act
        var shouldMap = ColumnResolver.ShouldMap(property);

        // Assert
        Assert.True(shouldMap);
    }

    [Fact]
    public void ShouldMap_ReturnsFalseForNotMappedProperty()
    {
        // Arrange
        var property = typeof(UserWithNotMapped).GetProperty(nameof(UserWithNotMapped.FullName))!;

        // Act
        var shouldMap = ColumnResolver.ShouldMap(property);

        // Assert
        Assert.False(shouldMap);
    }

    [Fact]
    public void ShouldMap_ReturnsFalseForReadOnlyProperty()
    {
        // Arrange
        var property = typeof(UserWithReadOnly).GetProperty(nameof(UserWithReadOnly.Computed))!;

        // Act
        var shouldMap = ColumnResolver.ShouldMap(property);

        // Assert
        Assert.False(shouldMap);
    }

    [Fact]
    public void ShouldMap_ReturnsFalseForIndexer()
    {
        // Arrange
        var property = typeof(UserWithIndexer).GetProperty("Item")!;

        // Act
        var shouldMap = ColumnResolver.ShouldMap(property);

        // Assert
        Assert.False(shouldMap);
    }

    // Test entities
    public class User
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }

    public class UserWithColumnAttribute
    {
        public int Id { get; set; }

        [Column("user_name")]
        public string UserName { get; set; } = string.Empty;
    }

    public class UserWithNotMapped
    {
        public int Id { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;

        [NotMapped]
        public string FullName => $"{FirstName} {LastName}";
    }

    public class UserWithReadOnly
    {
        public int Id { get; set; }
        public string Computed { get; } = "computed";
    }

    public class UserWithIndexer
    {
        public int Id { get; set; }
        public string this[int index] { get => string.Empty; set { } }
    }
}
