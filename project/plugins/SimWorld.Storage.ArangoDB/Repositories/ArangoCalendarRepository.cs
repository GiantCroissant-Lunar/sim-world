using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ArangoDB.Client;
using SimWorld.Time;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Storage.ArangoDB.Repositories;

[CollectionProperty(CollectionName = ArangoCalendarDocument.CollectionName)]
internal sealed class ArangoCalendarDocument
{
    public const string CollectionName = "calendars";

    [DocumentProperty(Identifier = IdentifierType.Key)]
    public string Key { get; set; } = string.Empty;

    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? CultureId { get; set; }

    public long OriginTick { get; set; }

    /// <summary>
    /// Serialized CalendarDefinition JSON.
    /// Stored in ArangoDB for flexibility as the schema evolves.
    /// </summary>
    public string DefinitionJson { get; set; } = "{}";
}

/// <summary>
/// ArangoDB repository for persisting and querying calendar definitions
/// in the <c>calendars</c> collection.
/// </summary>
public sealed class ArangoCalendarRepository : ICalendarDefinitionStore
{
    private readonly ArangoDbContext _context;

    public ArangoCalendarRepository(ArangoDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    private static ArangoCalendarDocument ToDocument(CalendarDefinition definition)
    {
        if (definition is null) throw new ArgumentNullException(nameof(definition));

        return new ArangoCalendarDocument
        {
            Key = definition.Id,
            Id = definition.Id,
            Name = definition.Name,
            CultureId = definition.CultureId,
            OriginTick = definition.OriginTick.Value,
            DefinitionJson = JsonSerializer.Serialize(definition)
        };
    }

    private static CalendarDefinition ToDomain(ArangoCalendarDocument document)
    {
        if (document is null) throw new ArgumentNullException(nameof(document));

        var definition = JsonSerializer.Deserialize<CalendarDefinition>(document.DefinitionJson);
        if (definition is null)
        {
            throw new InvalidOperationException($"Failed to deserialize CalendarDefinition for calendar '{document.Id}'.");
        }

        return definition;
    }

    /// <summary>
    /// Creates a new calendar definition document.
    /// </summary>
    public Task<CalendarDefinition> CreateAsync(CalendarDefinition definition, CancellationToken cancellationToken = default)
    {
        if (definition is null) throw new ArgumentNullException(nameof(definition));

        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var db = _context.CreateDatabase();
            var document = ToDocument(definition);
            db.Insert<ArangoCalendarDocument>(document);

            return definition;
        }, cancellationToken);
    }

    /// <summary>
    /// Gets a calendar definition by its identifier.
    /// </summary>
    public Task<CalendarDefinition?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        if (id is null) throw new ArgumentNullException(nameof(id));

        return Task.Run<CalendarDefinition?>(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var db = _context.CreateDatabase();
            var document = db.Query<ArangoCalendarDocument>()
                .FirstOrDefault(c => c.Id == id);

            return document is null ? null : ToDomain(document);
        }, cancellationToken);
    }

    /// <summary>
    /// Gets all calendars belonging to a specific culture.
    /// </summary>
    public Task<IReadOnlyList<CalendarDefinition>> GetByCultureAsync(string cultureId, CancellationToken cancellationToken = default)
    {
        if (cultureId is null) throw new ArgumentNullException(nameof(cultureId));

        return Task.Run<IReadOnlyList<CalendarDefinition>>(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoCalendarDocument>()
                .Where(c => c.CultureId == cultureId)
                .ToList();

            return documents
                .Select(ToDomain)
                .ToList()
                .AsReadOnly();
        }, cancellationToken);
    }

    /// <summary>
    /// Gets calendars that are active at the specified canonical tick.
    /// For now, a calendar is considered active if its OriginTick is less than
    /// or equal to the provided tick.
    /// </summary>
    public Task<IReadOnlyList<CalendarDefinition>> GetActiveAtAsync(CanonicalTick tick, CancellationToken cancellationToken = default)
    {
        return Task.Run<IReadOnlyList<CalendarDefinition>>(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoCalendarDocument>()
                .Where(c => c.OriginTick <= tick.Value)
                .ToList();

            return documents
                .Select(ToDomain)
                .ToList()
                .AsReadOnly();
        }, cancellationToken);
    }
}
