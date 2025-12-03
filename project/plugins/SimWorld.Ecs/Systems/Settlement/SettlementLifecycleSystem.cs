using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Settlement;
using SimWorld.Time;
using SettlementModel = SimWorld.Abstractions.Settlement.Settlement;

namespace SimWorld.Ecs.Systems.Settlement;

/// <summary>
/// System for handling settlement lifecycle events.
/// Manages SettlementFounded, SettlementDestroyed, and SettlementRebuilt events.
/// </summary>
public sealed class SettlementLifecycleSystem : BaseSystem
{
    private readonly ISettlementRepository _settlementRepository;
    private readonly string _worldId;

    public SettlementLifecycleSystem(
        SimulationWorld world,
        IEventStore eventStore,
        ICanonicalClock clock,
        ISettlementRepository settlementRepository,
        string worldId)
        : base(world, eventStore, clock)
    {
        _settlementRepository = settlementRepository ?? throw new ArgumentNullException(nameof(settlementRepository));
        _worldId = worldId ?? throw new ArgumentNullException(nameof(worldId));
    }

    public override Task UpdateAsync(CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    /// <summary>
    /// Found a new settlement at the specified location.
    /// </summary>
    /// <param name="settlementName">Name for the new settlement.</param>
    /// <param name="settlementType">Type of settlement being founded.</param>
    /// <param name="regionId">Region where settlement is located.</param>
    /// <param name="dominantCultureId">ID of dominant culture.</param>
    /// <param name="latitude">Latitude coordinate.</param>
    /// <param name="longitude">Longitude coordinate.</param>
    /// <param name="elevation">Elevation in meters.</param>
    /// <param name="foundingCause">Reason for founding.</param>
    /// <param name="initialPopulation">Optional initial population.</param>
    /// <param name="controllingStateId">Optional controlling state ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The newly founded settlement.</returns>
    public async Task<SettlementModel> FoundSettlementAsync(
        string settlementName,
        SettlementType settlementType,
        string regionId,
        string dominantCultureId,
        double latitude,
        double longitude,
        double elevation,
        string foundingCause,
        long? initialPopulation = null,
        string? controllingStateId = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(settlementName)) throw new ArgumentException("Settlement name required.", nameof(settlementName));
        if (string.IsNullOrWhiteSpace(regionId)) throw new ArgumentException("Region ID required.", nameof(regionId));
        if (string.IsNullOrWhiteSpace(dominantCultureId)) throw new ArgumentException("Dominant culture ID required.", nameof(dominantCultureId));
        if (string.IsNullOrWhiteSpace(foundingCause)) throw new ArgumentException("Founding cause required.", nameof(foundingCause));

        // Generate settlement ID
        var settlementId = $"settlement_{Guid.NewGuid():N}";

        // Calculate initial values based on settlement type
        var population = initialPopulation ?? GetDefaultPopulation(settlementType);
        var carryingCapacity = GetDefaultCarryingCapacity(settlementType);
        var growthRate = GetDefaultGrowthRate(settlementType);
        var prosperity = GetDefaultProsperity(settlementType);

        var newSettlement = new SettlementModel
        {
            Id = settlementId,
            Name = settlementName,
            Type = settlementType,
            RegionId = regionId,
            DominantCultureId = dominantCultureId,
            ControllingStateId = controllingStateId,
            Population = population,
            Latitude = latitude,
            Longitude = longitude,
            Elevation = elevation,
            FoundedTick = Clock.CurrentTick.Value,
            IsCapital = false, // Can be set later
            CarryingCapacity = carryingCapacity,
            GrowthRate = growthRate,
            Prosperity = prosperity,
            PopulationHistory = new[]
            {
                new PopulationHistoryEntry
                {
                    Tick = Clock.CurrentTick.Value,
                    Population = population,
                    Reason = "Founding"
                }
            }
        };

        var createdSettlement = await _settlementRepository.CreateAsync(newSettlement, cancellationToken)
            .ConfigureAwait(false);

        await EmitSettlementFoundedEventAsync(
            createdSettlement,
            foundingCause,
            cancellationToken).ConfigureAwait(false);

        return createdSettlement;
    }

    /// <summary>
    /// Destroy an existing settlement.
    /// </summary>
    /// <param name="settlementId">The settlement to destroy.</param>
    /// <param name="destructionCause">Reason for destruction.</param>
    /// <param name="destroyingStateId">Optional ID of state responsible for destruction.</param>
    /// <param name="finalPopulation">Optional final population at time of destruction.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The destroyed settlement with end tick set.</returns>
    public async Task<SettlementModel> DestroySettlementAsync(
        string settlementId,
        string destructionCause,
        string? destroyingStateId = null,
        long? finalPopulation = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(settlementId)) throw new ArgumentException("Settlement ID required.", nameof(settlementId));
        if (string.IsNullOrWhiteSpace(destructionCause)) throw new ArgumentException("Destruction cause required.", nameof(destructionCause));

        var settlement = await _settlementRepository.GetAsync(settlementId, cancellationToken)
            .ConfigureAwait(false);

        if (settlement is null)
        {
            throw new InvalidOperationException($"Settlement '{settlementId}' not found.");
        }

        if (settlement.EndTick.HasValue)
        {
            throw new InvalidOperationException($"Settlement '{settlementId}' is already destroyed.");
        }

        var destroyedSettlement = settlement with
        {
            EndTick = Clock.CurrentTick.Value,
            Population = finalPopulation ?? settlement.Population,
            Prosperity = 0.0 // Prosperity drops to 0 on destruction
        };

        await _settlementRepository.UpdateAsync(destroyedSettlement, cancellationToken)
            .ConfigureAwait(false);

        await EmitSettlementDestroyedEventAsync(
            destroyedSettlement,
            destructionCause,
            destroyingStateId,
            cancellationToken).ConfigureAwait(false);

        return destroyedSettlement;
    }

    /// <summary>
    /// Rebuild a previously destroyed settlement.
    /// </summary>
    /// <param name="originalSettlementId">ID of the original settlement.</param>
    /// <param name="newSettlementName">Name for the rebuilt settlement.</param>
    /// <param name="rebuildingCause">Reason for rebuilding.</param>
    /// <param name="rebuildingCultureId">ID of culture doing the rebuilding.</param>
    /// <param name="rebuildingStateId">Optional ID of state doing the rebuilding.</param>
    /// <param name="initialPopulation">Optional initial population for rebuilt settlement.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The newly rebuilt settlement.</returns>
    public async Task<SettlementModel> RebuildSettlementAsync(
        string originalSettlementId,
        string newSettlementName,
        string rebuildingCause,
        string rebuildingCultureId,
        string? rebuildingStateId = null,
        long? initialPopulation = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(originalSettlementId)) throw new ArgumentException("Original settlement ID required.", nameof(originalSettlementId));
        if (string.IsNullOrWhiteSpace(newSettlementName)) throw new ArgumentException("New settlement name required.", nameof(newSettlementName));
        if (string.IsNullOrWhiteSpace(rebuildingCause)) throw new ArgumentException("Rebuilding cause required.", nameof(rebuildingCause));
        if (string.IsNullOrWhiteSpace(rebuildingCultureId)) throw new ArgumentException("Rebuilding culture ID required.", nameof(rebuildingCultureId));

        var originalSettlement = await _settlementRepository.GetAsync(originalSettlementId, cancellationToken)
            .ConfigureAwait(false);

        if (originalSettlement is null)
        {
            throw new InvalidOperationException($"Original settlement '{originalSettlementId}' not found.");
        }

        if (!originalSettlement.EndTick.HasValue)
        {
            throw new InvalidOperationException($"Original settlement '{originalSettlementId}' is not destroyed and cannot be rebuilt.");
        }

        // Generate new settlement ID for rebuilt settlement
        var newSettlementId = $"settlement_{Guid.NewGuid():N}";

        var population = initialPopulation ?? GetDefaultPopulation(originalSettlement.Type) / 2; // Start smaller when rebuilding

        var rebuiltSettlement = new SettlementModel
        {
            Id = newSettlementId,
            Name = newSettlementName,
            Type = originalSettlement.Type,
            RegionId = originalSettlement.RegionId,
            DominantCultureId = rebuildingCultureId,
            ControllingStateId = rebuildingStateId,
            Population = population,
            Latitude = originalSettlement.Latitude,
            Longitude = originalSettlement.Longitude,
            Elevation = originalSettlement.Elevation,
            FoundedTick = Clock.CurrentTick.Value,
            IsCapital = false, // Rebuilt settlements are not capitals unless explicitly set
            CarryingCapacity = originalSettlement.CarryingCapacity,
            GrowthRate = originalSettlement.GrowthRate,
            Prosperity = GetDefaultProsperity(originalSettlement.Type) * 0.7, // Lower prosperity when rebuilding
            PopulationHistory = new[]
            {
                new PopulationHistoryEntry
                {
                    Tick = Clock.CurrentTick.Value,
                    Population = population,
                    Reason = "Rebuilding"
                }
            }
        };

        var createdSettlement = await _settlementRepository.CreateAsync(rebuiltSettlement, cancellationToken)
            .ConfigureAwait(false);

        await EmitSettlementRebuiltEventAsync(
            createdSettlement,
            originalSettlementId,
            rebuildingCause,
            cancellationToken).ConfigureAwait(false);

        return createdSettlement;
    }

    /// <summary>
    /// Upgrade a settlement to a higher type (e.g., Village to Town).
    /// </summary>
    /// <param name="settlementId">The settlement to upgrade.</param>
    /// <param name="newType">The new settlement type.</param>
    /// <param name="upgradeReason">Reason for upgrade.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The upgraded settlement.</returns>
    public async Task<SettlementModel> UpgradeSettlementAsync(
        string settlementId,
        SettlementType newType,
        string upgradeReason,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(settlementId)) throw new ArgumentException("Settlement ID required.", nameof(settlementId));
        if (string.IsNullOrWhiteSpace(upgradeReason)) throw new ArgumentException("Upgrade reason required.", nameof(upgradeReason));

        var settlement = await _settlementRepository.GetAsync(settlementId, cancellationToken)
            .ConfigureAwait(false);

        if (settlement is null)
        {
            throw new InvalidOperationException($"Settlement '{settlementId}' not found.");
        }

        if (settlement.EndTick.HasValue)
        {
            throw new InvalidOperationException($"Settlement '{settlementId}' is destroyed and cannot be upgraded.");
        }

        // Validate upgrade is to higher level
        if (!IsValidUpgrade(settlement.Type, newType))
        {
            throw new ArgumentException($"Cannot upgrade from {settlement.Type} to {newType}. Invalid upgrade path.");
        }

        var upgradedSettlement = settlement with
        {
            Type = newType,
            CarryingCapacity = GetDefaultCarryingCapacity(newType),
            GrowthRate = GetDefaultGrowthRate(newType),
            Prosperity = Math.Min(1.0, settlement.Prosperity + 0.1) // Upgrade improves prosperity
        };

        await _settlementRepository.UpdateAsync(upgradedSettlement, cancellationToken)
            .ConfigureAwait(false);

        return upgradedSettlement;
    }

    /// <summary>
    /// Set a settlement as a capital of its controlling state.
    /// </summary>
    /// <param name="settlementId">The settlement to make capital.</param>
    /// <param name="stateId">The state this settlement becomes capital of.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated settlement.</returns>
    public async Task<SettlementModel> SetAsCapitalAsync(
        string settlementId,
        string stateId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(settlementId)) throw new ArgumentException("Settlement ID required.", nameof(settlementId));
        if (string.IsNullOrWhiteSpace(stateId)) throw new ArgumentException("State ID required.", nameof(stateId));

        var settlement = await _settlementRepository.GetAsync(settlementId, cancellationToken)
            .ConfigureAwait(false);

        if (settlement is null)
        {
            throw new InvalidOperationException($"Settlement '{settlementId}' not found.");
        }

        if (settlement.EndTick.HasValue)
        {
            throw new InvalidOperationException($"Settlement '{settlementId}' is destroyed and cannot be a capital.");
        }

        var capitalSettlement = settlement with
        {
            IsCapital = true,
            ControllingStateId = stateId,
            Prosperity = Math.Min(1.0, settlement.Prosperity + 0.2) // Capital status improves prosperity
        };

        await _settlementRepository.UpdateAsync(capitalSettlement, cancellationToken)
            .ConfigureAwait(false);

        return capitalSettlement;
    }

    private static long GetDefaultPopulation(SettlementType type)
    {
        return type switch
        {
            SettlementType.Village => 500,
            SettlementType.Town => 5000,
            SettlementType.City => 50000,
            SettlementType.Metropolis => 500000,
            SettlementType.Fort => 200,
            SettlementType.Temple => 1000,
            SettlementType.TradingPost => 300,
            SettlementType.Farm => 100,
            SettlementType.Mine => 400,
            SettlementType.Port => 2000,
            _ => 500
        };
    }

    private static long GetDefaultCarryingCapacity(SettlementType type)
    {
        return type switch
        {
            SettlementType.Village => 2000,
            SettlementType.Town => 20000,
            SettlementType.City => 200000,
            SettlementType.Metropolis => 2000000,
            SettlementType.Fort => 1000,
            SettlementType.Temple => 5000,
            SettlementType.TradingPost => 1500,
            SettlementType.Farm => 500,
            SettlementType.Mine => 2000,
            SettlementType.Port => 10000,
            _ => 2000
        };
    }

    private static double GetDefaultGrowthRate(SettlementType type)
    {
        return type switch
        {
            SettlementType.Village => 0.02,
            SettlementType.Town => 0.015,
            SettlementType.City => 0.01,
            SettlementType.Metropolis => 0.005,
            SettlementType.Fort => 0.01,
            SettlementType.Temple => 0.015,
            SettlementType.TradingPost => 0.025,
            SettlementType.Farm => 0.03,
            SettlementType.Mine => 0.02,
            SettlementType.Port => 0.02,
            _ => 0.02
        };
    }

    private static double GetDefaultProsperity(SettlementType type)
    {
        return type switch
        {
            SettlementType.Village => 0.4,
            SettlementType.Town => 0.6,
            SettlementType.City => 0.8,
            SettlementType.Metropolis => 0.9,
            SettlementType.Fort => 0.3,
            SettlementType.Temple => 0.7,
            SettlementType.TradingPost => 0.6,
            SettlementType.Farm => 0.3,
            SettlementType.Mine => 0.4,
            SettlementType.Port => 0.7,
            _ => 0.5
        };
    }

    private static bool IsValidUpgrade(SettlementType from, SettlementType to)
    {
        return (from, to) switch
        {
            (SettlementType.Village, SettlementType.Town) => true,
            (SettlementType.Town, SettlementType.City) => true,
            (SettlementType.City, SettlementType.Metropolis) => true,
            (SettlementType.Farm, SettlementType.Village) => true,
            (SettlementType.TradingPost, SettlementType.Town) => true,
            (SettlementType.Fort, SettlementType.Town) => true,
            (SettlementType.Mine, SettlementType.Village) => true,
            (SettlementType.Port, SettlementType.City) => true,
            _ => false
        };
    }

    private async Task EmitSettlementFoundedEventAsync(
        SettlementModel settlement,
        string foundingCause,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        var payload = new
        {
            settlementType = settlement.Type.ToString(),
            regionId = settlement.RegionId,
            dominantCultureId = settlement.DominantCultureId,
            latitude = settlement.Latitude,
            longitude = settlement.Longitude,
            elevation = settlement.Elevation,
            foundingCause = foundingCause,
            initialPopulation = settlement.Population,
            carryingCapacity = settlement.CarryingCapacity,
            controllingStateId = settlement.ControllingStateId
        };

        var payloadDoc = JsonSerializer.SerializeToDocument(payload);

        var worldEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = _worldId,
            SchemaVersion = 1,
            Tick = Clock.CurrentTick.Value,
            RecordedAt = now,
            EventType = "SettlementFounded",
            DomainLayer = "Settlement",
            EntityType = "Settlement",
            EntityId = settlement.Id,
            Payload = payloadDoc,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = $"Settlement '{settlement.Name}' ({settlement.Type}) founded due to {foundingCause}.",
            SignificanceScore = CalculateSettlementFoundedSignificance(settlement, foundingCause)
        };

        await EventStore.AppendEvent(worldEvent, cancellationToken).ConfigureAwait(false);
    }

    private async Task EmitSettlementDestroyedEventAsync(
        SettlementModel settlement,
        string destructionCause,
        string? destroyingStateId,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        var payload = new
        {
            destructionCause = destructionCause,
            destroyingStateId = destroyingStateId,
            finalPopulation = settlement.Population,
            settlementAgeTicks = Clock.CurrentTick.Value - settlement.FoundedTick,
            wasCapital = settlement.IsCapital
        };

        var payloadDoc = JsonSerializer.SerializeToDocument(payload);

        var worldEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = _worldId,
            SchemaVersion = 1,
            Tick = Clock.CurrentTick.Value,
            RecordedAt = now,
            EventType = "SettlementDestroyed",
            DomainLayer = "Settlement",
            EntityType = "Settlement",
            EntityId = settlement.Id,
            Payload = payloadDoc,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = $"Settlement '{settlement.Name}' destroyed due to {destructionCause}.",
            SignificanceScore = CalculateSettlementDestroyedSignificance(settlement, destructionCause)
        };

        await EventStore.AppendEvent(worldEvent, cancellationToken).ConfigureAwait(false);
    }

    private async Task EmitSettlementRebuiltEventAsync(
        SettlementModel settlement,
        string originalSettlementId,
        string rebuildingCause,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        var payload = new
        {
            originalSettlementId = originalSettlementId,
            rebuildingCause = rebuildingCause,
            newSettlementType = settlement.Type.ToString(),
            initialPopulation = settlement.Population,
            rebuildingCultureId = settlement.DominantCultureId,
            controllingStateId = settlement.ControllingStateId
        };

        var payloadDoc = JsonSerializer.SerializeToDocument(payload);

        var worldEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = _worldId,
            SchemaVersion = 1,
            Tick = Clock.CurrentTick.Value,
            RecordedAt = now,
            EventType = "SettlementRebuilt",
            DomainLayer = "Settlement",
            EntityType = "Settlement",
            EntityId = settlement.Id,
            Payload = payloadDoc,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = $"Settlement '{settlement.Name}' rebuilt due to {rebuildingCause}.",
            SignificanceScore = CalculateSettlementRebuiltSignificance(settlement, rebuildingCause)
        };

        await EventStore.AppendEvent(worldEvent, cancellationToken).ConfigureAwait(false);
    }

    private static int CalculateSettlementFoundedSignificance(SettlementModel settlement, string foundingCause)
    {
        var causeSignificance = foundingCause.ToLowerInvariant() switch
        {
            "colonization" => 6,
            "religiousmission" => 5,
            "militaryoutpost" => 4,
            "tradingpost" => 3,
            "agriculturalsettlement" => 2,
            "miningoperation" => 3,
            "refugeecamp" => 7,
            "rebellionbase" => 8,
            "strategiclocation" => 5,
            "resourcesdiscovery" => 4,
            _ => 4
        };

        var typeSignificance = settlement.Type switch
        {
            SettlementType.Metropolis => 8,
            SettlementType.City => 6,
            SettlementType.Town => 4,
            SettlementType.Village => 2,
            SettlementType.Fort => 5,
            SettlementType.Temple => 5,
            SettlementType.TradingPost => 3,
            SettlementType.Port => 5,
            _ => 2
        };

        var populationSignificance = settlement.Population switch
        {
            > 100000 => 3,
            > 10000 => 2,
            > 1000 => 1,
            _ => 0
        };

        return Math.Min(10, causeSignificance + typeSignificance + populationSignificance);
    }

    private static int CalculateSettlementDestroyedSignificance(SettlementModel settlement, string destructionCause)
    {
        var causeSignificance = destructionCause.ToLowerInvariant() switch
        {
            "war" or "conquest" => 8,
            "naturaldisaster" => 7,
            "famine" => 9,
            "plague" => 9,
            "earthquake" => 8,
            "volcaniceruption" => 8,
            "flood" => 7,
            "fire" => 6,
            "abandonment" => 4,
            "economiccollapse" => 5,
            "rebellion" => 6,
            _ => 6
        };

        var typeSignificance = settlement.Type switch
        {
            SettlementType.Metropolis => 9,
            SettlementType.City => 7,
            SettlementType.Town => 5,
            SettlementType.Village => 3,
            SettlementType.Fort => 6,
            SettlementType.Temple => 6,
            SettlementType.TradingPost => 4,
            SettlementType.Port => 6,
            _ => 3
        };

        var capitalSignificance = settlement.IsCapital ? 3 : 0;

        var populationSignificance = settlement.Population switch
        {
            > 100000 => 3,
            > 10000 => 2,
            > 1000 => 1,
            _ => 0
        };

        return Math.Min(10, causeSignificance + typeSignificance + capitalSignificance + populationSignificance);
    }

    private static int CalculateSettlementRebuiltSignificance(SettlementModel settlement, string rebuildingCause)
    {
        var causeSignificance = rebuildingCause.ToLowerInvariant() switch
        {
            "recolonization" => 6,
            "religiousrevival" => 5,
            "militaryreoccupation" => 4,
            "economicrecovery" => 5,
            "refugereturn" => 7,
            "peacesettlement" => 6,
            "reconstructioneffort" => 5,
            "culturalrenaissance" => 6,
            _ => 5
        };

        var typeSignificance = settlement.Type switch
        {
            SettlementType.Metropolis => 7,
            SettlementType.City => 5,
            SettlementType.Town => 3,
            SettlementType.Village => 2,
            SettlementType.Fort => 4,
            SettlementType.Temple => 4,
            SettlementType.TradingPost => 3,
            SettlementType.Port => 4,
            _ => 2
        };

        var populationSignificance = settlement.Population switch
        {
            > 10000 => 2,
            > 1000 => 1,
            _ => 0
        };

        return Math.Min(10, causeSignificance + typeSignificance + populationSignificance);
    }
}
