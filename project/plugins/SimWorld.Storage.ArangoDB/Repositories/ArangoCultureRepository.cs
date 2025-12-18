using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ArangoDB.Client;
using SimWorld.Culture.Abstractions;
using CultureModel = SimWorld.Culture.Abstractions.Culture;

namespace SimWorld.Storage.ArangoDB.Repositories;

/// <summary>
/// ArangoDB implementation of <see cref="ICultureRepository"/>.
/// </summary>
public sealed class ArangoCultureRepository : ICultureRepository
{
    private readonly ArangoDbContext _context;

    private const string CollectionName = "cultures";

    public ArangoCultureRepository(ArangoDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    private static Collection<T> ToCollection<T>(IEnumerable<T>? values)
    {
        return values is null
            ? new Collection<T>()
            : new Collection<T>(values.ToList());
    }

    private static ArangoCultureDocument ToDocument(CultureModel culture)
    {
        if (culture is null) throw new ArgumentNullException(nameof(culture));

        return new ArangoCultureDocument
        {
            Key = culture.Id,
            Id = culture.Id,
            Name = culture.Name,
            ParentCultureId = culture.ParentCultureId,
            BranchTick = culture.BranchTick,
            LanguageId = culture.LanguageId,
            PrimaryRegionId = culture.PrimaryRegionId,
            PresentRegionIds = ToCollection(culture.PresentRegionIds),
            Traits = ToCollection(culture.Traits?.Select(t => new ArangoCulturalTrait
            {
                Id = t.Id,
                Name = t.Name,
                Category = t.Category,
                Strength = t.Strength,
                Description = t.Description ?? string.Empty
            })),
            Values = new Dictionary<string, double>(culture.Values ?? new Dictionary<string, double>()),
            TechLevel = culture.TechLevel.ToString(),
            Stability = culture.Stability,
            Legitimacy = culture.Legitimacy,
            FoundedTick = culture.FoundedTick,
            EndTick = culture.EndTick,
            Notes = culture.Notes
        };
    }

    private static CultureModel ToDomain(ArangoCultureDocument document)
    {
        if (document is null) throw new ArgumentNullException(nameof(document));

        var techLevel = Enum.TryParse<TechLevel>(document.TechLevel, out var parsedTechLevel)
            ? parsedTechLevel
            : TechLevel.StoneAge;

        return new CultureModel
        {
            Id = document.Id,
            Name = document.Name,
            ParentCultureId = document.ParentCultureId,
            BranchTick = document.BranchTick,
            LanguageId = document.LanguageId,
            PrimaryRegionId = document.PrimaryRegionId,
            PresentRegionIds = document.PresentRegionIds?.ToArray() ?? Array.Empty<string>(),
            Traits = document.Traits?.Select(t => new CulturalTrait
            {
                Id = t.Id,
                Name = t.Name,
                Category = t.Category,
                Strength = t.Strength,
                Description = t.Description
            }).ToArray() ?? Array.Empty<CulturalTrait>(),
            Values = document.Values ?? new Dictionary<string, double>(),
            TechLevel = techLevel,
            Stability = document.Stability,
            Legitimacy = document.Legitimacy,
            FoundedTick = document.FoundedTick,
            EndTick = document.EndTick,
            Notes = document.Notes
        };
    }

    /// <inheritdoc />
    public Task<CultureModel?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        if (id is null) throw new ArgumentNullException(nameof(id));

        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            var document = db.Query<ArangoCultureDocument>()
                .FirstOrDefault(c => c.Id == id);

            return document is null ? null : ToDomain(document);
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<CultureModel>> GetByRegionAsync(string regionId, CancellationToken cancellationToken = default)
    {
        if (regionId is null) throw new ArgumentNullException(nameof(regionId));

        return Task.Run<IReadOnlyList<CultureModel>>(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoCultureDocument>()
                .Where(c => c.PrimaryRegionId == regionId || c.PresentRegionIds.Contains(regionId))
                .ToList();

            return documents
                .Select(d => ToDomain(d))
                .ToList()
                .AsReadOnly();
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<CultureModel>> GetByLanguageAsync(string languageId, CancellationToken cancellationToken = default)
    {
        if (languageId is null) throw new ArgumentNullException(nameof(languageId));

        return Task.Run<IReadOnlyList<CultureModel>>(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoCultureDocument>()
                .Where(c => c.LanguageId == languageId)
                .ToList();

            return documents
                .Select(d => ToDomain(d))
                .ToList()
                .AsReadOnly();
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<CultureModel>> GetAncestryAsync(string cultureId, int maxDepth = 5, CancellationToken cancellationToken = default)
    {
        if (cultureId is null) throw new ArgumentNullException(nameof(cultureId));

        return Task.Run<IReadOnlyList<CultureModel>>(() =>
        {
            using var db = _context.CreateDatabase();
            var cultures = new List<ArangoCultureDocument>();
            var visited = new HashSet<string>();
            var queue = new Queue<string>();

            queue.Enqueue(cultureId);
            visited.Add(cultureId);

            while (queue.Count > 0 && cultures.Count < maxDepth)
            {
                var currentId = queue.Dequeue();
                var document = db.Query<ArangoCultureDocument>()
                    .FirstOrDefault(c => c.Id == currentId);

                if (document?.ParentCultureId != null && !visited.Contains(document.ParentCultureId))
                {
                    cultures.Add(document);
                    queue.Enqueue(document.ParentCultureId);
                    visited.Add(document.ParentCultureId);
                }
            }

            return cultures
                .Select(d => ToDomain(d))
                .ToList()
                .AsReadOnly();
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<CultureModel> CreateAsync(CultureModel culture, CancellationToken cancellationToken = default)
    {
        if (culture is null) throw new ArgumentNullException(nameof(culture));

        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            var document = ToDocument(culture);
            db.Insert<ArangoCultureDocument>(document);
            return culture;
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task UpdateAsync(CultureModel culture, CancellationToken cancellationToken = default)
    {
        if (culture is null) throw new ArgumentNullException(nameof(culture));

        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            var document = ToDocument(culture);
            db.UpdateById<ArangoCultureDocument>(document.Key, document);
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<CultureModel>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return Task.Run<IReadOnlyList<CultureModel>>(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoCultureDocument>().ToList();

            return documents
                .Select(d => ToDomain(d))
                .ToList()
                .AsReadOnly();
        }, cancellationToken);
    }
}
