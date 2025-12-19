using System.Collections.Generic;
using ArangoDB.Client;
using SimWorld.Geology.Abstractions;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Storage.ArangoDB;

[CollectionProperty(CollectionName = "geology_regions")]
internal sealed class ArangoGeologyRegionDocument
{
    [DocumentProperty(Identifier = IdentifierType.Key)]
    public string Key { get; set; } = string.Empty;

    public string RegionId { get; set; } = string.Empty;
    public List<int> VoronoiCellIds { get; set; } = new();
    public CanonicalTick VersionTick { get; set; }
    public TerrainConfig? TerrainSourceOverride { get; set; }
}
