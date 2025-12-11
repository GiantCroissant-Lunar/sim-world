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
/// System for handling population dynamics in settlements.
/// Manages PopulationGrowth and PopulationDecline events.
/// </summary>
public sealed class PopulationDynamicsSystem : BaseSystem
{
    private readonly ISettlementRepository _settlementRepository;
    private readonly string _worldId;

    public PopulationDynamicsSystem(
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
    /// Process population growth for a settlement.
    /// </summary>
    /// <param name="settlementId">The settlement experiencing growth.</param>
    /// <param name="growthAmount">Number of people added to population.</param>
    /// <param name="growthCause">Reason for population growth.</param>
    /// <param name="migrationIn">Optional number of immigrants.</param>
    /// <param name="births">Optional number of births.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated settlement with new population.</returns>
    public async Task<SettlementModel> ProcessPopulationGrowthAsync(
        string settlementId,
        long growthAmount,
        string growthCause,
        long? migrationIn = null,
        long? births = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(settlementId)) throw new ArgumentException("Settlement ID required.", nameof(settlementId));
        if (string.IsNullOrWhiteSpace(growthCause)) throw new ArgumentException("Growth cause required.", nameof(growthCause));
        if (growthAmount <= 0) throw new ArgumentException("Growth amount must be positive.", nameof(growthAmount));

        var settlement = await _settlementRepository.GetAsync(settlementId, cancellationToken)
            .ConfigureAwait(false);

        if (settlement is null)
        {
            throw new InvalidOperationException($"Settlement '{settlementId}' not found.");
        }

        if (settlement.EndTick.HasValue)
        {
            throw new InvalidOperationException($"Settlement '{settlementId}' is destroyed and cannot experience population growth.");
        }

        var newPopulation = settlement.Population + growthAmount;
        var prosperityChange = CalculateProsperityChange(settlement, newPopulation, true);

        // Update population history
        var newHistoryEntry = new PopulationHistoryEntry
        {
            Tick = Clock.CurrentTick.Value,
            Population = newPopulation,
            Reason = growthCause
        };

        var updatedHistory = settlement.PopulationHistory.Append(newHistoryEntry).ToList().AsReadOnly();

        var updatedSettlement = settlement with
        {
            Population = newPopulation,
            Prosperity = Math.Max(0.0, Math.Min(1.0, settlement.Prosperity + prosperityChange)),
            PopulationHistory = updatedHistory
        };

        await _settlementRepository.UpdateAsync(updatedSettlement, cancellationToken)
            .ConfigureAwait(false);

        await EmitPopulationGrowthEventAsync(
            updatedSettlement,
            growthAmount,
            growthCause,
            migrationIn,
            births,
            prosperityChange,
            cancellationToken).ConfigureAwait(false);

        return updatedSettlement;
    }

    /// <summary>
    /// Process population decline for a settlement.
    /// </summary>
    /// <param name="settlementId">The settlement experiencing decline.</param>
    /// <param name="declineAmount">Number of people lost from population.</param>
    /// <param name="declineCause">Reason for population decline.</param>
    /// <param name="migrationOut">Optional number of emigrants.</param>
    /// <param name="deaths">Optional number of deaths.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated settlement with new population.</returns>
    public async Task<SettlementModel> ProcessPopulationDeclineAsync(
        string settlementId,
        long declineAmount,
        string declineCause,
        long? migrationOut = null,
        long? deaths = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(settlementId)) throw new ArgumentException("Settlement ID required.", nameof(settlementId));
        if (string.IsNullOrWhiteSpace(declineCause)) throw new ArgumentException("Decline cause required.", nameof(declineCause));
        if (declineAmount <= 0) throw new ArgumentException("Decline amount must be positive.", nameof(declineAmount));

        var settlement = await _settlementRepository.GetAsync(settlementId, cancellationToken)
            .ConfigureAwait(false);

        if (settlement is null)
        {
            throw new InvalidOperationException($"Settlement '{settlementId}' not found.");
        }

        if (settlement.EndTick.HasValue)
        {
            throw new InvalidOperationException($"Settlement '{settlementId}' is destroyed and cannot experience population decline.");
        }

        var newPopulation = Math.Max(0, settlement.Population - declineAmount);
        var prosperityChange = CalculateProsperityChange(settlement, newPopulation, false);

        // Update population history
        var newHistoryEntry = new PopulationHistoryEntry
        {
            Tick = Clock.CurrentTick.Value,
            Population = newPopulation,
            Reason = declineCause
        };

        var updatedHistory = settlement.PopulationHistory.Append(newHistoryEntry).ToList().AsReadOnly();

        var updatedSettlement = settlement with
        {
            Population = newPopulation,
            Prosperity = Math.Max(0.0, Math.Min(1.0, settlement.Prosperity + prosperityChange)),
            PopulationHistory = updatedHistory
        };

        await _settlementRepository.UpdateAsync(updatedSettlement, cancellationToken)
            .ConfigureAwait(false);

        await EmitPopulationDeclineEventAsync(
            updatedSettlement,
            declineAmount,
            declineCause,
            migrationOut,
            deaths,
            prosperityChange,
            cancellationToken).ConfigureAwait(false);

        return updatedSettlement;
    }

    /// <summary>
    /// Process natural population growth based on settlement's growth rate.
    /// </summary>
    /// <param name="settlementId">The settlement to process.</param>
    /// <param name="ticksElapsed">Number of ticks elapsed since last processing.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated settlement with natural growth applied.</returns>
    public async Task<SettlementModel> ProcessNaturalGrowthAsync(
        string settlementId,
        long ticksElapsed,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(settlementId)) throw new ArgumentException("Settlement ID required.", nameof(settlementId));
        if (ticksElapsed <= 0) throw new ArgumentException("Ticks elapsed must be positive.", nameof(ticksElapsed));

        var settlement = await _settlementRepository.GetAsync(settlementId, cancellationToken)
            .ConfigureAwait(false);

        if (settlement is null)
        {
            throw new InvalidOperationException($"Settlement '{settlementId}' not found.");
        }

        if (settlement.EndTick.HasValue)
        {
            throw new InvalidOperationException($"Settlement '{settlementId}' is destroyed and cannot experience natural growth.");
        }

        // Calculate natural growth based on growth rate and carrying capacity
        var growthRate = settlement.GrowthRate;
        var currentPopulation = settlement.Population;
        var carryingCapacity = settlement.CarryingCapacity;

        // Logistic growth model with carrying capacity constraints
        var growthFactor = 1.0 - (currentPopulation / (double)carryingCapacity);
        var effectiveGrowthRate = growthRate * Math.Max(0.1, growthFactor); // Minimum 10% of base rate

        var growthAmount = (long)(currentPopulation * effectiveGrowthRate * (ticksElapsed / 365.0)); // Assuming yearly rate

        if (growthAmount > 0)
        {
            return await ProcessPopulationGrowthAsync(
                settlementId,
                growthAmount,
                "Natural growth",
                null,
                growthAmount,
                cancellationToken).ConfigureAwait(false);
        }
        else if (growthAmount < 0)
        {
            return await ProcessPopulationDeclineAsync(
                settlementId,
                -growthAmount,
                "Natural decline",
                -growthAmount,
                null,
                cancellationToken).ConfigureAwait(false);
        }

        return settlement; // No change
    }

    /// <summary>
    /// Calculate population pressure for a settlement based on crowding and resources.
    /// </summary>
    /// <param name="settlementId">The settlement to analyze.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Population pressure score (0.0 to 1.0, higher = more pressure).</returns>
    public async Task<double> CalculatePopulationPressureAsync(
        string settlementId,
        CancellationToken cancellationToken = default)
    {
        var settlement = await _settlementRepository.GetAsync(settlementId, cancellationToken)
            .ConfigureAwait(false);

        if (settlement is null)
        {
            return 0.0;
        }

        // Calculate pressure based on population vs carrying capacity
        var crowdingPressure = settlement.Population / (double)settlement.CarryingCapacity;

        // Adjust based on settlement type (some types handle crowding better)
        var typeModifier = settlement.Type switch
        {
            SettlementType.Metropolis => 0.8, // Cities handle crowding better
            SettlementType.City => 0.9,
            SettlementType.Town => 1.0,
            SettlementType.Village => 1.2, // Villages more sensitive to crowding
            SettlementType.Fort => 0.7, // Forts designed for high density
            SettlementType.Port => 0.8, // Ports handle high population
            _ => 1.0
        };

        var adjustedPressure = crowdingPressure * typeModifier;

        return Math.Max(0.0, Math.Min(1.0, adjustedPressure));
    }

    /// <summary>
    /// Calculate migration likelihood from a settlement based on push factors.
    /// </summary>
    /// <param name="settlementId">The settlement to analyze.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Migration likelihood score (0.0 to 1.0).</returns>
    public async Task<double> CalculateMigrationLikelihoodAsync(
        string settlementId,
        CancellationToken cancellationToken = default)
    {
        var settlement = await _settlementRepository.GetAsync(settlementId, cancellationToken)
            .ConfigureAwait(false);

        if (settlement is null)
        {
            return 0.0;
        }

        var likelihood = 0.0;

        // Population pressure increases migration likelihood
        var populationPressure = await CalculatePopulationPressureAsync(settlementId, cancellationToken)
            .ConfigureAwait(false);
        likelihood += populationPressure * 0.4;

        // Low prosperity increases migration likelihood
        likelihood += (1.0 - settlement.Prosperity) * 0.3;

        // Settlement type factors
        var typeFactor = settlement.Type switch
        {
            SettlementType.Village => 0.2, // Villages less likely to migrate
            SettlementType.Town => 0.3,
            SettlementType.City => 0.4,
            SettlementType.Metropolis => 0.5, // Cities have more migration
            SettlementType.Fort => 0.1, // Forts have controlled migration
            SettlementType.TradingPost => 0.6, // Trading posts high migration
            _ => 0.3
        };
        likelihood += typeFactor;

        return Math.Max(0.0, Math.Min(1.0, likelihood));
    }

    /// <summary>
    /// Get population growth trend for a settlement over recent history.
    /// </summary>
    /// <param name="settlementId">The settlement to analyze.</param>
    /// <param name="lookbackTicks">Number of ticks to look back.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Growth trend (positive = growing, negative = declining).</returns>
    public async Task<double> GetPopulationTrendAsync(
        string settlementId,
        long lookbackTicks = 1000,
        CancellationToken cancellationToken = default)
    {
        var settlement = await _settlementRepository.GetAsync(settlementId, cancellationToken)
            .ConfigureAwait(false);

        if (settlement is null || settlement.PopulationHistory.Count < 2)
        {
            return 0.0;
        }

        var currentTick = Clock.CurrentTick.Value;
        var recentHistory = settlement.PopulationHistory
            .Where(entry => currentTick - entry.Tick <= lookbackTicks)
            .OrderBy(entry => entry.Tick)
            .ToList();

        if (recentHistory.Count < 2)
        {
            return 0.0;
        }

        var firstEntry = recentHistory.First();
        var lastEntry = recentHistory.Last();
        var populationChange = lastEntry.Population - firstEntry.Population;
        var timeSpan = lastEntry.Tick - firstEntry.Tick;

        if (timeSpan == 0)
        {
            return 0.0;
        }

        // Return average population change per tick
        return populationChange / (double)timeSpan;
    }

    private static double CalculateProsperityChange(SettlementModel settlement, long newPopulation, bool isGrowth)
    {
        var populationRatio = newPopulation / (double)settlement.CarryingCapacity;
        var optimalRatio = 0.7; // Optimal population is 70% of carrying capacity

        if (isGrowth)
        {
            // Growth improves prosperity if moving toward optimal, decreases if overcrowding
            if (populationRatio <= optimalRatio)
            {
                return 0.02; // Growth improves prosperity when not overcrowded
            }
            else
            {
                return -0.01; // Growth hurts prosperity when overcrowded
            }
        }
        else
        {
            // Decline hurts prosperity if moving away from optimal, helps if overcrowded
            if (populationRatio >= optimalRatio)
            {
                return 0.01; // Decline helps prosperity when overcrowded
            }
            else
            {
                return -0.02; // Decline hurts prosperity when underpopulated
            }
        }
    }

    private async Task EmitPopulationGrowthEventAsync(
        SettlementModel settlement,
        long growthAmount,
        string growthCause,
        long? migrationIn,
        long? births,
        double prosperityChange,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        var payload = new
        {
            previousPopulation = settlement.Population - growthAmount,
            newPopulation = settlement.Population,
            growthAmount = growthAmount,
            growthCause = growthCause,
            migrationIn = migrationIn,
            births = births,
            prosperityChange = prosperityChange,
            newProsperity = settlement.Prosperity,
            carryingCapacity = settlement.CarryingCapacity,
            populationRatio = settlement.Population / (double)settlement.CarryingCapacity
        };

        var payloadDoc = JsonSerializer.SerializeToDocument(payload);

        var worldEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = _worldId,
            SchemaVersion = 1,
            Tick = Clock.CurrentTick.Value,
            RecordedAt = now,
            EventType = "PopulationGrowth",
            DomainLayer = "Settlement",
            EntityType = "Settlement",
            EntityId = settlement.Id,
            Payload = payloadDoc,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = $"Settlement '{settlement.Name}' population grew by {growthAmount} due to {growthCause}.",
            SignificanceScore = CalculatePopulationGrowthSignificance(settlement, growthAmount, growthCause)
        };

        await EventStore.AppendEvent(worldEvent, cancellationToken).ConfigureAwait(false);
    }

    private async Task EmitPopulationDeclineEventAsync(
        SettlementModel settlement,
        long declineAmount,
        string declineCause,
        long? migrationOut,
        long? deaths,
        double prosperityChange,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        var payload = new
        {
            previousPopulation = settlement.Population + declineAmount,
            newPopulation = settlement.Population,
            declineAmount = declineAmount,
            declineCause = declineCause,
            migrationOut = migrationOut,
            deaths = deaths,
            prosperityChange = prosperityChange,
            newProsperity = settlement.Prosperity,
            carryingCapacity = settlement.CarryingCapacity,
            populationRatio = settlement.Population / (double)settlement.CarryingCapacity
        };

        var payloadDoc = JsonSerializer.SerializeToDocument(payload);

        var worldEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = _worldId,
            SchemaVersion = 1,
            Tick = Clock.CurrentTick.Value,
            RecordedAt = now,
            EventType = "PopulationDecline",
            DomainLayer = "Settlement",
            EntityType = "Settlement",
            EntityId = settlement.Id,
            Payload = payloadDoc,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = $"Settlement '{settlement.Name}' population declined by {declineAmount} due to {declineCause}.",
            SignificanceScore = CalculatePopulationDeclineSignificance(settlement, declineAmount, declineCause)
        };

        await EventStore.AppendEvent(worldEvent, cancellationToken).ConfigureAwait(false);
    }

    private static int CalculatePopulationGrowthSignificance(SettlementModel settlement, long growthAmount, string growthCause)
    {
        var causeSignificance = growthCause.ToLowerInvariant() switch
        {
            "naturalgrowth" => 2,
            "migration" => 4,
            "refugees" => 6,
            "economicopportunity" => 3,
            "colonization" => 5,
            "religiouspilgrimage" => 4,
            "miningboom" => 5,
            "tradeexpansion" => 4,
            "militaryrecruitment" => 3,
            "infrastructureproject" => 3,
            _ => 3
        };

        var amountSignificance = growthAmount switch
        {
            > 10000 => 4,
            > 5000 => 3,
            > 1000 => 2,
            > 500 => 1,
            _ => 0
        };

        var settlementSignificance = settlement.Type switch
        {
            SettlementType.Metropolis => 3,
            SettlementType.City => 2,
            SettlementType.Town => 1,
            SettlementType.Village => 0,
            _ => 1
        };

        return Math.Min(10, causeSignificance + amountSignificance + settlementSignificance);
    }

    private static int CalculatePopulationDeclineSignificance(SettlementModel settlement, long declineAmount, string declineCause)
    {
        var causeSignificance = declineCause.ToLowerInvariant() switch
        {
            "naturaldecline" => 2,
            "emigration" => 3,
            "famine" => 8,
            "plague" => 9,
            "war" => 8,
            "massacre" => 10,
            "economiccollapse" => 7,
            "naturaldisaster" => 8,
            "forcedrelocation" => 6,
            "resourceexhaustion" => 6,
            "climatechange" => 7,
            _ => 5
        };

        var amountSignificance = declineAmount switch
        {
            > 10000 => 4,
            > 5000 => 3,
            > 1000 => 2,
            > 500 => 1,
            _ => 0
        };

        var settlementSignificance = settlement.Type switch
        {
            SettlementType.Metropolis => 3,
            SettlementType.City => 2,
            SettlementType.Town => 1,
            SettlementType.Village => 1,
            SettlementType.Fort => 2,
            _ => 1
        };

        var capitalSignificance = settlement.IsCapital ? 2 : 0;

        return Math.Min(10, causeSignificance + amountSignificance + settlementSignificance + capitalSignificance);
    }
}
