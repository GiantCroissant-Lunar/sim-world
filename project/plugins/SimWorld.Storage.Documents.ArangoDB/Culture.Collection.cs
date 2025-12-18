using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using ArangoDB.Client;

namespace SimWorld.Storage.ArangoDB;

/// <summary>
/// Storage-specific document representation for cultures in ArangoDB.
/// </summary>
[CollectionProperty(CollectionName = "cultures")]
public sealed class ArangoCultureDocument
{
    [DocumentProperty(Identifier = IdentifierType.Key)]
    public string Key { get; set; } = string.Empty;

    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? ParentCultureId { get; set; }

    public long BranchTick { get; set; }

    public string LanguageId { get; set; } = string.Empty;

    public string PrimaryRegionId { get; set; } = string.Empty;

    public Collection<string> PresentRegionIds { get; set; } = new();

    public Collection<ArangoCulturalTrait> Traits { get; set; } = new();

    public Dictionary<string, double> Values { get; set; } = new();

    public string TechLevel { get; set; } = string.Empty;

    public double Stability { get; set; }

    public double Legitimacy { get; set; }

    public long FoundedTick { get; set; }

    public long? EndTick { get; set; }

    public string? Notes { get; set; }
}

/// <summary>
/// Storage-specific representation of cultural traits.
/// </summary>
public sealed class ArangoCulturalTrait
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public double Strength { get; set; }

    public string Description { get; set; } = string.Empty;
}
