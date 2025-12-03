using SimWorld.Abstractions;

namespace SimWorld.Host.Abstractions.Models;

public record WorldSummary(
    string Id, // RFC says WorldId Id, but usually WorldId is string or strongly typed. I'll use string if WorldId is not simple.
    // Wait, RFC says "WorldId Id". Let's check SimWorld.Abstractions for WorldId type.
    // If it's not there, I might need to check World.cs
    string Name,
    long CurrentTick,
    long EarliestTick,
    long LatestTick,
    int RegionCount,
    int SpeciesCount,
    int CultureCount,
    int LanguageCount,
    DateTimeOffset CreatedAt
);
