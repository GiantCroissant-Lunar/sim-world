using System.Collections.Generic;
using ArangoDB.Client;
using SimWorld.Geology.Abstractions;
using Plate.TimeDete.Time.Primitives;
using System.Diagnostics.CodeAnalysis;

namespace SimWorld.Storage.ArangoDB;

[CollectionProperty(CollectionName = "geology_regions")]
[SuppressMessage(
    "Performance",
    "CA1812:Avoid uninstantiated internal classes",
    Justification = "Instantiated by ArangoDB client via reflection/serialization.")]
internal sealed class ArangoGeologyRegionDocument
{
    [DocumentProperty(Identifier = IdentifierType.Key)]
    public string Key { get; set; } = string.Empty;

    public string RegionId { get; set; } = string.Empty;
    public List<int> VoronoiCellIds { get; set; } = new();
    public CanonicalTick VersionTick { get; set; }
    public TerrainConfig? TerrainSourceOverride { get; set; }
}
