using System;
using System.Collections.Generic;
using SimWorld.Abstractions;
using SimWorld.Core.Hashing;

namespace SimWorld.Core.Verification;

/// <summary>
/// Verifies hash chain integrity for sequences of <see cref="WorldEvent"/> instances.
/// </summary>
public static class ChainVerifier
{
    /// <summary>
    /// Verifies the hash chain integrity for the specified sequence of events.
    /// </summary>
    /// <param name="events">Events to verify, in chain order.</param>
    /// <returns><c>true</c> if the chain is valid; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="events"/> is <c>null</c>.</exception>
    public static bool VerifyChain(IReadOnlyList<WorldEvent> events)
    {
        if (events is null)
        {
            throw new ArgumentNullException(nameof(events));
        }

        if (events.Count == 0)
        {
            return true;
        }

        string? expectedPreviousHash = null;

        for (var i = 0; i < events.Count; i++)
        {
            var evt = events[i];

            // First event in the chain must have null previous hash (genesis)
            if (i == 0 && evt.PreviousHash is not null)
            {
                return false;
            }

            // For subsequent events, previousHash must match the hash of the previous event
            if (i > 0 && !string.Equals(evt.PreviousHash, expectedPreviousHash, StringComparison.Ordinal))
            {
                return false;
            }

            var computedHash = EventHasher.ComputeHash(evt, expectedPreviousHash);
            if (!string.Equals(evt.Hash, computedHash, StringComparison.Ordinal))
            {
                return false;
            }

            expectedPreviousHash = evt.Hash;
        }

        return true;
    }
}
