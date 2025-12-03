using System.Collections.Concurrent;
using SimWorld.Core.Events.Versioning;

namespace SimWorld.EventSourcing.Migration;

/// <summary>
/// In-memory implementation of IWorldMetadataStore for testing and simple scenarios.
/// </summary>
public sealed class InMemoryWorldMetadataStore : IWorldMetadataStore
{
    private readonly ConcurrentDictionary<string, WorldMetadata> _metadata = new();

    /// <inheritdoc />
    public Task<WorldMetadata?> GetMetadataAsync(string worldId, CancellationToken ct = default)
    {
        _metadata.TryGetValue(worldId, out var metadata);
        return Task.FromResult(metadata);
    }

    /// <inheritdoc />
    public Task SaveMetadataAsync(WorldMetadata metadata, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        _metadata[metadata.WorldId] = metadata;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<string>> GetAllWorldIdsAsync(CancellationToken ct = default)
    {
        return Task.FromResult<IReadOnlyList<string>>(_metadata.Keys.ToList());
    }

    /// <summary>
    /// Clears all stored metadata. Useful for testing.
    /// </summary>
    public void Clear() => _metadata.Clear();
}
