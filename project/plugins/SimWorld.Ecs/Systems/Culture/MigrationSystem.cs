using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Culture.Abstractions;
using SimWorld.Abstractions.Settlement;
using SimWorld.Settlement;
using CultureModel = SimWorld.Culture.Abstractions.Culture;
using SimWorld.Time;

namespace SimWorld.Ecs.Systems.Culture;

/// <summary>
/// System for handling cultural migrations.
/// Manages MigrationStart and MigrationEnd events for population movements.
/// </summary>
public sealed class MigrationSystem : BaseSystem
{
    private readonly ICultureRepository _cultureRepository;
    private readonly ISettlementRepository _settlementRepository;
    private readonly string _worldId;

    public MigrationSystem(
        SimulationWorld world,
        IEventStore eventStore,
        ICanonicalClock clock,
        ICultureRepository cultureRepository,
        ISettlementRepository settlementRepository,
        string worldId)
        : base(world, eventStore, clock)
    {
        _cultureRepository = cultureRepository ?? throw new ArgumentNullException(nameof(cultureRepository));
        _settlementRepository = settlementRepository ?? throw new ArgumentNullException(nameof(settlementRepository));
        _worldId = worldId ?? throw new ArgumentNullException(nameof(worldId));
    }

    public override Task UpdateAsync(CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    /// <summary>
    /// Starts a migration for a culture from one region to another.
    /// </summary>
    /// <param name="cultureId">The migrating culture.</param>
    /// <param name="fromRegion">The region being departed.</param>
    /// <param name="targetRegion">The destination region.</param>
    /// <param name="cause">Reason for migration (e.g., "Drought", "War", "Overpopulation").</param>
    /// <param name="migratingPopulation">Optional number of people migrating.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Migration tracking information.</returns>
    public async Task<MigrationInfo> StartMigrationAsync(
        string cultureId,
        string fromRegion,
        string targetRegion,
        string cause,
        int? migratingPopulation = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(cultureId)) throw new ArgumentException("Culture ID required.", nameof(cultureId));
        if (string.IsNullOrWhiteSpace(fromRegion)) throw new ArgumentException("From region required.", nameof(fromRegion));
        if (string.IsNullOrWhiteSpace(targetRegion)) throw new ArgumentException("Target region required.", nameof(targetRegion));
        if (string.IsNullOrWhiteSpace(cause)) throw new ArgumentException("Cause required.", nameof(cause));

        var culture = await _cultureRepository.GetAsync(cultureId, cancellationToken)
            .ConfigureAwait(false);

        if (culture is null)
        {
            throw new InvalidOperationException($"Culture '{cultureId}' not found.");
        }

        // Generate migration ID
        var migrationId = $"migration_{Guid.NewGuid():N}";

        var migrationInfo = new MigrationInfo
        {
            Id = migrationId,
            CultureId = cultureId,
            FromRegion = fromRegion,
            TargetRegion = targetRegion,
            Cause = cause,
            StartTick = Clock.CurrentTick.Value,
            MigratingPopulation = migratingPopulation,
            Status = MigrationStatus.InProgress
        };

        // Update culture's present regions to include target
        var updatedRegions = new List<string>(culture.PresentRegionIds);
        if (!updatedRegions.Contains(targetRegion))
        {
            updatedRegions.Add(targetRegion);
        }

        var updatedCulture = culture with { PresentRegionIds = updatedRegions };
        await _cultureRepository.UpdateAsync(updatedCulture, cancellationToken)
            .ConfigureAwait(false);

        await EmitMigrationStartEventAsync(
            cultureId,
            fromRegion,
            targetRegion,
            cause,
            migratingPopulation,
            migrationId,
            cancellationToken).ConfigureAwait(false);

        return migrationInfo;
    }

    /// <summary>
    /// Completes a migration that was previously started.
    /// </summary>
    /// <param name="migrationId">The migration to complete.</param>
    /// <param name="success">Whether the migration was successful.</param>
    /// <param name="finalPopulation">Final population that arrived (if successful).</param>
    /// <param name="failureReason">Reason for failure (if unsuccessful).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The completed migration information.</returns>
    public async Task<MigrationInfo> CompleteMigrationAsync(
        string migrationId,
        bool success,
        int? finalPopulation = null,
        string? failureReason = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(migrationId)) throw new ArgumentException("Migration ID required.", nameof(migrationId));

        // In a real implementation, we'd track active migrations
        // For now, create a basic completion info
        var migrationInfo = new MigrationInfo
        {
            Id = migrationId,
            EndTick = Clock.CurrentTick.Value,
            Status = success ? MigrationStatus.Completed : MigrationStatus.Failed,
            FinalPopulation = finalPopulation,
            FailureReason = failureReason
        };

        var cultureId = migrationInfo.CultureId; // This would come from tracking
        if (!string.IsNullOrEmpty(cultureId) &&
            !string.IsNullOrEmpty(migrationInfo.FromRegion) &&
            !string.IsNullOrEmpty(migrationInfo.TargetRegion))
        {
            await EmitMigrationEndEventAsync(
                cultureId,
                migrationInfo.FromRegion,
                migrationInfo.TargetRegion,
                success,
                finalPopulation,
                failureReason,
                migrationId,
                cancellationToken).ConfigureAwait(false);
        }

        return migrationInfo;
    }

    /// <summary>
    /// Gets active migrations for a culture.
    /// </summary>
    /// <param name="cultureId">The culture to query.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Collection of active migrations.</returns>
    public Task<IReadOnlyList<MigrationInfo>> GetActiveMigrationsAsync(
        string cultureId,
        CancellationToken cancellationToken = default)
    {
        // In a real implementation, this would query a migration tracking store
        // For now, return empty as we don't persist migration state
        return Task.FromResult<IReadOnlyList<MigrationInfo>>(Array.Empty<MigrationInfo>());
    }

    /// <summary>
    /// Calculates migration pressure for a culture based on environmental and social factors.
    /// </summary>
    /// <param name="cultureId">The culture to analyze.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Migration pressure score (0.0 to 1.0).</returns>
    public async Task<double> CalculateMigrationPressureAsync(
        string cultureId,
        CancellationToken cancellationToken = default)
    {
        var culture = await _cultureRepository.GetAsync(cultureId, cancellationToken)
            .ConfigureAwait(false);

        if (culture is null)
        {
            return 0.0;
        }

        var pressure = 0.0;

        // Environmental factors (would come from climate/geology systems)
        // For now, use basic heuristics
        if (culture.Values.TryGetValue("Stability", out var stability))
        {
            pressure += (1.0 - stability) * 0.3;
        }

        // Overcrowding pressure (based on settlements)
        var settlements = await _settlementRepository.GetByCultureAsync(cultureId, cancellationToken)
            .ConfigureAwait(false);

        var totalPopulation = settlements.Sum(s => s.Population);
        var carryingCapacity = settlements.Sum(s => s.CarryingCapacity);

        if (totalPopulation > carryingCapacity * 0.9)
        {
            pressure += 0.2;
        }

        // Social factors
        if (culture.Values.TryGetValue("Tradition", out var tradition) && tradition < 0.3)
        {
            pressure += 0.1; // Low tradition increases migration likelihood
        }

        return Math.Min(1.0, pressure);
    }

    private async Task EmitMigrationStartEventAsync(
        string cultureId,
        string fromRegion,
        string targetRegion,
        string cause,
        int? migratingPopulation,
        string migrationId,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        var payload = new
        {
            fromRegion = fromRegion,
            targetRegion = targetRegion,
            cause = cause,
            migratingPopulation = migratingPopulation,
            migrationId = migrationId
        };

        var payloadDoc = JsonSerializer.SerializeToDocument(payload);

        var worldEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = _worldId,
            SchemaVersion = 1,
            Tick = Clock.CurrentTick.Value,
            RecordedAt = now,
            EventType = "MigrationStart",
            DomainLayer = "Culture",
            EntityType = "Culture",
            EntityId = cultureId,
            Payload = payloadDoc,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = $"Culture '{cultureId}' started migrating from {fromRegion} to {targetRegion} due to {cause}.",
            SignificanceScore = CalculateMigrationSignificance(cause, migratingPopulation)
        };

        await EventStore.AppendEvent(worldEvent, cancellationToken).ConfigureAwait(false);
    }

    private async Task EmitMigrationEndEventAsync(
        string cultureId,
        string fromRegion,
        string targetRegion,
        bool success,
        int? finalPopulation,
        string? failureReason,
        string migrationId,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        var payload = new
        {
            fromRegion = fromRegion,
            targetRegion = targetRegion,
            success = success,
            finalPopulation = finalPopulation,
            failureReason = failureReason,
            migrationId = migrationId
        };

        var payloadDoc = JsonSerializer.SerializeToDocument(payload);

        var worldEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = _worldId,
            SchemaVersion = 1,
            Tick = Clock.CurrentTick.Value,
            RecordedAt = now,
            EventType = "MigrationEnd",
            DomainLayer = "Culture",
            EntityType = "Culture",
            EntityId = cultureId,
            Payload = payloadDoc,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = success
                ? $"Culture '{cultureId}' completed migration from {fromRegion} to {targetRegion}."
                : $"Culture '{cultureId}' migration from {fromRegion} to {targetRegion} failed: {failureReason}",
            SignificanceScore = CalculateMigrationEndSignificance(success, finalPopulation)
        };

        await EventStore.AppendEvent(worldEvent, cancellationToken).ConfigureAwait(false);
    }

    private static int CalculateMigrationSignificance(string cause, int? population)
    {
        var causeSignificance = cause.ToLowerInvariant() switch
        {
            "drought" or "famine" => 8,
            "war" or "invasion" => 9,
            "overpopulation" => 5,
            "economiccollapse" => 7,
            "religiouspersecution" => 6,
            "environmentaldisaster" => 8,
            "volcaniceruption" => 9,
            "climatechange" => 7,
            _ => 4
        };

        var populationSignificance = population switch
        {
            > 10000 => 3,
            > 5000 => 2,
            > 1000 => 1,
            _ => 0
        };

        return Math.Min(10, causeSignificance + populationSignificance);
    }

    private static int CalculateMigrationEndSignificance(bool success, int? population)
    {
        var baseSignificance = success ? 3 : 6; // Failures are more significant

        var populationSignificance = population switch
        {
            > 5000 => 2,
            > 1000 => 1,
            _ => 0
        };

        return Math.Min(10, baseSignificance + populationSignificance);
    }
}

/// <summary>
/// Information about a cultural migration.
/// </summary>
public sealed record MigrationInfo
{
    public required string Id { get; init; }
    public string? CultureId { get; init; }
    public string? FromRegion { get; init; }
    public string? TargetRegion { get; init; }
    public string? Cause { get; init; }
    public long? StartTick { get; init; }
    public long? EndTick { get; init; }
    public MigrationStatus Status { get; init; }
    public int? MigratingPopulation { get; init; }
    public int? FinalPopulation { get; init; }
    public string? FailureReason { get; init; }
}

/// <summary>
/// Status of a migration.
/// </summary>
public enum MigrationStatus
{
    InProgress,
    Completed,
    Failed
}
