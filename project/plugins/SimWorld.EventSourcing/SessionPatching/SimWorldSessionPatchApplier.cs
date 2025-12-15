using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.EventSourcing;
using SimWorld.Storage;

namespace SimWorld.EventSourcing;

public sealed class SimWorldSessionPatchApplier
{
    private readonly IEventStore _store;

    public SimWorldSessionPatchApplier(IEventStore store)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
    }

    public async Task<SimWorldSessionPatchApplyResult> ApplyAsync(
        SimWorldSessionPatch patch,
        CancellationToken cancellationToken = default)
    {
        if (patch is null) throw new ArgumentNullException(nameof(patch));
        if (patch.Anchor is null) throw new ArgumentNullException(nameof(patch.Anchor));
        if (patch.DomainPatches is null) throw new ArgumentNullException(nameof(patch.DomainPatches));
        if (patch.EndDomainHeads is null) throw new ArgumentNullException(nameof(patch.EndDomainHeads));

        if (string.IsNullOrWhiteSpace(patch.WorldId))
        {
            return SimWorldSessionPatchApplyResult.Failed("Patch.WorldId is required.");
        }

        if (!string.Equals(patch.WorldId, patch.Anchor.WorldId, StringComparison.Ordinal))
        {
            return SimWorldSessionPatchApplyResult.Failed("Patch world id does not match anchor world id.");
        }

        if (patch.Anchor.CanonicalTick < 0)
        {
            return SimWorldSessionPatchApplyResult.Failed("Anchor canonical tick must be non-negative.");
        }

        if (patch.Anchor.DomainHeads is null || patch.Anchor.DomainHeads.Count == 0)
        {
            return SimWorldSessionPatchApplyResult.Failed("Anchor must include domain heads.");
        }

        var anchorHeadsActual = await _store
            .GetDomainHeadsAsync(patch.WorldId, patch.Anchor.CanonicalTick, cancellationToken)
            .ConfigureAwait(false);

        var anchorHeadsActualMap = anchorHeadsActual
            .ToDictionary(h => h.DomainLayer, h => h, StringComparer.Ordinal);

        foreach (var expected in patch.Anchor.DomainHeads)
        {
            if (!anchorHeadsActualMap.TryGetValue(expected.DomainLayer, out var actual))
            {
                return SimWorldSessionPatchApplyResult.Failed($"Anchor mismatch: missing domain '{expected.DomainLayer}' in target store.");
            }

            if (!string.Equals(expected.HeadHash, actual.HeadHash, StringComparison.Ordinal)
                || expected.HeadTick != actual.HeadTick)
            {
                return SimWorldSessionPatchApplyResult.Failed(
                    $"Anchor mismatch for domain '{expected.DomainLayer}'. Expected (tick={expected.HeadTick}, hash={expected.HeadHash}) but got (tick={actual.HeadTick}, hash={actual.HeadHash}).");
            }
        }

        var applied = new List<SimWorldAppliedDomainPatch>();
        var orderedDomains = patch.DomainPatches
            .Where(p => p is not null)
            .OrderBy(p => p.DomainLayer, StringComparer.Ordinal)
            .ToList();

        foreach (var domainPatch in orderedDomains)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (string.IsNullOrWhiteSpace(domainPatch.DomainLayer))
            {
                return SimWorldSessionPatchApplyResult.Failed("DomainPatch.DomainLayer is required.");
            }

            var anchorHead = patch.Anchor.DomainHeads
                .SingleOrDefault(h => string.Equals(h.DomainLayer, domainPatch.DomainLayer, StringComparison.Ordinal));

            if (anchorHead is null)
            {
                return SimWorldSessionPatchApplyResult.Failed($"Anchor does not include domain '{domainPatch.DomainLayer}'.");
            }

            if (domainPatch.Events is null || domainPatch.Events.Count == 0)
            {
                applied.Add(new SimWorldAppliedDomainPatch(domainPatch.DomainLayer, AppliedEvents: 0));
                continue;
            }

            var expectedPreviousHash = anchorHead.HeadHash;
            long? lastTick = null;
            var appliedCount = 0;

            foreach (var patchEvent in domainPatch.Events)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!string.Equals(patchEvent.DomainLayer, domainPatch.DomainLayer, StringComparison.Ordinal))
                {
                    return SimWorldSessionPatchApplyResult.Failed(
                        $"Patch event domain '{patchEvent.DomainLayer}' does not match domain patch '{domainPatch.DomainLayer}'.");
                }

                if (patchEvent.Tick < 0)
                {
                    return SimWorldSessionPatchApplyResult.Failed($"Patch event tick must be non-negative (domain '{domainPatch.DomainLayer}').");
                }

                if (lastTick.HasValue && patchEvent.Tick < lastTick.Value)
                {
                    return SimWorldSessionPatchApplyResult.Failed(
                        $"Patch events must be ordered by tick ascending (domain '{domainPatch.DomainLayer}').");
                }

                if (!string.Equals(patchEvent.PreviousHash, expectedPreviousHash, StringComparison.Ordinal))
                {
                    return SimWorldSessionPatchApplyResult.Failed(
                        $"PreviousHash mismatch (domain '{domainPatch.DomainLayer}', tick={patchEvent.Tick}). Expected '{expectedPreviousHash}' but got '{patchEvent.PreviousHash}'.");
                }

                var payloadDoc = JsonDocument.Parse(patchEvent.Payload.GetRawText());

                var computedHash = global::Plate.TimeDete.Traceability.HashChain.CanonicalJsonHashComputer.ComputeHash(
                    schemaVersion: patchEvent.SchemaVersion,
                    tick: patchEvent.Tick,
                    eventType: patchEvent.EventType,
                    domainLayer: patchEvent.DomainLayer,
                    entityType: patchEvent.EntityType,
                    entityId: patchEvent.EntityId,
                    payload: payloadDoc,
                    previousHash: patchEvent.PreviousHash);

                if (!string.Equals(computedHash, patchEvent.Hash, StringComparison.Ordinal))
                {
                    return SimWorldSessionPatchApplyResult.Failed(
                        $"Hash mismatch (domain '{domainPatch.DomainLayer}', tick={patchEvent.Tick}).");
                }

                var appended = await _store
                    .AppendAsync(
                        worldId: patch.WorldId,
                        eventType: patchEvent.EventType,
                        domainLayer: patchEvent.DomainLayer,
                        entityType: patchEvent.EntityType,
                        entityId: patchEvent.EntityId,
                        payload: payloadDoc,
                        tick: patchEvent.Tick,
                        causalEventId: patchEvent.CausalEventId,
                        causalChainId: patchEvent.CausalChainId,
                        description: patchEvent.Description,
                        significanceScore: patchEvent.SignificanceScore,
                        cancellationToken: cancellationToken)
                    .ConfigureAwait(false);

                if (!string.Equals(appended.Hash, patchEvent.Hash, StringComparison.Ordinal))
                {
                    return SimWorldSessionPatchApplyResult.Failed(
                        $"Target store produced a different hash when appending (domain '{domainPatch.DomainLayer}', tick={patchEvent.Tick}).");
                }

                expectedPreviousHash = appended.Hash;
                lastTick = patchEvent.Tick;
                appliedCount++;
            }

            applied.Add(new SimWorldAppliedDomainPatch(domainPatch.DomainLayer, AppliedEvents: appliedCount));
        }

        var finalHeads = await _store
            .GetChainHeadsAsync(patch.WorldId, cancellationToken)
            .ConfigureAwait(false);

        var endHeadsMap = patch.EndDomainHeads
            .ToDictionary(h => h.DomainLayer, h => h.HeadHash, StringComparer.Ordinal);

        foreach (var kvp in endHeadsMap)
        {
            if (!finalHeads.TryGetValue(kvp.Key, out var actual))
            {
                return SimWorldSessionPatchApplyResult.Failed($"After apply, missing domain head '{kvp.Key}' in target store.");
            }

            if (!string.Equals(actual, kvp.Value, StringComparison.Ordinal))
            {
                return SimWorldSessionPatchApplyResult.Failed($"After apply, head mismatch for domain '{kvp.Key}'.");
            }
        }

        return SimWorldSessionPatchApplyResult.Succeeded(applied);
    }
}

public sealed record SimWorldSessionPatchApplyResult
{
    public required bool IsApplied { get; init; }

    public string? Message { get; init; }

    public IReadOnlyList<SimWorldAppliedDomainPatch>? AppliedDomainPatches { get; init; }

    public static SimWorldSessionPatchApplyResult Failed(string message) => new()
    {
        IsApplied = false,
        Message = message,
        AppliedDomainPatches = null
    };

    public static SimWorldSessionPatchApplyResult Succeeded(IReadOnlyList<SimWorldAppliedDomainPatch> applied) => new()
    {
        IsApplied = true,
        Message = null,
        AppliedDomainPatches = applied
    };
}

public sealed record SimWorldAppliedDomainPatch(string DomainLayer, int AppliedEvents);
