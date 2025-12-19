using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Events.Materialization;
using SimWorld.Events.Materialization.Models;
using SimWorld.Time;
using SimWorld.Infrastructure.Materialization.Snapshots;
using StorageEventStore = SimWorld.Storage.IEventStore;

namespace SimWorld.Infrastructure.Materialization;

public sealed class ConsistencyChecker
{
    private readonly StorageEventStore _eventStore;
    private readonly ISnapshotStore _snapshotStore;
    private readonly SnapshotService _snapshotService;
    private readonly IStateVerifier _stateVerifier;
    private readonly IWorldStateReconstructor _reconstructor;

    public ConsistencyChecker(
        StorageEventStore eventStore,
        ISnapshotStore snapshotStore,
        SnapshotService snapshotService,
        IStateVerifier stateVerifier,
        IWorldStateReconstructor reconstructor)
    {
        _eventStore = eventStore ?? throw new ArgumentNullException(nameof(eventStore));
        _snapshotStore = snapshotStore ?? throw new ArgumentNullException(nameof(snapshotStore));
        _snapshotService = snapshotService ?? throw new ArgumentNullException(nameof(snapshotService));
        _stateVerifier = stateVerifier ?? throw new ArgumentNullException(nameof(stateVerifier));
        _reconstructor = reconstructor ?? throw new ArgumentNullException(nameof(reconstructor));
    }

    public async Task<ConsistencyReport> CheckAsync(
        string worldId,
        CancellationToken cancellationToken = default)
    {
        if (worldId is null) throw new ArgumentNullException(nameof(worldId));

        cancellationToken.ThrowIfCancellationRequested();

        var report = new ConsistencyReport();

        var chainValid = await _eventStore
            .VerifyChainAsync(worldId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        if (!chainValid)
        {
            report.Errors.Add(new ConsistencyError(
                "EventChain.Invalid",
                $"Event hash chain verification failed for world '{worldId}'."));
        }

        var snapshots = await _snapshotStore
            .ListSnapshotsAsync(worldId, cancellationToken)
            .ConfigureAwait(false);

        foreach (var snapshot in snapshots)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var verification = await _snapshotService
                .VerifySnapshotAsync(snapshot, cancellationToken)
                .ConfigureAwait(false);

            if (!verification.IsValid)
            {
                foreach (var error in verification.Errors)
                {
                    report.Errors.Add(new ConsistencyError(
                        "Snapshot.HashMismatch",
                        $"Snapshot '{snapshot.Id}' at tick {snapshot.Tick.Value}: {error}"));
                }
            }
        }

        WorldSnapshot? latestSnapshot = null;
        if (snapshots.Count > 0)
        {
            latestSnapshot = snapshots[snapshots.Count - 1];
        }

        if (latestSnapshot is not null && latestSnapshot.CollectionHashes.Count > 0)
        {
            var replayResult = await _stateVerifier
                .VerifyReplayConsistencyAsync(
                    worldId,
                    latestSnapshot.Tick,
                    latestSnapshot.CollectionHashes,
                    cancellationToken)
                .ConfigureAwait(false);

            if (!replayResult.IsValid)
            {
                foreach (var error in replayResult.Errors)
                {
                    report.Errors.Add(new ConsistencyError(
                        "Replay.HashMismatch",
                        $"Replay verification against snapshot '{latestSnapshot.Id}' failed: {error}"));
                }
            }
        }

        await CheckSettlementRegionReferencesAsync(worldId, report, cancellationToken).ConfigureAwait(false);

        await CheckRegionHierarchyAsync(worldId, report, cancellationToken).ConfigureAwait(false);

        await CheckSettlementCultureAndLanguageReferencesAsync(worldId, report, cancellationToken).ConfigureAwait(false);

        await CheckCultureLanguageReferencesAsync(worldId, report, cancellationToken).ConfigureAwait(false);

        return report;
    }

    private async Task CheckRegionHierarchyAsync(
        string worldId,
        ConsistencyReport report,
        CancellationToken cancellationToken)
    {
        if (worldId is null) throw new ArgumentNullException(nameof(worldId));

        cancellationToken.ThrowIfCancellationRequested();

        var latestEvent = await _eventStore
            .GetLatestEventAsync(worldId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        if (latestEvent is null)
        {
            return;
        }

        var targetTick = CanonicalTick.FromLong(latestEvent.Tick);

        var reconstructed = await _reconstructor
            .ReconstructAtTickAsync(
                worldId,
                targetTick,
                options: new ReconstructionOptions { Persist = false, VerifyHashes = false },
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        var state = reconstructed.State;

        var regions = new Dictionary<string, (string? ParentId, int? Level)>(StringComparer.Ordinal);

        await foreach (var region in state.QueryAsync<object>("regions", filter: null, cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (region is null)
            {
                continue;
            }

            var id = GetRegionId(region);
            if (string.IsNullOrEmpty(id))
            {
                continue;
            }

            var parentId = GetRegionParentId(region);
            var level = GetRegionLevel(region);

            regions[id] = (parentId, level);
        }

        foreach (var pair in regions)
        {
            var id = pair.Key;
            var (parentId, level) = pair.Value;

            if (string.IsNullOrWhiteSpace(parentId))
            {
                continue;
            }

            if (!regions.TryGetValue(parentId, out var parentInfo))
            {
                report.Errors.Add(new ConsistencyError(
                    "RegionHierarchy.MissingParent",
                    $"Region '{id}' references missing parent region '{parentId}' in world '{worldId}'."));
                continue;
            }

            var parentLevel = parentInfo.Level;
            if (level.HasValue && parentLevel.HasValue && parentLevel.Value >= level.Value)
            {
                report.Errors.Add(new ConsistencyError(
                    "RegionHierarchy.InvalidLevel",
                    $"Region '{id}' has level {level.Value} which is not greater than parent '{parentId}' level {parentLevel.Value} in world '{worldId}'."));
            }
        }

        var visited = new HashSet<string>(StringComparer.Ordinal);
        var stack = new HashSet<string>(StringComparer.Ordinal);
        var reportedCycleNodes = new HashSet<string>(StringComparer.Ordinal);

        foreach (var id in regions.Keys)
        {
            if (!visited.Contains(id))
            {
                Visit(id);
            }
        }

        void Visit(string id)
        {
            if (!regions.TryGetValue(id, out var info))
            {
                return;
            }

            if (!stack.Add(id))
            {
                if (reportedCycleNodes.Add(id))
                {
                    report.Errors.Add(new ConsistencyError(
                        "RegionHierarchy.Cycle",
                        $"Cycle detected in region hierarchy involving region '{id}' in world '{worldId}'."));
                }

                return;
            }

            visited.Add(id);

            var parentId = info.ParentId;
            if (!string.IsNullOrWhiteSpace(parentId) && regions.ContainsKey(parentId))
            {
                if (!visited.Contains(parentId))
                {
                    Visit(parentId);
                }
                else if (stack.Contains(parentId) && reportedCycleNodes.Add(parentId))
                {
                    report.Errors.Add(new ConsistencyError(
                        "RegionHierarchy.Cycle",
                        $"Cycle detected in region hierarchy involving region '{parentId}' in world '{worldId}'."));
                }
            }

            stack.Remove(id);
        }
    }

    private async Task CheckSettlementCultureAndLanguageReferencesAsync(
        string worldId,
        ConsistencyReport report,
        CancellationToken cancellationToken)
    {
        if (worldId is null) throw new ArgumentNullException(nameof(worldId));

        cancellationToken.ThrowIfCancellationRequested();

        var latestEvent = await _eventStore
            .GetLatestEventAsync(worldId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        if (latestEvent is null)
        {
            return;
        }

        var targetTick = CanonicalTick.FromLong(latestEvent.Tick);

        var reconstructed = await _reconstructor
            .ReconstructAtTickAsync(
                worldId,
                targetTick,
                options: new ReconstructionOptions { Persist = false, VerifyHashes = false },
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        var state = reconstructed.State;

        var cultureIds = new HashSet<string>(StringComparer.Ordinal);
        await foreach (var culture in state.QueryAsync<object>("cultures", filter: null, cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (culture is null)
            {
                continue;
            }

            var id = GetStringProperty(culture, "Id") ?? GetStringProperty(culture, "id");
            if (!string.IsNullOrEmpty(id))
            {
                cultureIds.Add(id);
            }
        }

        var languageIds = new HashSet<string>(StringComparer.Ordinal);
        await foreach (var language in state.QueryAsync<object>("languages", filter: null, cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (language is null)
            {
                continue;
            }

            var id = GetStringProperty(language, "Id") ?? GetStringProperty(language, "id");
            if (!string.IsNullOrEmpty(id))
            {
                languageIds.Add(id);
            }
        }

        await foreach (var settlement in state.QueryAsync<object>("settlements", filter: null, cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (settlement is null)
            {
                continue;
            }

            var settlementId =
                GetStringProperty(settlement, "Id") ??
                GetStringProperty(settlement, "id") ??
                "(unknown)";

            var cultureId =
                GetStringProperty(settlement, "CultureId") ??
                GetStringProperty(settlement, "cultureId");

            if (!string.IsNullOrWhiteSpace(cultureId) && !cultureIds.Contains(cultureId))
            {
                report.Errors.Add(new ConsistencyError(
                    "EntityReference.MissingCulture",
                    $"Settlement '{settlementId}' references missing culture '{cultureId}' in world '{worldId}'."));
            }

            var languageId =
                GetStringProperty(settlement, "LanguageId") ??
                GetStringProperty(settlement, "languageId");

            if (!string.IsNullOrWhiteSpace(languageId) && !languageIds.Contains(languageId))
            {
                report.Errors.Add(new ConsistencyError(
                    "EntityReference.MissingLanguage",
                    $"Settlement '{settlementId}' references missing language '{languageId}' in world '{worldId}'."));
            }
        }
    }

    private async Task CheckCultureLanguageReferencesAsync(
        string worldId,
        ConsistencyReport report,
        CancellationToken cancellationToken)
    {
        if (worldId is null) throw new ArgumentNullException(nameof(worldId));

        cancellationToken.ThrowIfCancellationRequested();

        var latestEvent = await _eventStore
            .GetLatestEventAsync(worldId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        if (latestEvent is null)
        {
            return;
        }

        var targetTick = CanonicalTick.FromLong(latestEvent.Tick);

        var reconstructed = await _reconstructor
            .ReconstructAtTickAsync(
                worldId,
                targetTick,
                options: new ReconstructionOptions { Persist = false, VerifyHashes = false },
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        var state = reconstructed.State;

        var languages = new List<object>();
        var languageIds = new HashSet<string>(StringComparer.Ordinal);

        await foreach (var language in state.QueryAsync<object>("languages", filter: null, cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (language is null)
            {
                continue;
            }

            languages.Add(language);

            var id = GetStringProperty(language, "Id") ?? GetStringProperty(language, "id");
            if (!string.IsNullOrEmpty(id))
            {
                languageIds.Add(id);
            }
        }

        var cultureIds = new HashSet<string>(StringComparer.Ordinal);

        await foreach (var culture in state.QueryAsync<object>("cultures", filter: null, cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (culture is null)
            {
                continue;
            }

            var cultureId = GetStringProperty(culture, "Id") ?? GetStringProperty(culture, "id") ?? "(unknown)";
            if (!string.IsNullOrEmpty(cultureId) && cultureId != "(unknown)")
            {
                cultureIds.Add(cultureId);
            }

            var primaryLanguageId =
                GetStringProperty(culture, "PrimaryLanguageId") ??
                GetStringProperty(culture, "primaryLanguageId");

            if (!string.IsNullOrWhiteSpace(primaryLanguageId) && !languageIds.Contains(primaryLanguageId))
            {
                report.Errors.Add(new ConsistencyError(
                    "EntityReference.MissingLanguage",
                    $"Culture '{cultureId}' references missing primary language '{primaryLanguageId}' in world '{worldId}'."));
            }
        }

        foreach (var language in languages)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var languageId = GetStringProperty(language, "Id") ?? GetStringProperty(language, "id") ?? "(unknown)";

            var cultureId =
                GetStringProperty(language, "CultureId") ??
                GetStringProperty(language, "cultureId");

            if (string.IsNullOrWhiteSpace(cultureId))
            {
                continue;
            }

            if (!cultureIds.Contains(cultureId))
            {
                report.Errors.Add(new ConsistencyError(
                    "EntityReference.MissingCulture",
                    $"Language '{languageId}' references missing culture '{cultureId}' in world '{worldId}'."));
            }
        }
    }

    private async Task CheckSettlementRegionReferencesAsync(
        string worldId,
        ConsistencyReport report,
        CancellationToken cancellationToken)
    {
        if (worldId is null) throw new ArgumentNullException(nameof(worldId));

        cancellationToken.ThrowIfCancellationRequested();

        var latestEvent = await _eventStore
            .GetLatestEventAsync(worldId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        if (latestEvent is null)
        {
            return;
        }

        var targetTick = CanonicalTick.FromLong(latestEvent.Tick);

        var reconstructed = await _reconstructor
            .ReconstructAtTickAsync(
                worldId,
                targetTick,
                options: new ReconstructionOptions { Persist = false, VerifyHashes = false },
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        var state = reconstructed.State;

        var regionIds = new HashSet<string>(StringComparer.Ordinal);

        await foreach (var region in state.QueryAsync<object>("regions", filter: null, cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (region is null)
            {
                continue;
            }

            var id = GetStringProperty(region, "Id") ?? GetStringProperty(region, "id");
            if (!string.IsNullOrEmpty(id))
            {
                regionIds.Add(id);
            }
        }

        await foreach (var settlement in state.QueryAsync<object>("settlements", filter: null, cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (settlement is null)
            {
                continue;
            }

            var settlementId =
                GetStringProperty(settlement, "Id") ??
                GetStringProperty(settlement, "id") ??
                "(unknown)";

            var regionId =
                GetStringProperty(settlement, "RegionId") ??
                GetStringProperty(settlement, "regionId");

            if (string.IsNullOrWhiteSpace(regionId))
            {
                continue;
            }

            if (!regionIds.Contains(regionId))
            {
                report.Errors.Add(new ConsistencyError(
                    "EntityReference.MissingRegion",
                    $"Settlement '{settlementId}' references missing region '{regionId}' in world '{worldId}'."));
            }
        }
    }

    private static string? GetRegionId(object region)
    {
        if (region is null)
        {
            return null;
        }

        var type = region.GetType();
        var property = type.GetProperty("Id") ?? type.GetProperty("id");
        if (property is null)
        {
            return null;
        }

        var value = property.GetValue(region);
        return ExtractRegionIdValue(value);
    }

    private static string? GetRegionParentId(object region)
    {
        if (region is null)
        {
            return null;
        }

        var type = region.GetType();
        var property = type.GetProperty("ParentId") ?? type.GetProperty("parentId");
        if (property is null)
        {
            return null;
        }

        var value = property.GetValue(region);
        return ExtractRegionIdValue(value);
    }

    private static int? GetRegionLevel(object region)
    {
        if (region is null)
        {
            return null;
        }

        var type = region.GetType();
        var property = type.GetProperty("Level") ?? type.GetProperty("level");
        if (property is null)
        {
            return null;
        }

        var value = property.GetValue(region);
        if (value is int i)
        {
            return i;
        }

        return null;
    }

    private static string? ExtractRegionIdValue(object? value)
    {
        if (value is null)
        {
            return null;
        }

        if (value is string s)
        {
            return s;
        }

        var type = value.GetType();
        var property = type.GetProperty("Value");
        if (property is not null && property.PropertyType == typeof(string))
        {
            return property.GetValue(value) as string;
        }

        return null;
    }

    private static string? GetStringProperty(object document, string propertyName)
    {
        if (document is null)
        {
            return null;
        }

        var type = document.GetType();
        var property = type.GetProperty(propertyName);
        if (property is null || property.PropertyType != typeof(string))
        {
            return null;
        }

        return property.GetValue(document) as string;
    }
}
