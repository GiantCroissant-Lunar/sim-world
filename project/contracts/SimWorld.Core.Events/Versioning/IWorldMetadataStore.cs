namespace SimWorld.Core.Events.Versioning;

/// <summary>
/// Provides access to world metadata for compatibility checking and migration.
/// </summary>
public interface IWorldMetadataStore
{
    /// <summary>
    /// Gets the metadata for a world.
    /// </summary>
    /// <param name="worldId">The world identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The world metadata, or null if not found.</returns>
    Task<WorldMetadata?> GetMetadataAsync(string worldId, CancellationToken ct = default);

    /// <summary>
    /// Saves/updates the metadata for a world.
    /// </summary>
    /// <param name="metadata">The metadata to save.</param>
    /// <param name="ct">Cancellation token.</param>
    Task SaveMetadataAsync(WorldMetadata metadata, CancellationToken ct = default);

    /// <summary>
    /// Gets all world IDs that have metadata stored.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>List of world IDs.</returns>
    Task<IReadOnlyList<string>> GetAllWorldIdsAsync(CancellationToken ct = default);
}
