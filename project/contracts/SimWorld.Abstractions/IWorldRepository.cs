using System.Threading;
using System.Threading.Tasks;

namespace SimWorld.Abstractions;

/// <summary>
/// Defines the contract for persisting and retrieving <see cref="World"/> records.
/// </summary>
public interface IWorldRepository
{
    /// <summary>
    /// Creates a new world record.
    /// </summary>
    /// <param name="world">World metadata to persist.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The created world record, including any identifiers assigned by the store.</returns>
    Task<World> Create(World world, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a world record by its identifier.
    /// </summary>
    /// <param name="id">Identifier of the world.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The world record if found; otherwise, <c>null</c>.</returns>
    Task<World?> GetById(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing world record.
    /// </summary>
    /// <param name="world">Updated world metadata.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task Update(World world, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks whether a world record with the specified identifier exists.
    /// </summary>
    /// <param name="id">Identifier of the world.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns><c>true</c> if the world exists; otherwise, <c>false</c>.</returns>
    Task<bool> Exists(string id, CancellationToken cancellationToken = default);
}
