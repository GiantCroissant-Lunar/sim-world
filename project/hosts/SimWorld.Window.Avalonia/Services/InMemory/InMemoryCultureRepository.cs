using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Culture.Abstractions;
using CultureModel = SimWorld.Culture.Abstractions.Culture;

namespace SimWorld.Window.Avalonia.Services.InMemory;

public sealed class InMemoryCultureRepository : ICultureRepository
{
    private readonly ConcurrentDictionary<string, CultureModel> _cultures = new();

    public Task<CultureModel?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        _cultures.TryGetValue(id, out var culture);
        return Task.FromResult(culture);
    }

    public Task<IReadOnlyList<CultureModel>> GetByRegionAsync(string regionId, CancellationToken cancellationToken = default)
    {
        var result = _cultures.Values
            .Where(c => c.PrimaryRegionId == regionId || c.PresentRegionIds.Contains(regionId))
            .ToList()
            .AsReadOnly();
        return Task.FromResult((IReadOnlyList<CultureModel>)result);
    }

    public Task<IReadOnlyList<CultureModel>> GetByLanguageAsync(string languageId, CancellationToken cancellationToken = default)
    {
        var result = _cultures.Values
            .Where(c => c.LanguageId == languageId)
            .ToList()
            .AsReadOnly();
        return Task.FromResult((IReadOnlyList<CultureModel>)result);
    }

    public Task<IReadOnlyList<CultureModel>> GetAncestryAsync(string cultureId, int maxDepth = 5, CancellationToken cancellationToken = default)
    {
        var ancestry = new List<CultureModel>();
        var currentId = cultureId;
        var depth = 0;

        while (depth < maxDepth && _cultures.TryGetValue(currentId, out var culture))
        {
            ancestry.Add(culture);
            if (string.IsNullOrEmpty(culture.ParentCultureId))
                break;
            currentId = culture.ParentCultureId;
            depth++;
        }

        return Task.FromResult((IReadOnlyList<CultureModel>)ancestry.AsReadOnly());
    }

    public Task<CultureModel> CreateAsync(CultureModel culture, CancellationToken cancellationToken = default)
    {
        _cultures[culture.Id] = culture;
        return Task.FromResult(culture);
    }

    public Task UpdateAsync(CultureModel culture, CancellationToken cancellationToken = default)
    {
        _cultures[culture.Id] = culture;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<CultureModel>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var result = _cultures.Values.ToList().AsReadOnly();
        return Task.FromResult((IReadOnlyList<CultureModel>)result);
    }
}
