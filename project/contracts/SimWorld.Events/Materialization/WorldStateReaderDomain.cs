using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Language.Abstractions.Models;
using LanguageModel = SimWorld.Language.Abstractions.Models.Language;
using SpeciesModel = SimWorld.Species.Abstractions.Species;

namespace SimWorld.Events.Materialization;

public static class WorldStateReaderDomain
{
    public static WorldStateDomainReader AsDomainReader(this IWorldStateReader state)
    {
        return new WorldStateDomainReader(state);
    }
}

public sealed class WorldStateDomainReader
{
    public WorldStateDomainReader(IWorldStateReader inner)
    {
        Inner = inner;
        Species = new SpeciesReader(inner);
        Languages = new LanguageReader(inner);
        Lexemes = new LexemeReader(inner);
    }

    public IWorldStateReader Inner { get; }

    public SpeciesReader Species { get; }

    public LanguageReader Languages { get; }

    public LexemeReader Lexemes { get; }
}

public sealed class SpeciesReader
{
    private readonly IWorldStateReader _state;

    public SpeciesReader(IWorldStateReader state)
    {
        _state = state;
    }

    public Task<SpeciesModel?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        return _state.GetAsync<SpeciesModel>("species", id, cancellationToken);
    }

    public IAsyncEnumerable<SpeciesModel> QueryAsync(string? filter = null, CancellationToken cancellationToken = default)
    {
        return _state.QueryAsync<SpeciesModel>("species", filter, cancellationToken);
    }
}

public sealed class LanguageReader
{
    private readonly IWorldStateReader _state;

    public LanguageReader(IWorldStateReader state)
    {
        _state = state;
    }

    public Task<LanguageModel?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        return _state.GetAsync<LanguageModel>("languages", id, cancellationToken);
    }

    public IAsyncEnumerable<LanguageModel> QueryAsync(string? filter = null, CancellationToken cancellationToken = default)
    {
        return _state.QueryAsync<LanguageModel>("languages", filter, cancellationToken);
    }
}

public sealed class LexemeReader
{
    private readonly IWorldStateReader _state;

    public LexemeReader(IWorldStateReader state)
    {
        _state = state;
    }

    public Task<Lexeme?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        return _state.GetAsync<Lexeme>("lexemes", id, cancellationToken);
    }

    public IAsyncEnumerable<Lexeme> QueryAsync(string? filter = null, CancellationToken cancellationToken = default)
    {
        return _state.QueryAsync<Lexeme>("lexemes", filter, cancellationToken);
    }
}
