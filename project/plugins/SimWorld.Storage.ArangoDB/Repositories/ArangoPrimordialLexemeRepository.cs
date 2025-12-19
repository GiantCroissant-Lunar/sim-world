using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ArangoDB.Client;
using SimWorld.Language.Primordial;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Storage.ArangoDB.Repositories;

/// <summary>
/// ArangoDB implementation of IPrimordialLexemeRepository.
/// </summary>
public class ArangoPrimordialLexemeRepository : IPrimordialLexemeRepository
{
    private readonly ArangoDbContext _context;
    private const string CollectionName = "primordial_lexemes";

    /// <summary>
    /// Initializes a new ArangoPrimordialLexemeRepository.
    /// </summary>
    /// <param name="context">The ArangoDB context.</param>
    public ArangoPrimordialLexemeRepository(ArangoDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    private static ArangoPrimordialLexemeDocument ToDocument(PrimordialLexeme lexeme)
    {
        if (lexeme == null)
            throw new ArgumentNullException(nameof(lexeme));

        var document = new ArangoPrimordialLexemeDocument
        {
            Key = lexeme.Id,
            Id = lexeme.Id,
            TrueForm = lexeme.TrueForm,
            Meaning = lexeme.Meaning,
            Phonology = null, // Not stored in current PrimordialLexeme
            SemanticFields = new() { lexeme.Field.ToString() },
            ComponentIds = new(),
            CreatedTick = lexeme.CreatedTick,
            CreatedAt = DateTime.UtcNow
        };

        if (lexeme.CompoundOf is not null)
        {
            foreach (var componentId in lexeme.CompoundOf)
            {
                document.ComponentIds.Add(componentId);
            }
        }

        return document;
    }

    private static PrimordialLexeme ToDomain(ArangoPrimordialLexemeDocument document)
    {
        if (document == null)
            throw new ArgumentNullException(nameof(document));

        var fieldString = document.SemanticFields.FirstOrDefault();
        if (!Enum.TryParse<SemanticField>(fieldString, ignoreCase: true, out var field))
        {
            throw new InvalidOperationException(
                $"Unknown semantic field '{fieldString}' in primordial lexeme '{document.Id}'. " +
                "Store value does not match known SemanticField enum values.");
        }

        return new PrimordialLexeme
        {
            Id = document.Id,
            TrueForm = document.TrueForm,
            Meaning = document.Meaning,
            Field = field,
            CreatedTick = document.CreatedTick ?? 0,
            CompoundOf = document.ComponentIds?.ToList() ?? new List<string>()
        };
    }

    /// <inheritdoc />
    public Task<PrimordialLexeme?> GetAsync(string id)
    {
        if (id == null)
            throw new ArgumentNullException(nameof(id));

        return Task.Run<PrimordialLexeme?>(() =>
        {
            using var db = _context.CreateDatabase();
            var document = db.Query<ArangoPrimordialLexemeDocument>()
                .FirstOrDefault(l => l.Id == id);

            return document == null ? null : ToDomain(document);
        });
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<PrimordialLexeme>> GetAllAsync()
    {
        return Task.Run<IReadOnlyList<PrimordialLexeme>>(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoPrimordialLexemeDocument>().ToList();

            return documents.Select(ToDomain).ToList().AsReadOnly();
        });
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<PrimordialLexeme>> GetBySemanticFieldAsync(SemanticField field)
    {
        return Task.Run<IReadOnlyList<PrimordialLexeme>>(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoPrimordialLexemeDocument>()
                .Where(l => l.SemanticFields.Contains(field.ToString()))
                .ToList();

            return documents.Select(ToDomain).ToList().AsReadOnly();
        });
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<PrimordialLexeme>> GetByCreatedTickAsync(CanonicalTick createdTick)
    {
        return Task.Run<IReadOnlyList<PrimordialLexeme>>(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoPrimordialLexemeDocument>()
                .Where(l => l.CreatedTick == createdTick.Value)
                .ToList();

            return documents.Select(ToDomain).ToList().AsReadOnly();
        });
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<PrimordialLexeme>> GetByCreatedTickRangeAsync(CanonicalTick startTick, CanonicalTick endTick)
    {
        return Task.Run<IReadOnlyList<PrimordialLexeme>>(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoPrimordialLexemeDocument>()
                .Where(l => l.CreatedTick >= startTick.Value && l.CreatedTick <= endTick.Value)
                .ToList();

            return documents.Select(ToDomain).ToList().AsReadOnly();
        });
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<PrimordialLexeme>> GetCompoundsAsync()
    {
        return Task.Run<IReadOnlyList<PrimordialLexeme>>(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoPrimordialLexemeDocument>()
                .Where(l => l.ComponentIds != null && l.ComponentIds.Count > 0)
                .ToList();

            return documents.Select(ToDomain).ToList().AsReadOnly();
        });
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<PrimordialLexeme>> GetRootsAsync()
    {
        return Task.Run<IReadOnlyList<PrimordialLexeme>>(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoPrimordialLexemeDocument>()
                .Where(l => l.ComponentIds == null || l.ComponentIds.Count == 0)
                .ToList();

            return documents.Select(ToDomain).ToList().AsReadOnly();
        });
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<PrimordialLexeme>> GetByCompoundComponentAsync(string componentId)
    {
        if (componentId == null)
            throw new ArgumentNullException(nameof(componentId));

        return Task.Run<IReadOnlyList<PrimordialLexeme>>(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoPrimordialLexemeDocument>()
                .Where(l => l.ComponentIds != null && l.ComponentIds.Contains(componentId))
                .ToList();

            return documents.Select(ToDomain).ToList().AsReadOnly();
        });
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<PrimordialLexeme>> SearchAsync(string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
            return Task.FromResult<IReadOnlyList<PrimordialLexeme>>(new List<PrimordialLexeme>());

        return Task.Run<IReadOnlyList<PrimordialLexeme>>(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoPrimordialLexemeDocument>()
                .Where(l => l.TrueForm.Contains(searchTerm) || l.Meaning.Contains(searchTerm))
                .ToList();

            return documents.Select(ToDomain).ToList().AsReadOnly();
        });
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<PrimordialLexeme>> GetByPhonologicalPatternAsync(string pattern)
    {
        if (pattern == null)
            throw new ArgumentNullException(nameof(pattern));

        return Task.Run<IReadOnlyList<PrimordialLexeme>>(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoPrimordialLexemeDocument>()
                .Where(l => l.Phonology != null && l.Phonology.Contains(pattern))
                .ToList();

            return documents.Select(ToDomain).ToList().AsReadOnly();
        });
    }

    /// <inheritdoc />
    public Task<bool> ExistsAsync(string id)
    {
        if (id == null)
            throw new ArgumentNullException(nameof(id));

        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            var query = db.Query<ArangoPrimordialLexemeDocument>()
                .Where(l => l.Id == id)
                .Take(1);

            var documents = query.ToList();
            return documents.Count > 0;
        });
    }

    /// <inheritdoc />
    public Task<int> CountAsync()
    {
        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            return db.Query<ArangoPrimordialLexemeDocument>().Count();
        });
    }

    /// <inheritdoc />
    public Task<int> CountBySemanticFieldAsync(SemanticField field)
    {
        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            return db.Query<ArangoPrimordialLexemeDocument>()
                .Count(l => l.SemanticFields.Contains(field.ToString()));
        });
    }

    /// <inheritdoc />
    public Task<IDictionary<SemanticField, int>> GetFieldDistributionAsync()
    {
        return Task.Run<IDictionary<SemanticField, int>>(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoPrimordialLexemeDocument>().ToList();

            var distribution = new Dictionary<SemanticField, int>();
            foreach (var document in documents)
            {
                foreach (var fieldStr in document.SemanticFields)
                {
                    if (Enum.TryParse<SemanticField>(fieldStr, out var field))
                    {
                        distribution[field] = distribution.GetValueOrDefault(field, 0) + 1;
                    }
                }
            }

            return distribution;
        });
    }

    /// <inheritdoc />
    public Task<PrimordialLexeme> CreateAsync(PrimordialLexeme lexeme)
    {
        if (lexeme == null)
            throw new ArgumentNullException(nameof(lexeme));

        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            var document = ToDocument(lexeme);
            db.Insert<ArangoPrimordialLexemeDocument>(document);

            return lexeme;
        });
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<PrimordialLexeme>> CreateManyAsync(IReadOnlyList<PrimordialLexeme> lexemes)
    {
        if (lexemes == null)
            throw new ArgumentNullException(nameof(lexemes));

        return Task.Run<IReadOnlyList<PrimordialLexeme>>(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = lexemes.Select(ToDocument).ToList();

            foreach (var document in documents)
            {
                db.Insert<ArangoPrimordialLexemeDocument>(document);
            }

            return lexemes;
        });
    }

    /// <inheritdoc />
    public Task<PrimordialLexeme> UpdateAsync(PrimordialLexeme lexeme)
    {
        if (lexeme == null)
            throw new ArgumentNullException(nameof(lexeme));

        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            var document = ToDocument(lexeme);
            db.UpdateById<ArangoPrimordialLexemeDocument>(document.Key, document);

            return lexeme;
        });
    }

    /// <inheritdoc />
    public Task<bool> DeleteAsync(string id)
    {
        if (id == null)
            throw new ArgumentNullException(nameof(id));

        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            var document = db.Query<ArangoPrimordialLexemeDocument>()
                .FirstOrDefault(l => l.Id == id);

            if (document != null)
            {
                db.Remove<ArangoPrimordialLexemeDocument>(document);
                return true;
            }

            return false;
        });
    }

    /// <inheritdoc />
    public Task<int> DeleteByCreatedTickAsync(CanonicalTick createdTick)
    {
        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoPrimordialLexemeDocument>()
                .Where(l => l.CreatedTick == createdTick.Value)
                .ToList();

            foreach (var document in documents)
            {
                db.Remove<ArangoPrimordialLexemeDocument>(document);
            }

            return documents.Count;
        });
    }

    /// <inheritdoc />
    public Task<int> DeleteByCreatedTickRangeAsync(CanonicalTick startTick, CanonicalTick endTick)
    {
        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoPrimordialLexemeDocument>()
                .Where(l => l.CreatedTick >= startTick.Value && l.CreatedTick <= endTick.Value)
                .ToList();

            foreach (var document in documents)
            {
                db.Remove<ArangoPrimordialLexemeDocument>(document);
            }

            return documents.Count;
        });
    }

    /// <inheritdoc />
    public Task<bool> ValidateIntegrityAsync()
    {
        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoPrimordialLexemeDocument>().ToList();

            // Check for orphaned compounds
            foreach (var document in documents)
            {
                if (document.ComponentIds != null && document.ComponentIds.Count > 0)
                {
                    foreach (var componentId in document.ComponentIds)
                    {
                        var componentExists = documents.Any(d => d.Id == componentId);
                        if (!componentExists)
                        {
                            return false; // Found orphaned component
                        }
                    }
                }
            }

            return true;
        });
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<string>> GetOrphanedCompoundsAsync()
    {
        return Task.Run<IReadOnlyList<string>>(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoPrimordialLexemeDocument>().ToList();
            var orphanedIds = new List<string>();

            foreach (var document in documents)
            {
                if (document.ComponentIds != null && document.ComponentIds.Count > 0)
                {
                    foreach (var componentId in document.ComponentIds)
                    {
                        var componentExists = documents.Any(d => d.Id == componentId);
                        if (!componentExists)
                        {
                            orphanedIds.Add(document.Id);
                            break;
                        }
                    }
                }
            }

            return orphanedIds.AsReadOnly();
        });
    }
}

[CollectionProperty(CollectionName = "primordial_lexemes")]
internal sealed class ArangoPrimordialLexemeDocument
{
    [DocumentProperty(Identifier = IdentifierType.Key)]
    public string Key { get; set; } = string.Empty;

    public string Id { get; set; } = string.Empty;

    public string TrueForm { get; set; } = string.Empty;

    public string Meaning { get; set; } = string.Empty;

    public string? Phonology { get; set; }

    public List<string> SemanticFields { get; set; } = new List<string>();

    public List<string>? ComponentIds { get; set; }

    public long? CreatedTick { get; set; }

    public DateTime CreatedAt { get; set; }
}
