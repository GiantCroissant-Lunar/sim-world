using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Species.Abstractions;
using SimWorld.Abstractions.Events;
using SimWorld.Abstractions.Primordial;
using SimWorld.Abstractions.Space;
using SimWorld.Time.Primitives;
using SimWorld.WorldCreation;
using System.Text.Json;

using PrimordialSpeciesType = SimWorld.Abstractions.Primordial.SpeciesType;

namespace SimWorld.Core.Services.WorldCreation;

/// <summary>
/// Seeds initial species (called after geological phase completes).
/// </summary>
public class SpeciesSeeder
{
    private readonly WorldGenerationService _worldGenerationService;
    private readonly ISpeciesRepository _speciesRepository;
    private readonly IRegionRepository _regionRepository;
    private readonly IEventStore _events;
    private readonly IPrimordialNameGenerator _nameGenerator;

    public SpeciesSeeder(
        WorldGenerationService worldGenerationService,
        ISpeciesRepository speciesRepository,
        IRegionRepository regionRepository,
        IEventStore events,
        IPrimordialNameGenerator nameGenerator)
    {
        _worldGenerationService = worldGenerationService;
        _speciesRepository = speciesRepository;
        _regionRepository = regionRepository;
        _events = events;
        _nameGenerator = nameGenerator;
    }

    public async Task<SpeciesSeedResult> SeedInitialSpeciesAsync(
        string worldId,
        WorldCreationConfig config,
        CancellationToken ct)
    {
        var rng = new Random((int)config.Seed + 3000);
        var tick = 3; // After physical bootstrap
        var speciesCreated = 0;

        // Get all regions for habitat distribution
        var regions = await _regionRepository.GetByWorldIdAsync(worldId, ct);

        // Generate initial species based on world type and scale
        var speciesRequests = GenerateInitialSpeciesRequests(worldId, config, regions, rng);
        var emergenceTick = new CanonicalTick(tick);

        // Generate and persist species
        foreach (var request in speciesRequests)
        {
            var species = await _worldGenerationService.GenerateSpeciesAsync(
                worldId,
                request,
                emergenceTick,
                ct);

            await _speciesRepository.CreateAsync(species, ct);
            speciesCreated++;

            // Emit Speciation event using current WorldEvent schema
            var payload = new
            {
                parentSpeciesId = (string?)null,
                childSpeciesId = species.Id,
                mechanism = "Genesis",
                primordialName = species.PrimordialName,
                isIntelligent = species.IsIntelligent,
                initialPopulation = 0,
                habitats = species.PreferredHabitats
            };

            using var payloadJson = JsonSerializer.SerializeToDocument(payload);

            var worldEvent = new WorldEvent
            {
                Id = Guid.NewGuid().ToString("N"),
                WorldId = worldId,
                SchemaVersion = 1,
                Tick = tick,
                RecordedAt = DateTimeOffset.UtcNow,
                EventType = "Speciation",
                DomainLayer = "Species",
                EntityType = "Species",
                EntityId = species.Id,
                Payload = payloadJson,
                PreviousHash = null,
                Hash = string.Empty,
                CausalEventId = null,
                CausalChainId = null,
                Description = "Initial species seeded during world creation",
                SignificanceScore = 6
            };

            await _events.AppendEvent(worldEvent, ct).ConfigureAwait(false);

            tick++; // Increment tick for each species event
        }

        return new SpeciesSeedResult
        {
            SpeciesCount = speciesCreated,
            IntelligentSpeciesCount = speciesRequests.Count(r => r.IsIntelligent),
            AquaticSpeciesCount = speciesRequests.Count(r => r.IsAquatic),
            FlyingSpeciesCount = speciesRequests.Count(r => r.CanFly)
        };
    }

    private List<SpeciesGenerationRequest> GenerateInitialSpeciesRequests(
        string worldId,
        WorldCreationConfig config,
        List<Region> regions,
        Random rng)
    {
        var requests = new List<SpeciesGenerationRequest>();
        var speciesIdCounter = 0;

        // Base species count based on world scale
        int baseSpeciesCount = config.Scale.WorldExtent.Area.Value switch
        {
            < 1000000 => 50,    // Small world
            < 10000000 => 150,  // Medium world
            _ => 300            // Large world
        };

        // Generate diverse species across different habitats
        for (int i = 0; i < baseSpeciesCount; i++)
        {
            var speciesType = (PrimordialSpeciesType)rng.Next(Enum.GetValues<PrimordialSpeciesType>().Length);
            var isIntelligent = rng.NextDouble() < 0.05; // 5% chance of intelligent species
            var canFly = rng.NextDouble() < 0.15; // 15% chance of flying
            var isAquatic = rng.NextDouble() < 0.20; // 20% chance of aquatic

            // Determine habitat preferences based on species type
            var habitats = DetermineHabitatPreferences(speciesType, isAquatic, canFly, regions, rng);

            var characteristics = new SpeciesCharacteristics
            {
                AverageHeight = GetRandomHeight(speciesType, rng),
                AverageWeight = GetRandomWeight(speciesType, rng),
                AverageLifespan = new CanonicalTick(rng.Next(100, 10000)),
                IsWarmBlooded = rng.NextDouble() > 0.5,
                Reproduction = (ReproductionMethod)rng.Next(Enum.GetValues<ReproductionMethod>().Length),
                Diet = (DietType)rng.Next(Enum.GetValues<DietType>().Length)
            };

            var behavior = new SpeciesBehavior
            {
                SocialStructure = (SocialStructure)rng.Next(Enum.GetValues<SocialStructure>().Length),
                IsTerritorial = rng.NextDouble() > 0.7,
                IsMigratory = rng.NextDouble() > 0.8,
                IsNocturnal = rng.NextDouble() > 0.6,
                Intelligence = isIntelligent
                    ? (IntelligenceLevel)rng.Next(3, Enum.GetValues<IntelligenceLevel>().Length) // Skip Plant and Animal
                    : IntelligenceLevel.Animal
            };

            requests.Add(new SpeciesGenerationRequest(
                Id: $"species_{worldId}_{speciesIdCounter++}",
                Type: speciesType,
                Characteristics: characteristics,
                Behavior: behavior,
                PreferredHabitats: habitats,
                IsIntelligent: isIntelligent,
                CanFly: canFly,
                IsAquatic: isAquatic));
        }

        return requests;
    }

    private List<string> DetermineHabitatPreferences(
        PrimordialSpeciesType speciesType,
        bool isAquatic,
        bool canFly,
        List<Region> regions,
        Random rng)
    {
        var habitats = new List<string>();

        // Add habitat types based on species characteristics
        if (isAquatic)
        {
            habitats.Add("ocean");
            habitats.Add("river");
            habitats.Add("lake");
        }

        if (canFly)
        {
            habitats.Add("sky");
            habitats.Add("mountain");
            habitats.Add("forest");
        }

        // Add terrain-based habitats
        var terrainTypes = regions.Select(r => r.Type.ToString()).Distinct();
        foreach (var terrain in terrainTypes.Take(3)) // Limit to 3 main habitats
        {
            if (!habitats.Contains(terrain))
            {
                habitats.Add(terrain);
            }
        }

        // Ensure at least one habitat
        if (habitats.Count == 0)
        {
            habitats.Add("forest");
        }

        return habitats;
    }

    private double GetRandomHeight(PrimordialSpeciesType speciesType, Random rng)
    {
        // Height in canonical units
        return speciesType switch
        {
            PrimordialSpeciesType.Mammal => rng.NextDouble() * 5.0 + 0.5,
            PrimordialSpeciesType.Reptile => rng.NextDouble() * 3.0 + 0.2,
            PrimordialSpeciesType.Bird => rng.NextDouble() * 2.0 + 0.1,
            PrimordialSpeciesType.Fish => rng.NextDouble() * 1.5 + 0.05,
            PrimordialSpeciesType.Insect => rng.NextDouble() * 0.5 + 0.01,
            PrimordialSpeciesType.Plant => rng.NextDouble() * 10.0 + 0.1,
            _ => rng.NextDouble() * 3.0 + 0.3
        };
    }

    private double GetRandomWeight(PrimordialSpeciesType speciesType, Random rng)
    {
        // Weight in canonical units
        return speciesType switch
        {
            PrimordialSpeciesType.Mammal => rng.NextDouble() * 500.0 + 10.0,
            PrimordialSpeciesType.Reptile => rng.NextDouble() * 300.0 + 5.0,
            PrimordialSpeciesType.Bird => rng.NextDouble() * 50.0 + 0.5,
            PrimordialSpeciesType.Fish => rng.NextDouble() * 20.0 + 0.1,
            PrimordialSpeciesType.Insect => rng.NextDouble() * 1.0 + 0.001,
            PrimordialSpeciesType.Plant => rng.NextDouble() * 100.0 + 0.1,
            _ => rng.NextDouble() * 200.0 + 5.0
        };
    }
}

/// <summary>
/// Result of species seeding stage.
/// </summary>
public record SpeciesSeedResult
{
    public required int SpeciesCount { get; init; }
    public required int IntelligentSpeciesCount { get; init; }
    public required int AquaticSpeciesCount { get; init; }
    public required int FlyingSpeciesCount { get; init; }
}
