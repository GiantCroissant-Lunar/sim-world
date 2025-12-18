using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using ArangoDB.Client;

namespace SimWorld.Storage.ArangoDB;

/// <summary>
/// Storage-specific document representation for settlements in ArangoDB.
/// </summary>
[CollectionProperty(CollectionName = "settlements")]
public sealed class ArangoSettlementDocument
{
    [DocumentProperty(Identifier = IdentifierType.Key)]
    public string Key { get; set; } = string.Empty;

    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Type { get; set; } = string.Empty;

    public string RegionId { get; set; } = string.Empty;

    public string DominantCultureId { get; set; } = string.Empty;

    public string? ControllingStateId { get; set; }

    public long Population { get; set; }

    public double Latitude { get; set; }

    public double Longitude { get; set; }

    public double Elevation { get; set; }

    public long FoundedTick { get; set; }

    public long? EndTick { get; set; }

    public bool IsCapital { get; set; }

    public Collection<ArangoPopulationHistoryEntry> PopulationHistory { get; set; } = new();

    public long CarryingCapacity { get; set; }

    public double GrowthRate { get; set; }

    public double Prosperity { get; set; }

    public Collection<string> TradeRouteIds { get; set; } = new();

    public string? Notes { get; set; }
}

/// <summary>
/// Storage-specific representation of population history entries.
/// </summary>
public sealed class ArangoPopulationHistoryEntry
{
    public long Tick { get; set; }

    public long Population { get; set; }

    public string? Reason { get; set; }
}
