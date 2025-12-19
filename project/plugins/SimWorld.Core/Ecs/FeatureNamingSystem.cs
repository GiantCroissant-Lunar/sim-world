using SimWorld.Spatial.Abstractions;
using Plate.TimeDete.Time.Primitives;
using SimWorld.Time;
using SimWorld.Ecs;
using SimWorld.Eventsourcing;

namespace SimWorld.Core.Ecs;

/// <summary>
/// ECS system for cultural naming of terrain features and species.
/// Manages the process of cultures giving names to entities that already have primordial names.
/// </summary>
public class FeatureNamingSystem : BaseSystem
{
    private readonly IEventStore _eventStore;
    private readonly CanonicalTick _currentTick;

    public FeatureNamingSystem(IEventStore eventStore, CanonicalTick currentTick)
    {
        _eventStore = eventStore;
        _currentTick = currentTick;
    }

    /// <summary>
    /// Update method called by ECS framework.
    /// Processes cultural naming requests and emits FeatureNamed events.
    /// </summary>
    /// <param name="world">The simulation world.</param>
    /// <param name="delta">Time delta since last update.</param>
    public override void Update(SimulationWorld world, float delta)
    {
        // Process cultural naming requests from entities
        ProcessCulturalNamingRequests(world);

        base.Update(world, delta);
    }

    /// <summary>
    /// Process pending cultural naming requests from entities.
    /// </summary>
    /// <param name="world">The simulation world.</param>
    private void ProcessCulturalNamingRequests(SimulationWorld world)
    {
        // Query entities that want cultural naming
        var namingRequests = world.Query<NamingRequestComponent>();

        foreach (var request in namingRequests)
        {
            ProcessNamingRequest(world, request);
        }
    }

    /// <summary>
    /// Process a single cultural naming request.
    /// </summary>
    /// <param name="world">The simulation world.</param>
    /// <param name="request">The naming request component.</param>
    private void ProcessNamingRequest(SimulationWorld world, NamingRequestComponent request)
    {
        // Generate cultural name based on request parameters
        var culturalName = GenerateCulturalName(
            request.CultureId,
            request.EntityType,
            request.EntityId,
            request.Modifiers
        );

        // Add the cultural name to the entity's cultural names dictionary
        AddCulturalNameToEntity(world, request.EntityId, request.CultureId, culturalName);

        // Emit FeatureNamed event
        EmitFeatureNamedEvent(world, request, culturalName);
    }

    /// <summary>
    /// Generate a cultural name for an entity.
    /// </summary>
    /// <param name="cultureId">The culture giving the name.</param>
    /// <param name="entityType">Type of entity (terrain/species).</param>
    /// <param name="entityId">ID of the entity being named.</param>
    /// <param name="modifiers">Optional modifiers for name generation.</param>
    /// <returns>A culturally appropriate name.</returns>
    private string GenerateCulturalName(string cultureId, string entityType, string entityId, string[] modifiers)
    {
        // This would typically use a culture-specific name generator
        // For now, return a simple pattern-based name

        var culturePrefix = cultureId switch
        {
            "culture_elvish" => "Elvish",
            "culture_dwarven" => "Dwarven",
            "culture_human" => "Human",
            "culture_orc" => "Orcish",
            _ => "Unknown"
        };

        var entityDescriptor = entityType switch
        {
            "terrain" => "Land",
            "species" => "Creature",
            _ => "Entity"
        };

        // Simple cultural naming pattern: [Culture] [Descriptor] [Number]
        var randomNumber = new System.Random(entityId.GetHashCode()).Next(1, 999);

        return $"{culturePrefix} {entityDescriptor} {randomNumber}";
    }

    /// <summary>
    /// Add a cultural name to an entity's cultural names dictionary.
    /// </summary>
    /// <param name="world">The simulation world.</param>
    /// <param name="entityId">ID of the entity.</param>
    /// <param name="cultureId">The culture ID.</param>
    /// <param name="culturalName">The cultural name to add.</param>
    private void AddCulturalNameToEntity(SimulationWorld world, string entityId, string cultureId, string culturalName)
    {
        // Try to get the entity (could be terrain feature or species)
        var terrainEntity = world.GetEntity<TerrainFeature>(entityId);
        if (terrainEntity != null)
        {
            // Update terrain feature's cultural names
            var updatedCulturalNames = new Dictionary<string, string>(terrainEntity.CulturalNames)
            {
                [cultureId] = culturalName
            };

            // Remove the old component and add the updated one
            world.RemoveComponent<NamingRequestComponent>(entityId);
            var updatedTerrain = terrainEntity with { CulturalNames = updatedCulturalNames };
            world.UpdateEntity(updatedTerrain);
            return;
        }

        var speciesEntity = world.GetEntity<Species>(entityId);
        if (speciesEntity != null)
        {
            // Update species' cultural names
            var updatedCulturalNames = new Dictionary<string, string>(speciesEntity.CulturalNames)
            {
                [cultureId] = culturalName
            };

            // Remove the old component and add the updated one
            world.RemoveComponent<NamingRequestComponent>(entityId);
            var updatedSpecies = speciesEntity with { CulturalNames = updatedCulturalNames };
            world.UpdateEntity(updatedSpecies);
        }
    }

    /// <summary>
    /// Emit a FeatureNamed event to the event store.
    /// </summary>
    /// <param name="world">The simulation world.</param>
    /// <param name="request">The original naming request.</param>
    /// <param name="culturalName">The generated cultural name.</param>
    private void EmitFeatureNamedEvent(SimulationWorld world, NamingRequestComponent request, string culturalName)
    {
        var featureNamedEvent = new WorldEvent
        {
            Tick = _currentTick.Value,
            Type = "FeatureNamed",
            Data = new
            {
                CultureId = request.CultureId,
                EntityId = request.EntityId,
                EntityType = request.EntityType,
                CulturalName = culturalName,
                DerivedFrom = request.PrimordialName,
                LocalMeaning = request.LocalMeaning
            }
        };

        // Store the event
        _eventStore.StoreAsync(featureNamedEvent).GetAwaiterResult();
    }
}

/// <summary>
/// Component for entities that request cultural naming.
/// </summary>
public record NamingRequestComponent
{
    public string CultureId { get; init; }
    public string EntityType { get; init; }
    public string EntityId { get; init; }
    public string[] Modifiers { get; init; }
    public string PrimordialName { get; init; }
    public string LocalMeaning { get; init; }
}
