using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Culture.Abstractions;
using CultureModel = SimWorld.Culture.Abstractions.Culture;
using SimWorld.Abstractions.Events;
using SimWorld.Language.Abstractions;
using SimWorld.Settlement;
using SettlementAggregate = SimWorld.Settlement.Settlement;
using SimWorld.Spatial.Abstractions;
using Plate.TimeDete.Time.Primitives;
using SimWorld.WorldCreation;
using SimWorld.Language.Primordial;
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

    public CultureSeeder(
        ICultureRepository cultureRepository,
        ISettlementRepository settlementRepository,
        ILanguageRepository languageRepository,
        IRegionRepository regionRepository,
        IEventStore events)
    {
        _cultureRepository = cultureRepository;
        _settlementRepository = settlementRepository;
        _languageRepository = languageRepository;
        _regionRepository = regionRepository;
        _events = events;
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
        var regions = await _regionRepository.GetByWorldIdAsync(worldId, ct);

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

            // Emit CultureFounded event using current WorldEvent schema
            var culturePayload = new
            {
                cultureId = culture.Id,
                cultureName = culture.Name,
                primaryRegionId = culture.PrimaryRegionId,
                languageId = culture.LanguageId,
                parentCultureId = culture.ParentCultureId,
                foundedTick = culture.FoundedTick
            };

            using var culturePayloadJson = JsonSerializer.SerializeToDocument(culturePayload);

            var cultureEvent = new WorldEvent
            {
                Id = Guid.NewGuid().ToString("N"),
                WorldId = worldId,
                SchemaVersion = 1,
                Tick = tick,
                RecordedAt = DateTimeOffset.UtcNow,
                EventType = "CultureFounded",
                DomainLayer = "Culture",
                EntityType = "Culture",
                EntityId = culture.Id,
                Payload = culturePayloadJson,
                PreviousHash = null,
                Hash = string.Empty,
                CausalEventId = null,
                CausalChainId = null,
                Description = "Initial culture seeded during world creation",
                SignificanceScore = 6
            };

            await _events.AppendEvent(cultureEvent, ct).ConfigureAwait(false);

            // Create initial settlement for this culture
            var settlement = await CreateInitialSettlement(worldId, culture, regions, rng, tick);
            await _settlementRepository.CreateAsync(settlement, ct);
            settlementsCreated++;

            // Emit SettlementFounded event using current WorldEvent schema
            var settlementPayload = new
            {
                settlementId = settlement.Id,
                name = settlement.Name,
                regionId = settlement.RegionId,
                founderCultureId = culture.Id,
                initialPopulation = settlement.Population
            };

            using var settlementPayloadJson = JsonSerializer.SerializeToDocument(settlementPayload);

            var settlementEvent = new WorldEvent
            {
                Id = Guid.NewGuid().ToString("N"),
                WorldId = worldId,
                SchemaVersion = 1,
                Tick = tick + 1,
                RecordedAt = DateTimeOffset.UtcNow,
                EventType = "SettlementFounded",
                DomainLayer = "Settlement",
                EntityType = "Settlement",
                EntityId = settlement.Id,
                Payload = settlementPayloadJson,
                PreviousHash = null,
                Hash = string.Empty,
                CausalEventId = null,
                CausalChainId = null,
                Description = "Initial settlement founded during world creation",
                SignificanceScore = 6
            };

            await _events.AppendEvent(settlementEvent, ct).ConfigureAwait(false);

            tick += 2; // Increment tick for next culture
        }

        return new CultureSeedResult
        {
            CultureCount = culturesCreated,
            SettlementCount = settlementsCreated,
            LanguageCount = culturesCreated // Each culture gets its own derived language
        };
    }

    private async Task<CultureModel> CreateInitialCulture(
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

        // Create the culture (simple placeholder naming for now)
        return new CultureModel
        {
            Id = $"culture_{worldId}_{Guid.NewGuid():N}",
            Name = $"Culture_{primaryRegion.Id.Value}",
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

    private async Task<SettlementAggregate> CreateInitialSettlement(
        string worldId,
        CultureModel culture,
        List<Region> regions,
        Random rng,
        long foundedTick)
    {
        // Find the primary region for this culture
        var primaryRegion = regions.First(r => r.Id.Value == culture.PrimaryRegionId);

        // Simple placeholder settlement name for now
        var settlementName = $"Settlement_{primaryRegion.Id.Value}";

        var population = rng.Next(100, 1000); // Initial population

        // Create the settlement
        return new SettlementAggregate
        {
            Id = $"settlement_{worldId}_{Guid.NewGuid():N}",
            Name = settlementName,
            Type = ClassifySettlementType(population),
            RegionId = primaryRegion.Id.Value,
            DominantCultureId = culture.Id,
            Population = population,
            Latitude = primaryRegion.Site.Y,
            Longitude = primaryRegion.Site.X,
            Elevation = 0.0,
            FoundedTick = foundedTick,
            IsCapital = true,
            CarryingCapacity = population * 2,
            GrowthRate = 0.02,
            Prosperity = 0.5 + rng.NextDouble() * 0.3,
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
                Name = $"Trait_{category}",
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

    private static SimWorld.Settlement.SettlementType ClassifySettlementType(long population)
    {
        return population switch
        {
            >= 100_000 => SimWorld.Settlement.SettlementType.Metropolis,
            >= 10_000 => SimWorld.Settlement.SettlementType.City,
            >= 1_000 => SimWorld.Settlement.SettlementType.Town,
            _ => SimWorld.Settlement.SettlementType.Village
        };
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
