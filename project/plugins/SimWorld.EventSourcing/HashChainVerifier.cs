using System;
using System.Collections.Generic;
using SimWorld.Abstractions;

namespace SimWorld.EventSourcing;

/// <summary>
/// Verifies hash chain integrity for sequences of <see cref="WorldEvent"/> instances.
/// </summary>
public static class HashChainVerifier
{
    public static HashChainVerificationResult Verify(IReadOnlyList<WorldEvent> events, string worldId)
    {
        if (events is null)
        {
            throw new ArgumentNullException(nameof(events));
        }

        if (worldId is null)
        {
            throw new ArgumentNullException(nameof(worldId));
        }

        if (events.Count == 0)
        {
            return new HashChainVerificationResult
            {
                WorldId = worldId,
                IsValid = true,
                EventsChecked = 0,
                FirstCorruptedEventId = null,
                FirstCorruptedEventIndex = null,
                Message = null
            };
        }

        var domainLayer = events[0].DomainLayer;
        if (string.IsNullOrWhiteSpace(domainLayer))
        {
            return new HashChainVerificationResult
            {
                WorldId = worldId,
                IsValid = false,
                EventsChecked = 0,
                FirstCorruptedEventId = null,
                FirstCorruptedEventIndex = null,
                Message = "Cannot verify hash chain: first event has no domain layer."
            };
        }

        for (var i = 1; i < events.Count; i++)
        {
            if (!string.Equals(events[i].DomainLayer, domainLayer, StringComparison.Ordinal))
            {
                return new HashChainVerificationResult
                {
                    WorldId = worldId,
                    IsValid = false,
                    EventsChecked = i,
                    FirstCorruptedEventId = events[i].Id,
                    FirstCorruptedEventIndex = i,
                    Message = "Cannot verify hash chain: multiple domain layers detected in input list."
                };
            }
        }

        return Verify(events, worldId, domainLayer);
    }

    /// <summary>
    /// Verifies the hash chain integrity for the specified sequence of events.
    /// </summary>
    /// <param name="events">Events to verify. All events must belong to the same world.</param>
    /// <param name="worldId">Identifier of the world whose events are being verified.</param>
    /// <param name="domainLayer">Domain layer whose chain is being verified.</param>
    /// <returns>A <see cref="HashChainVerificationResult"/> describing the outcome.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="events"/> or <paramref name="worldId"/> or <paramref name="domainLayer"/> is <c>null</c>.</exception>
    public static HashChainVerificationResult Verify(IReadOnlyList<WorldEvent> events, string worldId, string domainLayer)
    {
        if (events is null)
        {
            throw new ArgumentNullException(nameof(events));
        }

        if (worldId is null)
        {
            throw new ArgumentNullException(nameof(worldId));
        }

        if (domainLayer is null)
        {
            throw new ArgumentNullException(nameof(domainLayer));
        }

        var chainKey = new global::Plate.TimeDete.Traceability.HashChain.ChainKey($"{worldId}:{domainLayer}");

        var result = global::Plate.TimeDete.Traceability.HashChain.HashChainVerifier.Verify(
            events,
            chainKey: chainKey,
            getTick: e => e.Tick,
            getRecordedAt: e => e.RecordedAt,
            getPreviousHash: e => e.PreviousHash,
            getHash: e => e.Hash,
            computeHash: (e, prev) => HashComputer.ComputeHash(e, prev),
            getId: e => e.Id);

        return new HashChainVerificationResult
        {
            WorldId = worldId,
            IsValid = result.IsValid,
            EventsChecked = result.EventsChecked,
            FirstCorruptedEventId = result.FirstCorruptedEventId,
            FirstCorruptedEventIndex = result.FirstCorruptedEventIndex,
            Message = result.Message
        };
    }
}
