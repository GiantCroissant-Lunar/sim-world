using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions.Verification;
using SimWorld.EventSourcing;
using SimWorld.Storage;

namespace SimWorld.Core.Verification;

/// <summary>
/// Default implementation of <see cref="IChainVerificationService"/> built
/// on top of <see cref="IEventStore"/> and the hash-chain components.
/// </summary>
public sealed class ChainVerificationService : IChainVerificationService
{
    private readonly IEventStore _eventStore;

    /// <summary>
    /// Initializes a new instance of the <see cref="ChainVerificationService"/> class.
    /// </summary>
    /// <param name="eventStore">Event store used to load events for verification.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="eventStore"/> is <c>null</c>.
    /// </exception>
    public ChainVerificationService(IEventStore eventStore)
    {
        _eventStore = eventStore ?? throw new ArgumentNullException(nameof(eventStore));
    }

    /// <inheritdoc />
    public async Task<ChainVerificationResult> VerifyWorldAsync(
        string worldId,
        CancellationToken cancellationToken = default)
    {
        if (worldId is null)
        {
            throw new ArgumentNullException(nameof(worldId));
        }

        var events = await _eventStore
            .GetEventsAsync(worldId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        var total = events.Count;

        if (total == 0)
        {
            return new ChainVerificationResult
            {
                WorldId = worldId,
                IsValid = true,
                TotalEvents = 0,
                VerifiedEvents = 0,
                FirstInvalidEventId = null,
                ErrorMessage = null
            };
        }

        var verified = 0;

        var groups = events
            .GroupBy(e => e.DomainLayer, StringComparer.Ordinal);

        foreach (var group in groups)
        {
            var ordered = group
                .OrderBy(e => e.Tick)
                .ThenBy(e => e.RecordedAt)
                .ToList();

            var result = HashChainVerifier.Verify(ordered, worldId);
            verified += (int)result.EventsChecked;

            if (!result.IsValid)
            {
                Guid? firstInvalidGuid = null;
                if (!string.IsNullOrEmpty(result.FirstCorruptedEventId) &&
                    Guid.TryParse(result.FirstCorruptedEventId, out var parsed))
                {
                    firstInvalidGuid = parsed;
                }

                return new ChainVerificationResult
                {
                    WorldId = worldId,
                    IsValid = false,
                    TotalEvents = total,
                    VerifiedEvents = verified,
                    FirstInvalidEventId = firstInvalidGuid,
                    ErrorMessage = result.Message ?? $"Hash chain invalid in domain '{group.Key}'."
                };
            }
        }

        return new ChainVerificationResult
        {
            WorldId = worldId,
            IsValid = true,
            TotalEvents = total,
            VerifiedEvents = verified,
            FirstInvalidEventId = null,
            ErrorMessage = null
        };
    }

    /// <inheritdoc />
    public async Task<bool> VerifyEventAsync(
        string worldId,
        string eventId,
        CancellationToken cancellationToken = default)
    {
        if (worldId is null)
        {
            throw new ArgumentNullException(nameof(worldId));
        }

        if (eventId is null)
        {
            throw new ArgumentNullException(nameof(eventId));
        }

        var events = await _eventStore
            .GetEventsAsync(worldId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        var ordered = events
            .OrderBy(e => e.Tick)
            .ThenBy(e => e.RecordedAt)
            .ToList();

        var index = ordered.FindIndex(e => string.Equals(e.Id, eventId, StringComparison.Ordinal));
        if (index < 0)
        {
            return false;
        }

        var evt = ordered[index];
        var expectedPreviousHash = index == 0 ? null : ordered[index - 1].Hash;

        if (!string.Equals(evt.PreviousHash, expectedPreviousHash, StringComparison.Ordinal))
        {
            return false;
        }

        var computedHash = HashComputer.ComputeHash(evt, expectedPreviousHash);
        return string.Equals(evt.Hash, computedHash, StringComparison.OrdinalIgnoreCase);
    }

    /// <inheritdoc />
    public async Task<string> GetMerkleProofAsync(
        string worldId,
        string eventId,
        CancellationToken cancellationToken = default)
    {
        if (worldId is null)
        {
            throw new ArgumentNullException(nameof(worldId));
        }

        if (eventId is null)
        {
            throw new ArgumentNullException(nameof(eventId));
        }

        var events = await _eventStore
            .GetEventsAsync(worldId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        var target = events.FirstOrDefault(
            e => string.Equals(e.Id, eventId, StringComparison.Ordinal));

        if (target is null)
        {
            throw new InvalidOperationException(
                $"Event '{eventId}' not found in world '{worldId}'.");
        }

        var latestPerDomain = events
            .GroupBy(e => e.DomainLayer, StringComparer.Ordinal)
            .Select(g => g
                .OrderByDescending(e => e.Tick)
                .ThenByDescending(e => e.RecordedAt)
                .First())
            .OrderBy(e => e.DomainLayer, StringComparer.Ordinal)
            .ToList();

        if (latestPerDomain.Count == 0)
        {
            return string.Empty;
        }

        var domainIndex = latestPerDomain.FindIndex(
            e => string.Equals(e.DomainLayer, target.DomainLayer, StringComparison.Ordinal));

        if (domainIndex < 0)
        {
            throw new InvalidOperationException(
                $"No domain chain found for domain '{target.DomainLayer}'.");
        }

        var leafHashes = new List<byte[]>(latestPerDomain.Count);
        foreach (var evt in latestPerDomain)
        {
            if (string.IsNullOrWhiteSpace(evt.Hash))
            {
                leafHashes.Add(Array.Empty<byte>());
                continue;
            }

            try
            {
                leafHashes.Add(Convert.FromHexString(evt.Hash));
            }
            catch (FormatException)
            {
                leafHashes.Add(Array.Empty<byte>());
            }
        }

        if (leafHashes.Count == 0)
        {
            return string.Empty;
        }

        var path = new List<object>();
        var currentIndex = domainIndex;
        var currentLevel = leafHashes;

        while (currentLevel.Count > 1)
        {
            var nextLevel = new List<byte[]>((currentLevel.Count + 1) / 2);

            for (var i = 0; i < currentLevel.Count; i += 2)
            {
                var left = currentLevel[i];
                var right = i + 1 < currentLevel.Count ? currentLevel[i + 1] : left;

                if (i == currentIndex || i + 1 == currentIndex)
                {
                    var siblingIndex = i == currentIndex
                        ? (i + 1 < currentLevel.Count ? i + 1 : i)
                        : i;

                    var siblingHash = currentLevel[siblingIndex];
                    var direction = currentIndex == i ? "right" : "left";

                    path.Add(new
                    {
                        direction,
                        hash = siblingHash.Length == 0
                            ? string.Empty
                            : Convert.ToHexString(siblingHash).ToLowerInvariant()
                    });

                    currentIndex = nextLevel.Count;
                }

                var combined = new byte[left.Length + right.Length];
                Buffer.BlockCopy(left, 0, combined, 0, left.Length);
                Buffer.BlockCopy(right, 0, combined, left.Length, right.Length);
                nextLevel.Add(SHA256.HashData(combined));
            }

            currentLevel = nextLevel;
        }

        var rootHash = Convert.ToHexString(currentLevel[0]).ToLowerInvariant();
        var leafHash = latestPerDomain[domainIndex].Hash;

        var proof = new
        {
            worldId,
            eventId,
            domainLayer = target.DomainLayer,
            leafHash,
            rootHash,
            path
        };

        return JsonSerializer.Serialize(proof);
    }
}
