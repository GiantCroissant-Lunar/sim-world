using ArangoDB.Client;

namespace SimWorld.Storage.ArangoDB;

/// <summary>
/// ArangoDB edge collection for region containment relationships (parent → child hierarchy).
/// This implements the region_contains edge collection specified in RFC-008 §3.3.
/// </summary>
[CollectionProperty(CollectionName = "region_contains")]
internal sealed class ArangoRegionContainsEdge
{
    /// <summary>
    /// Edge document ID.
    /// </summary>
    [DocumentProperty(Identifier = IdentifierType.Key)]
    public required string Key { get; init; }

    /// <summary>
    /// The parent region ID (from vertex).
    /// </summary>
    [DocumentProperty(Identifier = IdentifierType.EdgeFrom)]
    public required string From { get; init; }

    /// <summary>
    /// The child region ID (to vertex).
    /// </summary>
    [DocumentProperty(Identifier = IdentifierType.EdgeTo)]
    public required string To { get; init; }

    /// <summary>
    /// The tick when this containment relationship was established.
    /// </summary>
    public required long EstablishedTick { get; init; }

    /// <summary>
    /// Optional metadata about the containment relationship.
    /// </summary>
    public string? Metadata { get; init; }
}
