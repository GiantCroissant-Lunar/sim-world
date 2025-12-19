using Plate.TimeDete.Time.Primitives;
using SimWorld.Spatial.Abstractions;
using SimWorld.Abstractions;
using ISpeciesReader = SimWorld.Species.Abstractions.Readers.ISpeciesReader;

namespace SimWorld.Abstractions.Readers;

/// <summary>
/// Read-only access to world state (current or reconstructed).
/// Provides both generic collection access and layer-specific readers.
/// </summary>
public interface IWorldStateReader
{
    /// <summary>
    /// The tick this state represents.
    /// </summary>
    CanonicalTick Tick { get; }

    /// <summary>
    /// The world ID this reader is for.
    /// </summary>
    string WorldId { get; }

    /// <summary>
    /// Get a single entity by collection and ID.
    /// </summary>
    Task<T?> GetAsync<T>(string collection, string id, CancellationToken ct = default) where T : class;

    /// <summary>
    /// Query entities from a collection with optional filter.
    /// </summary>
    IAsyncEnumerable<T> QueryAsync<T>(string collection, string? filter = null, CancellationToken ct = default) where T : class;

    /// <summary>
    /// Species domain reader.
    /// </summary>
    ISpeciesReader Species { get; }

    /// <summary>
    /// Language domain reader.
    /// </summary>
    ILanguageReader Languages { get; }

    /// <summary>
    /// Culture domain reader.
    /// </summary>
    ICultureReader Cultures { get; }

    /// <summary>
    /// Settlement domain reader.
    /// </summary>
    ISettlementReader Settlements { get; }

    /// <summary>
    /// Region/spatial domain reader.
    /// </summary>
    IRegionReader Regions { get; }

    /// <summary>
    /// Get the canonical scale for coordinate/distance display.
    /// </summary>
    /// <param name="worldId">The world identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The canonical scale for the specified world.</returns>
    Task<CanonicalScale> GetWorldScaleAsync(string worldId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get current simulation phase for tick interpretation.
    /// </summary>
    /// <param name="worldId">The world identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The current simulation phase for the specified world.</returns>
    Task<SimulationPhase> GetCurrentPhaseAsync(string worldId, CancellationToken cancellationToken = default);
}
