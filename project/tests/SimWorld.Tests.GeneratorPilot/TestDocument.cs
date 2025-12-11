// RFC-023 Generator Pilot Test
// This is an isolated test to verify the source generator works

using ArangoDB.Client;

namespace SimWorld.Tests.GeneratorPilot;

/// <summary>
/// Simple document type for testing
/// </summary>
[CollectionProperty(CollectionName = "test_items")]
internal sealed class TestDocument
{
    [DocumentProperty(Identifier = IdentifierType.Key)]
    public string Key { get; set; } = string.Empty;

    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string WorldId { get; set; } = string.Empty;
}

/// <summary>
/// Simple domain type for testing
/// </summary>
public sealed class TestEntity
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}
