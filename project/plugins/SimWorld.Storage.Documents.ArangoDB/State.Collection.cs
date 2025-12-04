using System;
using System.Collections.Generic;
using ArangoDB.Client;

namespace SimWorld.Storage.ArangoDB;

/// <summary>
/// Storage-specific document representation for states in ArangoDB.
/// </summary>
[CollectionProperty(CollectionName = "states")]
public sealed class ArangoStateDocument
{
    [DocumentProperty(Identifier = IdentifierType.Key)]
    public string Key { get; set; } = string.Empty;

    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string GovernmentType { get; set; } = string.Empty;

    public string SuccessionType { get; set; } = string.Empty;

    public string MilitaryDoctrine { get; set; } = string.Empty;

    public string DominantCultureId { get; set; } = string.Empty;

    public string CapitalId { get; set; } = string.Empty;

    public List<string> ControlledRegionIds { get; set; } = new();

    public List<string> AlliedStateIds { get; set; } = new();

    public List<string> AtWarWithStateIds { get; set; } = new();

    public List<string> VassalStateIds { get; set; } = new();

    public string? SuzerainStateId { get; set; }

    public double Stability { get; set; }

    public double Legitimacy { get; set; }

    public long FoundedTick { get; set; }

    public long? EndTick { get; set; }

    public string? CurrentRulerId { get; set; }

    public string? DynastyId { get; set; }

    public string? Notes { get; set; }
}
