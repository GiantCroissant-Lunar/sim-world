using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions.Biology;

namespace SimWorld.Window.Avalonia.Services.InMemory;

public sealed class InMemorySpeciesRepository : ISpeciesRepository
{
    private readonly ConcurrentDictionary<string, Species> _species = new();

    public Task<Species?> GetAsync(string speciesId, CancellationToken ct = default)
    {
        if (speciesId is null) throw new ArgumentNullException(nameof(speciesId));
        _species.TryGetValue(speciesId, out var species);
        return Task.FromResult(species);
    }

    public Task<IReadOnlyList<Species>> GetByWorldAsync(string worldId, CancellationToken ct = default)
    {
        if (worldId is null) throw new ArgumentNullException(nameof(worldId));

        var prefix = $"species_{worldId}_";
        var result = _species.Values
            .Where(s => s.Id.StartsWith(prefix, StringComparison.Ordinal))
            .ToList()
            .AsReadOnly();

        return Task.FromResult((IReadOnlyList<Species>)result);
    }

    public Task<IReadOnlyList<Species>> GetByIntelligenceAsync(IntelligenceLevel level, CancellationToken ct = default)
    {
        var result = _species.Values
            .Where(s => s.Behavior.Intelligence == level)
            .ToList()
            .AsReadOnly();

        return Task.FromResult((IReadOnlyList<Species>)result);
    }

    public Task<IReadOnlyList<Species>> GetByHabitatAsync(string habitatType, CancellationToken ct = default)
    {
        if (habitatType is null) throw new ArgumentNullException(nameof(habitatType));

        var result = _species.Values
            .Where(s => s.PreferredHabitats.Contains(habitatType))
            .ToList()
            .AsReadOnly();

        return Task.FromResult((IReadOnlyList<Species>)result);
    }

    public Task CreateAsync(Species species, CancellationToken ct = default)
    {
        if (species is null) throw new ArgumentNullException(nameof(species));
        _species[species.Id] = species;
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Species species, CancellationToken ct = default)
    {
        if (species is null) throw new ArgumentNullException(nameof(species));
        _species[species.Id] = species;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Species>> GetAllAsync(CancellationToken ct = default)
    {
        var result = _species.Values.ToList().AsReadOnly();
        return Task.FromResult((IReadOnlyList<Species>)result);
    }

    public Task<int> CountByWorldAsync(string worldId, CancellationToken ct = default)
    {
        if (worldId is null) throw new ArgumentNullException(nameof(worldId));

        var prefix = $"species_{worldId}_";
        var count = _species.Values.Count(s => s.Id.StartsWith(prefix, StringComparison.Ordinal));
        return Task.FromResult(count);
    }
}
