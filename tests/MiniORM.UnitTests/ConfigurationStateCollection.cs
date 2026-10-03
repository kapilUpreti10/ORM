using Xunit;

namespace MiniORM.UnitTests;

/// <summary>
/// Collection for tests that mutate the global <c>ConfigurationCache</c> and
/// <c>MetadataCache</c>. xUnit runs different collections in parallel, so these
/// classes must be grouped to avoid cross-test cache pollution.
/// </summary>
[CollectionDefinition("ConfigurationState")]
public class ConfigurationStateCollection
{
}
