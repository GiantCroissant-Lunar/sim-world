using ArangoDB.Client;
using SimWorld.Climate.Abstractions;
using Plate.TimeDete.Time.Primitives;
using System.Diagnostics.CodeAnalysis;

namespace SimWorld.Storage.ArangoDB;

[CollectionProperty(CollectionName = "climate_zones")]
[SuppressMessage(
    "Performance",
    "CA1812:Avoid uninstantiated internal classes",
    Justification = "Instantiated by ArangoDB client via reflection/serialization.")]
internal sealed class ArangoClimateZoneDocument
{
    [DocumentProperty(Identifier = IdentifierType.Key)]
    public string Key { get; set; } = string.Empty;

    public string Id { get; set; } = string.Empty;
    public string RegionId { get; set; } = string.Empty;
    public KoppenClassification Type { get; set; }
    public double AvgTemp { get; set; }
    public double AnnualRainfall { get; set; }
    public CanonicalTick LastUpdated { get; set; }
}
