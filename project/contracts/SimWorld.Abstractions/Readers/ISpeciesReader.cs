using SimWorld.Abstractions.Biology;

namespace SimWorld.Abstractions.Readers;

/// <summary>
/// Read-only access to species data in the world.
/// </summary>
public interface ISpeciesReader
{
    /// <summary>
    /// Get a species by ID.
    /// </summary>
    Task<Species?> GetByIdAsync(string speciesId, CancellationToken ct = default);

    /// <summary>
    /// Get all extant (non-extinct) species.
    /// </summary>
    IAsyncEnumerable<Species> GetExtantSpeciesAsync(CancellationToken ct = default);

    /// <summary>
    /// Get all extinct species.
    /// </summary>
    IAsyncEnumerable<Species> GetExtinctSpeciesAsync(CancellationToken ct = default);

    /// <summary>
    /// Get all species descended from a given ancestor.
    /// </summary>
    /// <param name="ancestorId">The ancestor species ID.</param>
    /// <param name="maxDepth">Maximum generations to traverse (default 10).</param>
    /// <param name="ct">Cancellation token.</param>
    IAsyncEnumerable<Species> GetDescendantsAsync(string ancestorId, int maxDepth = 10, CancellationToken ct = default);

    /// <summary>
    /// Get the ancestry chain of a species (parent, grandparent, etc.).
    /// </summary>
    /// <param name="speciesId">The species to get ancestry for.</param>
    /// <param name="maxDepth">Maximum generations to traverse (default 10).</param>
    /// <param name="ct">Cancellation token.</param>
    IAsyncEnumerable<Species> GetAncestryAsync(string speciesId, int maxDepth = 10, CancellationToken ct = default);

    /// <summary>
    /// Get species in a specific habitat/biome.
    /// </summary>
    IAsyncEnumerable<Species> GetByHabitatAsync(string habitat, CancellationToken ct = default);

    /// <summary>
    /// Get intelligent species capable of forming cultures.
    /// </summary>
    IAsyncEnumerable<Species> GetIntelligentSpeciesAsync(CancellationToken ct = default);

    /// <summary>
    /// Count total species (optionally filtered by status).
    /// </summary>
    Task<int> CountAsync(bool? extantOnly = null, CancellationToken ct = default);
}
