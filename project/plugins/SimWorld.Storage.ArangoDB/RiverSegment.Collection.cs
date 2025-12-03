using ArangoDB.Client;

namespace SimWorld.Storage.ArangoDB;

[CollectionProperty(CollectionName = "river_segments")]
internal sealed class ArangoRiverSegmentDocument
{
    [DocumentProperty(Identifier = IdentifierType.Key)]
    public string Key { get; set; } = string.Empty;

    [DocumentProperty(Identifier = IdentifierType.Handle)]
    public string Id { get; set; } = string.Empty;

    [DocumentProperty(Identifier = IdentifierType.EdgeFrom)]
    public string From { get; set; } = string.Empty;

    [DocumentProperty(Identifier = IdentifierType.EdgeTo)]
    public string To { get; set; } = string.Empty;

    public string SegmentId { get; set; } = string.Empty;
    public int VoronoiEdgeId { get; set; }
    public double Volume { get; set; }
    public double SedimentLoad { get; set; }
    public string RiverId { get; set; } = string.Empty;
}
