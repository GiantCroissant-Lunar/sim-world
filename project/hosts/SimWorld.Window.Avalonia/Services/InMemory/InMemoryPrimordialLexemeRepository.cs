using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SimWorld.Abstractions.Primordial;
using SimWorld.Time.Primitives;

namespace SimWorld.Window.Avalonia.Services.InMemory;

/// <summary>
/// In-memory implementation of IPrimordialLexemeRepository for development without a database.
/// </summary>
public sealed class InMemoryPrimordialLexemeRepository : IPrimordialLexemeRepository
{
    private readonly ConcurrentDictionary<string, PrimordialLexeme> _lexemes = new();

    public Task<PrimordialLexeme?> GetAsync(string id)
    {
        _lexemes.TryGetValue(id, out var lexeme);
        return Task.FromResult(lexeme);
    }

    public Task<IReadOnlyList<PrimordialLexeme>> GetAllAsync()
    {
        var result = _lexemes.Values.ToList().AsReadOnly();
        return Task.FromResult((IReadOnlyList<PrimordialLexeme>)result);
    }

    public Task<IReadOnlyList<PrimordialLexeme>> GetBySemanticFieldAsync(SemanticField field)
    {
        var result = _lexemes.Values
            .Where(l => l.Field == field)
            .ToList()
            .AsReadOnly();
        return Task.FromResult((IReadOnlyList<PrimordialLexeme>)result);
    }

    public Task<IReadOnlyList<PrimordialLexeme>> GetByCreatedTickAsync(CanonicalTick createdTick)
    {
        var result = _lexemes.Values
            .Where(l => l.CreatedTick == createdTick.Value)
            .ToList()
            .AsReadOnly();
        return Task.FromResult((IReadOnlyList<PrimordialLexeme>)result);
    }

    public Task<IReadOnlyList<PrimordialLexeme>> GetByCreatedTickRangeAsync(CanonicalTick startTick, CanonicalTick endTick)
    {
        var result = _lexemes.Values
            .Where(l => l.CreatedTick >= startTick.Value && l.CreatedTick <= endTick.Value)
            .ToList()
            .AsReadOnly();
        return Task.FromResult((IReadOnlyList<PrimordialLexeme>)result);
    }

    public Task<IReadOnlyList<PrimordialLexeme>> GetCompoundsAsync()
    {
        var result = _lexemes.Values
            .Where(l => l.CompoundOf is not null && l.CompoundOf.Count > 0)
            .ToList()
            .AsReadOnly();
        return Task.FromResult((IReadOnlyList<PrimordialLexeme>)result);
    }

    public Task<IReadOnlyList<PrimordialLexeme>> GetRootsAsync()
    {
        var result = _lexemes.Values
            .Where(l => l.CompoundOf is null || l.CompoundOf.Count == 0)
            .ToList()
            .AsReadOnly();
        return Task.FromResult((IReadOnlyList<PrimordialLexeme>)result);
    }

    public Task<IReadOnlyList<PrimordialLexeme>> GetByCompoundComponentAsync(string componentId)
    {
        var result = _lexemes.Values
            .Where(l => l.CompoundOf?.Contains(componentId) == true)
            .ToList()
            .AsReadOnly();
        return Task.FromResult((IReadOnlyList<PrimordialLexeme>)result);
    }

    public Task<IReadOnlyList<PrimordialLexeme>> SearchAsync(string searchTerm)
    {
        var lowerTerm = searchTerm.ToLowerInvariant();
        var result = _lexemes.Values
            .Where(l =>
                l.Id.Contains(lowerTerm, StringComparison.OrdinalIgnoreCase) ||
                l.TrueForm.Contains(lowerTerm, StringComparison.OrdinalIgnoreCase) ||
                l.Meaning.Contains(lowerTerm, StringComparison.OrdinalIgnoreCase))
            .ToList()
            .AsReadOnly();
        return Task.FromResult((IReadOnlyList<PrimordialLexeme>)result);
    }

    public Task<IReadOnlyList<PrimordialLexeme>> GetByPhonologicalPatternAsync(string pattern)
    {
        var result = _lexemes.Values
            .Where(l => l.TrueForm.Contains(pattern, StringComparison.OrdinalIgnoreCase))
            .ToList()
            .AsReadOnly();
        return Task.FromResult((IReadOnlyList<PrimordialLexeme>)result);
    }

    public Task<bool> ExistsAsync(string id)
    {
        return Task.FromResult(_lexemes.ContainsKey(id));
    }

    public Task<int> CountAsync()
    {
        return Task.FromResult(_lexemes.Count);
    }

    public Task<int> CountBySemanticFieldAsync(SemanticField field)
    {
        var count = _lexemes.Values.Count(l => l.Field == field);
        return Task.FromResult(count);
    }

    public Task<IDictionary<SemanticField, int>> GetFieldDistributionAsync()
    {
        var distribution = _lexemes.Values
            .GroupBy(l => l.Field)
            .ToDictionary(g => g.Key, g => g.Count());
        return Task.FromResult<IDictionary<SemanticField, int>>(distribution);
    }

    public Task<PrimordialLexeme> CreateAsync(PrimordialLexeme lexeme)
    {
        if (lexeme is null) throw new ArgumentNullException(nameof(lexeme));
        _lexemes[lexeme.Id] = lexeme;
        return Task.FromResult(lexeme);
    }

    public Task<IReadOnlyList<PrimordialLexeme>> CreateManyAsync(IReadOnlyList<PrimordialLexeme> lexemes)
    {
        if (lexemes is null) throw new ArgumentNullException(nameof(lexemes));

        foreach (var lexeme in lexemes)
        {
            _lexemes[lexeme.Id] = lexeme;
        }

        return Task.FromResult(lexemes);
    }

    public Task<PrimordialLexeme> UpdateAsync(PrimordialLexeme lexeme)
    {
        if (lexeme is null) throw new ArgumentNullException(nameof(lexeme));
        _lexemes[lexeme.Id] = lexeme;
        return Task.FromResult(lexeme);
    }

    public Task<bool> DeleteAsync(string id)
    {
        return Task.FromResult(_lexemes.TryRemove(id, out _));
    }

    public Task<int> DeleteByCreatedTickAsync(CanonicalTick createdTick)
    {
        var toDelete = _lexemes.Values
            .Where(l => l.CreatedTick == createdTick.Value)
            .Select(l => l.Id)
            .ToList();

        var count = 0;
        foreach (var id in toDelete)
        {
            if (_lexemes.TryRemove(id, out _))
                count++;
        }

        return Task.FromResult(count);
    }

    public Task<int> DeleteByCreatedTickRangeAsync(CanonicalTick startTick, CanonicalTick endTick)
    {
        var toDelete = _lexemes.Values
            .Where(l => l.CreatedTick >= startTick.Value && l.CreatedTick <= endTick.Value)
            .Select(l => l.Id)
            .ToList();

        var count = 0;
        foreach (var id in toDelete)
        {
            if (_lexemes.TryRemove(id, out _))
                count++;
        }

        return Task.FromResult(count);
    }

    public Task<bool> ValidateIntegrityAsync()
    {
        foreach (var lexeme in _lexemes.Values)
        {
            if (lexeme.CompoundOf is not null)
            {
                foreach (var componentId in lexeme.CompoundOf)
                {
                    if (!_lexemes.ContainsKey(componentId))
                        return Task.FromResult(false);
                }
            }
        }

        return Task.FromResult(true);
    }

    public Task<IReadOnlyList<string>> GetOrphanedCompoundsAsync()
    {
        var orphaned = new List<string>();

        foreach (var lexeme in _lexemes.Values)
        {
            if (lexeme.CompoundOf is not null)
            {
                foreach (var componentId in lexeme.CompoundOf)
                {
                    if (!_lexemes.ContainsKey(componentId))
                    {
                        orphaned.Add(lexeme.Id);
                        break;
                    }
                }
            }
        }

        return Task.FromResult((IReadOnlyList<string>)orphaned.AsReadOnly());
    }
}
