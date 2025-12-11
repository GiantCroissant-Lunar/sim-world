using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Language.Abstractions;
using LanguageModel = SimWorld.Language.Abstractions.Models.Language;

namespace SimWorld.Window.Avalonia.Services.InMemory;

public sealed class InMemoryLanguageRepository : ILanguageRepository
{
    private readonly ConcurrentDictionary<string, LanguageModel> _languages = new();

    public Task<LanguageModel?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        _languages.TryGetValue(id, out var language);
        return Task.FromResult(language);
    }

    public Task<IReadOnlyList<LanguageModel>> GetByFamilyAsync(string family, CancellationToken cancellationToken = default)
    {
        var result = _languages.Values
            .Where(l => l.Family == family)
            .ToList()
            .AsReadOnly();
        return Task.FromResult((IReadOnlyList<LanguageModel>)result);
    }

    public Task<LanguageModel> CreateAsync(LanguageModel language, CancellationToken cancellationToken = default)
    {
        _languages[language.Id] = language;
        return Task.FromResult(language);
    }

    public Task UpdateAsync(LanguageModel language, CancellationToken cancellationToken = default)
    {
        _languages[language.Id] = language;
        return Task.CompletedTask;
    }
}
