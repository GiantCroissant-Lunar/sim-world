using System;
using System.Collections.Generic;
using System.Linq;
using SimWorld.Abstractions;

namespace SimWorld.EventSourcing;

/// <summary>
/// Verifies hash chain integrity for sequences of <see cref="WorldEvent"/> instances.
/// </summary>
public static class HashChainVerifier
{
    /// <summary>
    /// Verifies the hash chain integrity for the specified sequence of events.
    /// </summary>
    /// <param name="events">Events to verify. All events must belong to the same world.</param>
    /// <param name="worldId">Identifier of the world whose events are being verified.</param>
    /// <returns>A <see cref="HashChainVerificationResult"/> describing the outcome.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="events"/> or <paramref name="worldId"/> is <c>null</c>.</exception>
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
                Message = "No events to verify."
            };
        }

        // Ensure deterministic order: by tick, then by recorded time
        var ordered = events
            .OrderBy(e => e.Tick)
            .ThenBy(e => e.RecordedAt)
            .ToList();

        string? expectedPreviousHash = null;
        long checkedCount = 0;

        for (var i = 0; i < ordered.Count; i++)
        {
            var evt = ordered[i];
            checkedCount++;

            // Check previous hash linkage
            if (!string.Equals(evt.PreviousHash, expectedPreviousHash, StringComparison.Ordinal))
            {
                return new HashChainVerificationResult
                {
                    WorldId = worldId,
                    IsValid = false,
                    EventsChecked = checkedCount,
                    FirstCorruptedEventId = evt.Id,
                    FirstCorruptedEventIndex = i,
                    Message = "Previous hash mismatch detected in event sequence."
                };
            }

            // Recompute hash using canonical form and compare
            var computedHash = HashComputer.ComputeHash(evt, expectedPreviousHash);
            if (!string.Equals(evt.Hash, computedHash, StringComparison.OrdinalIgnoreCase))
            {
                return new HashChainVerificationResult
                {
                    WorldId = worldId,
                    IsValid = false,
                    EventsChecked = checkedCount,
                    FirstCorruptedEventId = evt.Id,
                    FirstCorruptedEventIndex = i,
                    Message = "Stored hash does not match recomputed hash."
                };
            }

            expectedPreviousHash = evt.Hash;
        }

        return new HashChainVerificationResult
        {
            WorldId = worldId,
            IsValid = true,
            EventsChecked = checkedCount,
            FirstCorruptedEventId = null,
            FirstCorruptedEventIndex = null,
            Message = "Hash chain verified successfully."
        };
    }
}
