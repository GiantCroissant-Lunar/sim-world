using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions.Biology;
using SimWorld.Abstractions.Language.Models;

namespace SimWorld.Core.Events.Materialization;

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

    public Task<Species?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        return _state.GetAsync<Species>("species", id, cancellationToken);
    }

    public IAsyncEnumerable<Species> QueryAsync(string? filter = null, CancellationToken cancellationToken = default)
    {
        return _state.QueryAsync<Species>("species", filter, cancellationToken);
    }
}

public sealed class LanguageReader
{
    private readonly IWorldStateReader _state;

    public LanguageReader(IWorldStateReader state)
    {
        _state = state;
    }

    public Task<Language?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        return _state.GetAsync<Language>("languages", id, cancellationToken);
    }

    public IAsyncEnumerable<Language> QueryAsync(string? filter = null, CancellationToken cancellationToken = default)
    {
        return _state.QueryAsync<Language>("languages", filter, cancellationToken);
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
