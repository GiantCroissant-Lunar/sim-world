using System.Runtime.CompilerServices;
using SimWorld.Abstractions.Readers;
using SimWorld.Abstractions.Storage;
using Plate.TimeDete.Time.Primitives;
using SimWorld.Spatial.Abstractions;
using SimWorld.Abstractions;
using ISpeciesReader = SimWorld.Species.Abstractions.Readers.ISpeciesReader;

namespace SimWorld.Infrastructure.Materialization.Readers;

/// <summary>
/// ArangoDB-backed implementation of IWorldStateReader.
/// Provides unified access to all domain readers and generic collection queries.
/// </summary>
public sealed class ArangoWorldStateReader : IWorldStateReader
{
    private readonly IDocumentStore _documentStore;
    private readonly IGraphStore _graphStore;
    private readonly string _worldId;
    private readonly CanonicalTick _tick;

    // Lazy-initialized readers
    private ISpeciesReader? _speciesReader;
    private ILanguageReader? _languageReader;
    private ICultureReader? _cultureReader;
    private ISettlementReader? _settlementReader;
    private IRegionReader? _regionReader;

    /// <summary>
    /// Creates a new ArangoWorldStateReader.
    /// </summary>
    /// <param name="documentStore">Document store for entities.</param>
    /// <param name="graphStore">Graph store for relationships.</param>
    /// <param name="worldId">World ID to scope queries to.</param>
    /// <param name="tick">The tick this reader represents.</param>
    public ArangoWorldStateReader(
        IDocumentStore documentStore,
        IGraphStore graphStore,
        string worldId,
        CanonicalTick tick)
    {
        _documentStore = documentStore ?? throw new ArgumentNullException(nameof(documentStore));
        _graphStore = graphStore ?? throw new ArgumentNullException(nameof(graphStore));
        _worldId = worldId ?? throw new ArgumentNullException(nameof(worldId));
        _tick = tick;
    }

    /// <inheritdoc />
    public CanonicalTick Tick => _tick;

    /// <inheritdoc />
    public string WorldId => _worldId;

    /// <inheritdoc />
    public async Task<T?> GetAsync<T>(string collection, string id, CancellationToken ct = default) where T : class
    {
        return await _documentStore.GetAsync<T>(collection, id, ct).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<T> QueryAsync<T>(
        string collection,
        string? filter = null,
        [EnumeratorCancellation] CancellationToken ct = default) where T : class
    {
        // Note: String-based filters are no longer supported.
        // Use the type-safe domain readers (Settlements, Species, etc.) for filtered queries.
        await foreach (var item in _documentStore.QueryAsync<T>(collection, predicate: null, options: null, ct: ct).ConfigureAwait(false))
        {
            yield return item;
        }
    }

    /// <inheritdoc />
    public ISpeciesReader Species =>
        _speciesReader ??= new ArangoSpeciesReader(_documentStore, _graphStore, _worldId);

    /// <inheritdoc />
    public ILanguageReader Languages =>
        _languageReader ??= new ArangoLanguageReader(_documentStore, _graphStore, _worldId);

    /// <inheritdoc />
    public ICultureReader Cultures =>
        _cultureReader ??= new ArangoCultureReader(_documentStore, _graphStore, _worldId);

    /// <inheritdoc />
    public ISettlementReader Settlements =>
        _settlementReader ??= new ArangoSettlementReader(_documentStore, _worldId);

    /// <inheritdoc />
    public IRegionReader Regions =>
        _regionReader ??= new ArangoRegionReader(_documentStore, _graphStore, _worldId);

    /// <inheritdoc />
    public Task<CanonicalScale> GetWorldScaleAsync(string worldId, CancellationToken cancellationToken = default)
    {
        // Return Earth-like scale as default for now
        // In future, this could be loaded from world metadata
        return Task.FromResult(WorldScalePresets.EarthLike);
    }

    /// <inheritdoc />
    public Task<SimulationPhase> GetCurrentPhaseAsync(string worldId, CancellationToken cancellationToken = default)
    {
        // Return default geological phase for now
        // In future, this could be loaded from simulation state
        return Task.FromResult(SimulationPhase.Geological);
    }
}
