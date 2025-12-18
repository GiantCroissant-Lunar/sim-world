using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Species.Abstractions;
using BiologySpecies = SimWorld.Species.Abstractions.Species;
using SimWorld.Abstractions.Ecs;
using SimWorld.Spatial.Abstractions;

namespace SimWorld.Species.Ecs.Systems;

/// <summary>
/// ECS system responsible for species simulation including population dynamics,
/// speciation, and extinction event emission.
/// </summary>
public class SpeciesSystem : SimWorld.Species.Abstractions.ISpeciesSystem
{
    private readonly ISpeciesRepository _speciesRepository;
    private readonly ISpeciesPopulationView _populationView;
    private readonly IEventStore _eventStore;
    private readonly IRegionRepository _regionRepository;

    private long _lastSpeciesUpdateTick;
    private const long SpeciesUpdateInterval = 1000; // Update every 1000 ticks (biological timescale)

    public SpeciesSystem(
        ISpeciesRepository speciesRepository,
        ISpeciesPopulationView populationView,
        IEventStore eventStore,
        IRegionRepository regionRepository)
    {
        _speciesRepository = speciesRepository ?? throw new ArgumentNullException(nameof(speciesRepository));
        _populationView = populationView ?? throw new ArgumentNullException(nameof(populationView));
        _eventStore = eventStore ?? throw new ArgumentNullException(nameof(eventStore));
        _regionRepository = regionRepository ?? throw new ArgumentNullException(nameof(regionRepository));
    }

    public async Task UpdateAsync(World world, float deltaTime)
    {
        if (world is null) throw new ArgumentNullException(nameof(world));

        // Only update species at configured intervals (biological timescale)
        if (world.CurrentTick - _lastSpeciesUpdateTick < SpeciesUpdateInterval)
        {
            return;
        }

        // 1. Update population dynamics
        await UpdatePopulationDynamics(world);

        // 2. Detect and emit speciation events
        await DetectSpeciationEvents(world);

        // 3. Detect extinction events
        await DetectExtinctionEvents(world);

        _lastSpeciesUpdateTick = world.CurrentTick;
    }

    private async Task UpdatePopulationDynamics(World world)
    {
        var species = await _speciesRepository.GetByWorldAsync(world.Id);

        foreach (var sp in species)
        {
            // Get current populations across regions
            // Population growth/decline would be calculated here
            // based on habitat suitability, food availability, predation, etc.

            // Placeholder - real implementation needs population tracking
        }
    }

    private async Task DetectSpeciationEvents(World world)
    {
        var species = await _speciesRepository.GetByWorldAsync(world.Id);

        foreach (var sp in species)
        {
            // Check for geographic isolation leading to speciation
            // In a full implementation:
            // 1. Track population isolation over time
            // 2. When isolation exceeds threshold, emit Speciation event
            // 3. Create new species record

            // Placeholder for speciation detection
        }
    }

    private async Task DetectExtinctionEvents(World world)
    {
        var species = await _speciesRepository.GetByWorldAsync(world.Id);

        foreach (var sp in species)
        {
            // Check for extinction conditions
            // In a full implementation:
            // 1. Query total population across all regions
            // 2. If population = 0, emit Extinction event
            // 3. Update species record

            // Placeholder - would check population counts
            await Task.CompletedTask;
        }
    }

    private async Task EmitSpeciationEvent(
        World world,
        BiologySpecies parentSpecies,
        string newSpeciesId,
        string isolatingRegionId)
    {
        var payload = JsonDocument.Parse(JsonSerializer.Serialize(new
        {
            parentSpeciesId = parentSpecies.Id,
            newSpeciesId,
            isolatingRegion = isolatingRegionId,
            speciationType = "Allopatric",
            divergenceTime = world.CurrentTick
        }));

        var speciationEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = world.Id,
            SchemaVersion = 1,
            Tick = world.CurrentTick,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = "Speciation",
            DomainLayer = "Species",
            EntityType = "Species",
            EntityId = newSpeciesId,
            Payload = payload,
            PreviousHash = null,
            Hash = string.Empty,
            Description = $"New species {newSpeciesId} diverged from {parentSpecies.Id}",
            SignificanceScore = 8
        };

        await _eventStore.AppendEvent(speciationEvent);
    }

    private async Task EmitExtinctionEvent(World world, BiologySpecies species)
    {
        var payload = JsonDocument.Parse(JsonSerializer.Serialize(new
        {
            speciesId = species.Id,
            primordialName = species.PrimordialName,
            extinctionTick = world.CurrentTick,
            cause = "Unknown" // Would be determined by causality tracking
        }));

        var extinctionEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = world.Id,
            SchemaVersion = 1,
            Tick = world.CurrentTick,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = "Extinction",
            DomainLayer = "Species",
            EntityType = "Species",
            EntityId = species.Id,
            Payload = payload,
            PreviousHash = null,
            Hash = string.Empty,
            Description = $"Species {species.PrimordialName} ({species.Id}) became extinct",
            SignificanceScore = 9
        };

        await _eventStore.AppendEvent(extinctionEvent);
    }

    private async Task EmitBottleneckEvent(
        World world,
        BiologySpecies species,
        string regionId,
        double populationReduction)
    {
        var payload = JsonDocument.Parse(JsonSerializer.Serialize(new
        {
            speciesId = species.Id,
            regionId,
            populationReduction,
            survivingPopulation = 0 // Would be calculated
        }));

        var bottleneckEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = world.Id,
            SchemaVersion = 1,
            Tick = world.CurrentTick,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = "Bottleneck",
            DomainLayer = "Species",
            EntityType = "Species",
            EntityId = species.Id,
            Payload = payload,
            PreviousHash = null,
            Hash = string.Empty,
            Description = $"Species {species.PrimordialName} experienced {populationReduction:P0} population reduction",
            SignificanceScore = 7
        };

        await _eventStore.AppendEvent(bottleneckEvent);
    }
}
