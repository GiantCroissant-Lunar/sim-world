# Domain Modeling Rules

**Guidelines for sim-world domain model design.**

## Overview

Sim-world is a **domain library** focused on event-sourced world simulation. Domain models should:

- Support event sourcing (event handlers, projections)
- Represent simulation concepts clearly
- Be independent of UI/platform concerns
- Follow DDD patterns adapted for event sourcing
- Integrate with graph storage

## Core Principles

### 1. Event-Sourced Aggregates

In sim-world, aggregates are **projected from events**:

```csharp
// Aggregate built from event replay
public sealed class Language
{
    // Identity
    public required string Id { get; init; }
    public required string Name { get; init; }
    
    // State (derived from events)
    public IReadOnlyList<Lexeme> Lexicon { get; private set; }
    public PhonologySystem Phonology { get; private set; }
    public IReadOnlyList<string> AncestorIds { get; private set; }
    
    // Event application
    public Language ApplyEvent(LanguageEvent evt)
    {
        return evt switch
        {
            SoundShiftEvent shift => ApplySoundShift(shift),
            SemanticDriftEvent drift => ApplySemanticDrift(drift),
            _ => this
        };
    }
    
    private Language ApplySoundShift(SoundShiftEvent evt)
    {
        // Immutable update
        return this with
        {
            Lexicon = Lexicon.Select(l => 
                evt.AffectedLexemes.Contains(l.Id) 
                    ? l.ApplySoundChange(evt.Rule) 
                    : l
            ).ToList()
        };
    }
}
```

**Key characteristics:**

- State is **derived** from events, not stored directly
- Methods **apply events** to produce new state
- Immutable updates (use `with`, return new instances)
- No direct persistence logic (handled by event store + projections)

### 2. Event Handlers

**Pattern: Separate event handlers from aggregates**

```csharp
public interface IEventHandler<TEvent>
{
    Task<ValidationResult> Validate(TEvent evt);
    Task Handle(TEvent evt);
}

public class SpeciationEventHandler : IEventHandler<SpeciationEvent>
{
    private readonly IGraphDatabase _graphDb;
    private readonly IEventRepository _events;
    
    public async Task<ValidationResult> Validate(SpeciationEvent evt)
    {
        // Check preconditions
        var parent = await _graphDb.GetDocument<Species>("species", evt.ParentId);
        if (parent == null)
            return ValidationResult.Failure($"Parent species {evt.ParentId} not found");
        
        if (parent.Fitness < 0.5)
            return ValidationResult.Failure("Parent fitness too low for speciation");
        
        return ValidationResult.Success();
    }
    
    public async Task Handle(SpeciationEvent evt)
    {
        // Create new species document in graph
        var newSpecies = new Species
        {
            Id = evt.NewSpeciesId,
            Name = evt.Name,
            Genome = evt.Genome
        };
        await _graphDb.InsertDocument("species", newSpecies);
        
        // Create ancestry edge
        await _graphDb.InsertEdge("evolves_from", new
        {
            _from = $"species/{evt.NewSpeciesId}",
            _to = $"species/{evt.ParentId}",
            speciationEventId = evt.EventId,
            tick = evt.Tick,
            type = evt.SpeciationType
        });
    }
}
```

### 3. Value Objects

**Immutable, identity-less data structures:**

```csharp
public sealed record WorldSeed(
    int RootSeed,
    int TectonicsSeed,
    int ClimateS,
    int SpeciesSeed,
    int LanguageSeed
)
{
    public static WorldSeed Generate() => new(
        RootSeed: Random.Shared.Next(),
        TectonicsSeed: Random.Shared.Next(),
        ClimateS: Random.Shared.Next(),
        SpeciesSeed: Random.Shared.Next(),
        LanguageSeed: Random.Shared.Next()
    );
}

public sealed record Genome(
    string Id,
    IReadOnlyDictionary<string, double> Traits,
    IReadOnlyList<string> Mutations
)
{
    public Genome WithMutation(string mutation, double newTraitValue)
    {
        var newTraits = new Dictionary<string, double>(Traits)
        {
            [mutation] = newTraitValue
        };
        
        return this with
        {
            Mutations = Mutations.Append(mutation).ToList(),
            Traits = newTraits
        };
    }
}
```

### 4. Entities vs Value Objects vs Events

| Concept | Type | Reason |
|---------|------|--------|
| `Language` | Entity (projection) | Has identity, mutable via events |
| `Species` | Entity (projection) | Has identity, evolves over time |
| `WorldEvent` | Event | Immutable fact, hash-chained |
| `WorldSeed` | Value Object | No identity, defined by values |
| `Genome` | Value Object | No identity, immutable structure |
| `Lexeme` | Entity | Has identity, meaning can shift |
| `Glyph` | Entity | Has identity, visual representation |

---

## Naming Conventions

### Namespaces

```
SimWorld.Events                 // Event records
SimWorld.Events.Dto             // Generated event DTOs (QuickType)
SimWorld.Events.Mapping         // Event ↔ DTO mappers
SimWorld.Events.Handlers        // Event application logic
SimWorld.Domain.Species         // Species projection models
SimWorld.Domain.Languages       // Language projection models
SimWorld.Domain.Cultures        // Culture projection models
SimWorld.Abstractions           // Shared interfaces/contracts
```

### Types

- **Events**: `{Action}Event` (e.g., `SpeciationEvent`, `SoundShiftEvent`)
- **Event DTOs**: `{Action}EventDto` (e.g., `SpeciationEventDto`)
- **Event Handlers**: `{Action}EventHandler` (e.g., `SpeciationEventHandler`)
- **Projections**: `{Concept}` (e.g., `Language`, `Species`)
- **Value Objects**: `{Concept}` (e.g., `Genome`, `PhonologySystem`)

---

## Validation Patterns

### Event Validation

```csharp
public sealed record SpeciationEvent
{
    public required string EventId { get; init; }
    public required string ParentId { get; init; }
    public required string NewSpeciesId { get; init; }
    public required Genome Genome { get; init; }
    
    public async Task<ValidationResult> ValidateAsync(IGraphDatabase db)
    {
        var errors = new List<string>();
        
        // Parent must exist
        var parent = await db.GetDocument<Species>("species", ParentId);
        if (parent == null)
            errors.Add($"Parent species {ParentId} not found");
        
        // New ID must not exist
        var existing = await db.GetDocument<Species>("species", NewSpeciesId);
        if (existing != null)
            errors.Add($"Species {NewSpeciesId} already exists");
        
        // Genome must be valid
        if (Genome.Traits.Count == 0)
            errors.Add("Genome must have at least one trait");
        
        return new ValidationResult(errors);
    }
}
```

### Projection Validation

```csharp
public sealed class Language
{
    public ValidationResult Validate()
    {
        var errors = new List<string>();
        
        if (string.IsNullOrWhiteSpace(Name))
            errors.Add("Name is required");
        
        if (Lexicon.Count == 0)
            errors.Add("Language must have at least one lexeme");
        
        // Cross-reference validation
        var orphanedLexemes = Lexicon
            .Where(l => !l.OrthForms.Any())
            .Select(l => l.Id);
        
        if (orphanedLexemes.Any())
            errors.Add($"Lexemes without orthographic forms: {string.Join(", ", orphanedLexemes)}");
        
        return new ValidationResult(errors);
    }
}

public sealed record ValidationResult(IReadOnlyList<string> Errors)
{
    public bool IsValid => !Errors.Any();
    public static ValidationResult Success() => new(Array.Empty<string>());
    public static ValidationResult Failure(string error) => new(new[] { error });
}
```

---

## Immutability Patterns

### Records for Events

```csharp
// Events are always immutable records
public sealed record SoundShiftEvent(
    string EventId,
    string LanguageId,
    string RuleNotation,
    IReadOnlyList<string> AffectedLexemes
);
```

### With-Methods for Projections

```csharp
public sealed class Language
{
    public Language WithLexeme(Lexeme newLexeme)
    {
        return new Language
        {
            Id = this.Id,
            Name = this.Name,
            Lexicon = this.Lexicon.Append(newLexeme).ToList(),
            Phonology = this.Phonology,
            AncestorIds = this.AncestorIds
        };
    }
    
    // Or use record syntax if Language is a record
    // return this with { Lexicon = Lexicon.Append(newLexeme).ToList() };
}
```

### Immutable Collections

```csharp
public sealed class Species
{
    private readonly List<string> _mutations;
    
    public IReadOnlyList<string> Mutations => _mutations;
    
    public Species(IEnumerable<string> mutations)
    {
        _mutations = mutations.ToList();
    }
    
    public Species WithMutation(string mutation)
    {
        return new Species(_mutations.Append(mutation));
    }
}
```

---

## Event Sourcing Integration

### Projection Builder

```csharp
public class LanguageProjection
{
    private readonly IEventRepository _events;
    private readonly IGraphDatabase _graph;
    
    public async Task<Language> BuildAsync(string languageId, long? upToTick = null)
    {
        // Get all events for this language
        var events = await _events.GetEventsAsync(
            entityType: "Language",
            entityId: languageId,
            upToTick: upToTick
        );
        
        // Start with initial state
        var language = new Language
        {
            Id = languageId,
            Name = "Unknown",
            Lexicon = new List<Lexeme>(),
            Phonology = PhonologySystem.Default(),
            AncestorIds = new List<string>()
        };
        
        // Apply events in order
        foreach (var evt in events.OrderBy(e => e.Tick))
        {
            language = await ApplyEvent(language, evt);
        }
        
        return language;
    }
    
    private async Task<Language> ApplyEvent(Language current, WorldEvent evt)
    {
        var handler = _eventHandlers[evt.EventType];
        return await handler.Apply(current, evt);
    }
}
```

### Snapshot Pattern

For performance, use snapshots:

```csharp
public class LanguageProjection
{
    private readonly ISnapshotStore _snapshots;
    
    public async Task<Language> BuildAsync(string languageId, long? upToTick = null)
    {
        // Try to load snapshot
        var snapshot = await _snapshots.GetLatestAsync(languageId, upToTick);
        
        long startTick = snapshot?.Tick + 1 ?? 0;
        var language = snapshot?.State ?? CreateInitialState(languageId);
        
        // Apply events since snapshot
        var events = await _events.GetEventsAsync(
            entityId: languageId,
            fromTick: startTick,
            upToTick: upToTick
        );
        
        foreach (var evt in events.OrderBy(e => e.Tick))
        {
            language = await ApplyEvent(language, evt);
        }
        
        // Save snapshot if enough events have passed
        if (events.Count() > 1000)
        {
            await _snapshots.SaveAsync(languageId, language, upToTick ?? events.Last().Tick);
        }
        
        return language;
    }
}
```

---

## Graph Integration

### Syncing Projections with Graph

```csharp
public class SpeciesEventHandler : IEventHandler<SpeciationEvent>
{
    public async Task Handle(SpeciationEvent evt)
    {
        // 1. Update graph (source of truth for relationships)
        await _graphDb.InsertDocument("species", new
        {
            _key = evt.NewSpeciesId,
            name = evt.Name,
            genome = evt.Genome
        });
        
        await _graphDb.InsertEdge("evolves_from", new
        {
            _from = $"species/{evt.NewSpeciesId}",
            _to = $"species/{evt.ParentId}",
            speciationEventId = evt.EventId,
            tick = evt.Tick
        });
        
        // 2. Publish domain event (for projections)
        await _eventBus.PublishAsync(new SpeciesCreatedDomainEvent
        {
            SpeciesId = evt.NewSpeciesId,
            ParentId = evt.ParentId,
            Tick = evt.Tick
        });
    }
}
```

### Querying Graph for Projections

```csharp
public async Task<Language> BuildLanguageWithAncestry(string languageId)
{
    // Build projection from events
    var language = await _projection.BuildAsync(languageId);
    
    // Enrich with graph data
    const string query = @"
        FOR ancestor IN 1..10 OUTBOUND @languageId evolves_from
          RETURN ancestor._key
    ";
    
    var ancestorIds = await _graphDb.QueryAsync<string>(query, new
    {
        languageId = $"languages/{languageId}"
    });
    
    return language with { AncestorIds = ancestorIds.ToList() };
}
```

---

## Best Practices

### 1. Separation of Concerns

**Event ≠ Domain Logic:**

```csharp
// ✅ Good - events are data, handlers have logic
public record SpeciationEvent(string ParentId, string NewId, Genome Genome);

public class SpeciationEventHandler
{
    public async Task Handle(SpeciationEvent evt)
    {
        // Complex logic here
        var fitness = CalculateFitness(evt.Genome);
        await CreateSpeciesInGraph(evt.NewId, fitness);
    }
}

// ❌ Bad - mixing concerns
public record SpeciationEvent(string ParentId, string NewId, Genome Genome)
{
    public async Task Apply(IGraphDatabase db)  // ❌ Event shouldn't know about persistence
    {
        await db.InsertDocument(...);
    }
}
```

### 2. Consistency Guarantees

**Events are append-only, projections are eventually consistent:**

```csharp
// Event emission (immediate, transactional)
await _eventStore.AppendAsync(speciationEvent);

// Projection update (asynchronous, eventually consistent)
await _eventBus.PublishAsync(speciationEvent);  // Triggers projection rebuild

// Query graph (may lag behind events slightly)
var species = await _graphDb.GetDocument<Species>("species", speciesId);
```

### 3. Rich Domain Models

**Projections can have behavior:**

```csharp
public sealed class Language
{
    // State
    public IReadOnlyList<Lexeme> Lexicon { get; private set; }
    
    // Behavior
    public IEnumerable<Lexeme> FindBySemanticDomain(string domain)
    {
        return Lexicon.Where(l => l.SemanticDomain == domain);
    }
    
    public double CalculatePhonologicalComplexity()
    {
        return Phonology.Consonants.Count * 0.5 + 
               Phonology.Vowels.Count * 0.3 +
               Phonology.Tones.Count * 0.2;
    }
}
```

---

## Resources

- **[event-sourcing.md](event-sourcing.md)** - Event patterns
- **[graph-modeling.md](graph-modeling.md)** - Graph integration
- **[RFC-001](../../docs/rfcs/001-sim-world-architecture.md)** - Architecture overview
- **[RFC-002](../../docs/rfcs/002-event-sourcing-hash-chain.md)** - Event sourcing details
