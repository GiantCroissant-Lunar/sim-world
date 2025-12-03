using System.Threading;
using System.Threading.Tasks;

namespace SimWorld.Abstractions;

/// <summary>
/// Provides access to a world's physical metadata (scale, ticks, etc.).
/// Per RFC-004 §5.1, this is separate from versioning/migration metadata.
/// </summary>
public interface IWorldPhysicalMetadataProvider
{
    /// <summary>
    /// Gets the physical metadata for a world.
    /// </summary>
    /// <param name="worldId">The world identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The world's physical metadata, or <c>null</c> if not found.</returns>
    Task<WorldPhysicalMetadata?> GetAsync(string worldId, CancellationToken cancellationToken = default);
}
