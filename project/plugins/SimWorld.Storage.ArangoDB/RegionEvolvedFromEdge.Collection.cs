using ArangoDB.Client;

namespace SimWorld.Storage.ArangoDB;

/// <summary>
/// ArangoDB edge collection for region evolution relationships (split/merge lineage).
/// This implements the region_evolved_from edge collection specified in RFC-008 §3.3.
/// </summary>
[CollectionProperty(CollectionName = "region_evolved_from")]
internal sealed class ArangoRegionEvolvedFromEdge
{
    /// <summary>
    /// Edge document ID.
    /// </summary>
    [DocumentProperty(Identifier = IdentifierType.Key)]
    public required string Key { get; init; }

    /// <summary>
    /// The source region ID (from vertex - original region).
    /// </summary>
    [DocumentProperty(Identifier = IdentifierType.EdgeFrom)]
    public required string From { get; init; }

    /// <summary>
    /// The target region ID (to vertex - evolved region).
    /// </summary>
    [DocumentProperty(Identifier = IdentifierType.EdgeTo)]
    public required string To { get; init; }

    /// <summary>
    /// The tick when this evolution relationship was established.
    /// </summary>
    public required long EvolutionTick { get; init; }

    /// <summary>
    /// Type of evolution (split, merge, etc.).
    /// </summary>
    public required string EvolutionType { get; init; }

    /// <summary>
    /// Optional metadata about the evolution relationship.
    /// </summary>
    public string? Metadata { get; init; }
}
