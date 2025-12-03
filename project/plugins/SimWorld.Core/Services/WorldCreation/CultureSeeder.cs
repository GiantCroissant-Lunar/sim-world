using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Culture;
using SimWorld.Abstractions.Events;
using SimWorld.Abstractions.Language;
using SimWorld.Abstractions.Settlement;
using SimWorld.Abstractions.Space;
using SimWorld.Abstractions.Time;
using SimWorld.Abstractions.WorldCreation;
using SimWorld.Abstractions.Primordial;
using System.Text.Json;

namespace SimWorld.Core.Services.WorldCreation;

/// <summary>
/// Seeds initial cultures (called after biological phase completes).
/// </summary>
public class CultureSeeder
{
    private readonly ICultureRepository _cultureRepository;
    private readonly ISettlementRepository _settlementRepository;
    private readonly ILanguageRepository _languageRepository;
    private readonly IRegionRepository _regionRepository;
    private readonly IEventStore _events;
    private readonly IPrimordialNameGenerator _nameGenerator;

    public CultureSeeder(
        ICultureRepository cultureRepository,
        ISettlementRepository settlementRepository,
        ILanguageRepository languageRepository,
        IRegionRepository regionRepository,
        IEventStore events,
        IPrimordialNameGenerator nameGenerator)
    {
        _cultureRepository = cultureRepository;
        _settlementRepository = settlementRepository;
        _languageRepository = languageRepository;
        _regionRepository = regionRepository;
        _events = events;
        _nameGenerator = nameGenerator;
    }

    public async Task<CultureSeedResult> SeedInitialCulturesAsync(
        string worldId,
        WorldCreationConfig config,
        CancellationToken ct)
    {
        var rng = new Random((int)config.Seed + 4000);
        var tick = 4; // After species seeding
        var culturesCreated = 0;
        var settlementsCreated = 0;

        // Get all regions for culture distribution
        var regions = await _regionRepository.GetAllAsync(worldId, ct);

        // Determine number of initial cultures based on world scale
        int cultureCount = config.Scale.WorldExtent.Area.Value switch
        {
            < 1000000 => 3,    // Small world
            < 10000000 => 8,   // Medium world
            _ => 15            // Large world
        };

        // Create initial cultures
        for (int i = 0; i < cultureCount; i++)
        {
            var culture = await CreateInitialCulture(worldId, regions, rng, tick);
            await _cultureRepository.CreateAsync(culture, ct);
            culturesCreated++;

            // Emit CultureFounded event
            await _events.AppendEvent(new WorldEvent
            {
                WorldId = worldId,
                Tick = tick,
                EventType = "CultureFounded",
                DomainLayer = "Culture",
                EntityType = "Culture",
                EntityId = culture.Id,
                Payload = JsonSerializer.Serialize(new
                {
                    CultureId = culture.Id,
                    CultureName = culture.Name,
                    PrimaryRegionId = culture.PrimaryRegionId,
                    LanguageId = culture.LanguageId
                }),
                PreviousHash = null, // Will be set by event store
                Timestamp = DateTimeOffset.UtcNow
            }, ct);

            // Create initial settlement for this culture
            var settlement = await CreateInitialSettlement(worldId, culture, regions, rng, tick);
            await _settlementRepository.CreateAsync(settlement, ct);
            settlementsCreated++;

            // Emit SettlementFounded event
            await _events.AppendEvent(new WorldEvent
            {
                WorldId = worldId,
                Tick = tick + 1,
                EventType = "SettlementFounded",
                DomainLayer = "Settlement",
                EntityType = "Settlement",
                EntityId = settlement.Id,
                Payload = JsonSerializer.Serialize(new
                {
                    SettlementId = settlement.Id,
                    SettlementName = settlement.Name,
                    CultureId = culture.Id,
                    RegionId = settlement.RegionId
                }),
                PreviousHash = null, // Will be set by event store
                Timestamp = DateTimeOffset.UtcNow
            }, ct);

            tick += 2; // Increment tick for next culture
        }

        return new CultureSeedResult
        {
            CultureCount = culturesCreated,
            SettlementCount = settlementsCreated,
            LanguageCount = culturesCreated // Each culture gets its own derived language
        };
    }

    private async Task<Culture> CreateInitialCulture(
        string worldId,
        List<Region> regions,
        Random rng,
        long foundedTick)
    {
        // Select a primary region for the culture
        var primaryRegion = regions[rng.Next(regions.Count)];

        // Generate cultural traits
        var traits = GenerateInitialCulturalTraits(rng);

        // Generate cultural values
        var values = GenerateInitialCulturalValues(rng);

        // Create a derived language from primordial lexemes
        var languageId = $"lang_{worldId}_{Guid.NewGuid():N}";

        // Create the culture
        return new Culture
        {
            Id = $"culture_{worldId}_{Guid.NewGuid():N}",
            Name = _nameGenerator.GenerateCultureName(),
            ParentCultureId = null, // Root culture
            BranchTick = foundedTick,
            LanguageId = languageId,
            PrimaryRegionId = primaryRegion.Id.Value,
            PresentRegionIds = new List<string> { primaryRegion.Id.Value },
            Traits = traits,
            Values = values,
            TechLevel = TechLevel.StoneAge, // Start with basic technology
            Stability = 0.8 + rng.NextDouble() * 0.2, // 0.8-1.0 stability
            Legitimacy = 0.7 + rng.NextDouble() * 0.3, // 0.7-1.0 legitimacy
            FoundedTick = foundedTick,
            EndTick = null,
            Notes = "Initial primordial culture",
            SchemaVersion = 1
        };
    }

    private async Task<Settlement> CreateInitialSettlement(
        string worldId,
        Culture culture,
        List<Region> regions,
        Random rng,
        long foundedTick)
    {
        // Find the primary region for this culture
        var primaryRegion = regions.First(r => r.Id.Value == culture.PrimaryRegionId);

        // Generate settlement name based on culture's language
        var settlementName = _nameGenerator.GenerateSettlementName();

        // Create the settlement
        return new Settlement
        {
            Id = $"settlement_{worldId}_{Guid.NewGuid():N}",
            Name = settlementName,
            RegionId = primaryRegion.Id.Value,
            CultureId = culture.Id,
            FoundedTick = foundedTick,
            Population = rng.Next(100, 1000), // Initial population
            IsCapital = true,
            IsMajorCity = true,
            IsTradeHub = rng.NextDouble() > 0.7,
            IsReligiousCenter = rng.NextDouble() > 0.6,
            IsEducationalCenter = rng.NextDouble() > 0.5,
            Site = primaryRegion.Site,
            Area = new CanonicalArea(primaryRegion.Area.Value * 0.01), // 1% of region area
            Notes = "Initial primordial settlement",
            SchemaVersion = 1
        };
    }

    private List<CulturalTrait> GenerateInitialCulturalTraits(Random rng)
    {
        var traits = new List<CulturalTrait>();
        var traitCategories = new[] { "Social", "Religious", "Martial", "Artistic", "Economic" };

        foreach (var category in traitCategories)
        {
            traits.Add(new CulturalTrait
            {
                Id = $"trait_{Guid.NewGuid():N}",
                Name = _nameGenerator.GenerateTraitName(category),
                Category = category,
                Strength = 0.5 + rng.NextDouble() * 0.5, // 0.5-1.0 strength
                Description = $"Initial {category.ToLower()} trait"
            });
        }

        return traits;
    }

    private Dictionary<string, double> GenerateInitialCulturalValues(Random rng)
    {
        var values = new Dictionary<string, double>();
        var valueTypes = new[] { "Individualism", "Collectivism", "Tradition", "Innovation", "Peace", "War", "Nature", "Technology" };

        foreach (var valueType in valueTypes)
        {
            values[valueType] = rng.NextDouble(); // 0.0-1.0 value strength
        }

        return values;
    }
}

/// <summary>
/// Result of culture seeding stage.
/// </summary>
public record CultureSeedResult
{
    public required int CultureCount { get; init; }
    public required int SettlementCount { get; init; }
    public required int LanguageCount { get; init; }
}
