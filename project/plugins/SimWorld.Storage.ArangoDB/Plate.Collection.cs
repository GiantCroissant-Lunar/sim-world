using System.Collections.Generic;
using ArangoDB.Client;
using SimWorld.Abstractions.Geology;
using SimWorld.Abstractions.Space;
using SimWorld.Abstractions.Time;

namespace SimWorld.Storage.ArangoDB;

[CollectionProperty(CollectionName = "plates")]
internal sealed class ArangoPlateDocument
{
    [DocumentProperty(Identifier = IdentifierType.Key)]
    public string Key { get; set; } = string.Empty;

    public string Id { get; set; } = string.Empty;
    public string WorldId { get; set; } = string.Empty;
    public Point2D<CanonicalLength> Center { get; set; } = new(CanonicalLength.Zero, CanonicalLength.Zero);
    public Point2D<CanonicalLength> Velocity { get; set; } = new(CanonicalLength.Zero, CanonicalLength.Zero);
    public double Density { get; set; }
    public CanonicalLength ElevationBase { get; set; }
    public CanonicalTick FormedTick { get; set; }
    public List<string> BoundaryIds { get; set; } = new();
}
