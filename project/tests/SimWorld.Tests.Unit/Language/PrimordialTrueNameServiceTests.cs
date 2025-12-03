using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions.Primordial;
using SimWorld.Abstractions.Time;
using SimWorld.Core.Services;
using Xunit;

namespace SimWorld.Tests.Unit.Language;

public sealed class PrimordialTrueNameServiceTests
{
    private static PrimordialLexeme CreateLexeme(string id, SemanticField field)
        => new()
        {
            Id = id,
            TrueForm = id + "_form",
            Meaning = id + "_meaning",
            Field = field,
            CreatedTick = 0,
            CompoundOf = null
        };

    [Fact]
    public async Task GetCanonicalRootAsync_returns_null_when_no_lexemes_for_field()
    {
        var repo = new InMemoryPrimordialLexemeRepository(Array.Empty<PrimordialLexeme>());
        var service = new PrimordialTrueNameService(repo);

        var result = await service.GetCanonicalRootAsync(SemanticField.Water);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetCanonicalRootAsync_returns_lexeme_with_smallest_id_for_field()
    {
        var lexemes = new[]
        {
            CreateLexeme("prim_b", SemanticField.Water),
            CreateLexeme("prim_a", SemanticField.Water),
            CreateLexeme("prim_c", SemanticField.Fire)
        };

        var repo = new InMemoryPrimordialLexemeRepository(lexemes);
        var service = new PrimordialTrueNameService(repo);

        var result = await service.GetCanonicalRootAsync(SemanticField.Water);

        Assert.NotNull(result);
        Assert.Equal("prim_a", result!.Id);
    }

    private sealed class InMemoryPrimordialLexemeRepository : IPrimordialLexemeRepository
    {
        private readonly IReadOnlyList<PrimordialLexeme> _lexemes;

        public InMemoryPrimordialLexemeRepository(IReadOnlyList<PrimordialLexeme> lexemes)
        {
            _lexemes = lexemes ?? throw new ArgumentNullException(nameof(lexemes));
        }

        public Task<PrimordialLexeme?> GetAsync(string id)
        {
            var match = _lexemes.FirstOrDefault(l => string.Equals(l.Id, id, StringComparison.Ordinal));
            return Task.FromResult(match);
        }

        public Task<IReadOnlyList<PrimordialLexeme>> GetAllAsync()
            => Task.FromResult(_lexemes);

        public Task<IReadOnlyList<PrimordialLexeme>> GetBySemanticFieldAsync(SemanticField field)
        {
            var result = _lexemes.Where(l => l.Field == field).ToList().AsReadOnly();
            return Task.FromResult((IReadOnlyList<PrimordialLexeme>)result);
        }

        public Task<IReadOnlyList<PrimordialLexeme>> GetByCreatedTickAsync(CanonicalTick createdTick)
            => Task.FromResult((IReadOnlyList<PrimordialLexeme>)Array.Empty<PrimordialLexeme>());

        public Task<IReadOnlyList<PrimordialLexeme>> GetByCreatedTickRangeAsync(CanonicalTick startTick, CanonicalTick endTick)
            => Task.FromResult((IReadOnlyList<PrimordialLexeme>)Array.Empty<PrimordialLexeme>());

        public Task<IReadOnlyList<PrimordialLexeme>> GetCompoundsAsync()
            => Task.FromResult((IReadOnlyList<PrimordialLexeme>)Array.Empty<PrimordialLexeme>());

        public Task<IReadOnlyList<PrimordialLexeme>> GetRootsAsync()
            => Task.FromResult((IReadOnlyList<PrimordialLexeme>)Array.Empty<PrimordialLexeme>());

        public Task<IReadOnlyList<PrimordialLexeme>> GetByCompoundComponentAsync(string componentId)
            => Task.FromResult((IReadOnlyList<PrimordialLexeme>)Array.Empty<PrimordialLexeme>());

        public Task<IReadOnlyList<PrimordialLexeme>> SearchAsync(string searchTerm)
            => Task.FromResult((IReadOnlyList<PrimordialLexeme>)Array.Empty<PrimordialLexeme>());

        public Task<IReadOnlyList<PrimordialLexeme>> GetByPhonologicalPatternAsync(string pattern)
            => Task.FromResult((IReadOnlyList<PrimordialLexeme>)Array.Empty<PrimordialLexeme>());

        public Task<bool> ExistsAsync(string id)
            => Task.FromResult(_lexemes.Any(l => string.Equals(l.Id, id, StringComparison.Ordinal)));

        public Task<int> CountAsync() => Task.FromResult(_lexemes.Count);

        public Task<int> CountBySemanticFieldAsync(SemanticField field)
        {
            var count = _lexemes.Count(l => l.Field == field);
            return Task.FromResult(count);
        }

        public Task<IDictionary<SemanticField, int>> GetFieldDistributionAsync()
            => Task.FromResult<IDictionary<SemanticField, int>>(new Dictionary<SemanticField, int>());

        public Task<PrimordialLexeme> CreateAsync(PrimordialLexeme lexeme)
            => Task.FromResult(lexeme);

        public Task<IReadOnlyList<PrimordialLexeme>> CreateManyAsync(IReadOnlyList<PrimordialLexeme> lexemes)
            => Task.FromResult(lexemes);

        public Task<PrimordialLexeme> UpdateAsync(PrimordialLexeme lexeme)
            => Task.FromResult(lexeme);

        public Task<bool> DeleteAsync(string id)
            => Task.FromResult(true);

        public Task<int> DeleteByCreatedTickAsync(CanonicalTick createdTick)
            => Task.FromResult(0);

        public Task<int> DeleteByCreatedTickRangeAsync(CanonicalTick startTick, CanonicalTick endTick)
            => Task.FromResult(0);

        public Task<bool> ValidateIntegrityAsync()
            => Task.FromResult(true);

        public Task<IReadOnlyList<string>> GetOrphanedCompoundsAsync()
            => Task.FromResult((IReadOnlyList<string>)Array.Empty<string>());
    }
}
