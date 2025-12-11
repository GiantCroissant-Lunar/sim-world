# RFC-016: Tracery Text Generation Layer

## Status: Implemented (Core layer)

## Author: (Planning Document)

## Created: 2024-12-02

## Depends On: RFC-001, RFC-002, RFC-003, RFC-004, RFC-006, RFC-010

---

### Implementation Status

- **Contracts**: Implemented in `project/contracts/SimWorld.Text` as interfaces and DTOs (`ITraceryEngine`, `IGrammarRegistry`, `INameComposer`, `INarrativeRenderer`, `ICultureVoice`, `TracerySeed`, `TraceryExpansionResult`, and `TraceryGrammar` generated from `project/schemas/tracery-grammar.schema.json`).
- **Plugins**: Implemented in `project/plugins/SimWorld.Text.Tracery` (`TraceryEngine`, `GrammarRegistry`, `PrimordialNameComposer`, `EventNarrativeRenderer`, `CultureVoiceRegistry`, and built-in grammars under `Grammars/`).
- **Integration**: `PrimordialNamingService` and related services in `SimWorld.Core` consume `INameComposer` / `ITraceryEngine`; hosts and materialization plugins use `INarrativeRenderer` to render events into prose.
- **Tests**: Naming and text-related behavior is covered by unit tests in `SimWorld.Tests.Unit.Language` and `SimWorld.Tests.Unit.Core` (e.g. primordial naming/world naming tests), ensuring deterministic seeding and grammar usage.

## 1. Overview

This RFC defines the **Tracery Text Generation Layer** for Sim-World, providing:

1. **Grammar-based text generation** - Deterministic, seeded expansion of grammars
2. **Primordial name composition** - Structured morpheme patterns for true names
3. **Event-to-prose rendering** - Turning causal chains into readable narratives
4. **Culture-specific voice** - Different rhetorical styles per culture
5. **Test fixture generation** - Structured random data for testing

Tracery sits **above** the language system (RFC-003/RFC-004) as a **presentation layer**, not replacing lexeme storage but helping compose words into larger text structures.

---

## 2. Architectural Position

### 2.1 Where Tracery Fits

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                          PRESENTATION LAYER                                  │
│  ┌─────────────────────────────────────────────────────────────────────────┐│
│  │                    SimWorld.Text.Tracery                                 ││
│  │  - Grammar expansion                                                     ││
│  │  - Name composition                                                      ││
│  │  - Narrative rendering                                                   ││
│  └─────────────────────────────────────────────────────────────────────────┘│
└─────────────────────────────────────────────────────────────────────────────┘
                                    │
                                    │ consumes
                                    ▼
┌─────────────────────────────────────────────────────────────────────────────┐
│                          LANGUAGE LAYER (RFC-003/004)                        │
│  ┌───────────────────┐  ┌───────────────────┐  ┌───────────────────────────┐│
│  │ PrimordialLexeme  │  │     Lexeme        │  │   OrthForm / Glyph       ││
│  │ (true names)      │  │ (word meanings)   │  │ (surface forms)           ││
│  └───────────────────┘  └───────────────────┘  └───────────────────────────┘│
└─────────────────────────────────────────────────────────────────────────────┘
                                    │
                                    │ stored in
                                    ▼
┌─────────────────────────────────────────────────────────────────────────────┐
│                          EVENT LAYER (RFC-002/010)                           │
│  WorldEvent → Hash Chain → Causal Graph                                      │
└─────────────────────────────────────────────────────────────────────────────┘
```

### 2.2 Design Principles

| Principle                  | Implementation                                                            |
| -------------------------- | ------------------------------------------------------------------------- |
| **Deterministic seeding**  | All expansion seeded with `(worldId, entityId, tick)` for reproducibility |
| **Separation of concerns** | Core simulation never depends on text generation                          |
| **Grammar versioning**     | Grammar changes tracked; old events can use old grammars or re-render     |
| **Culture awareness**      | Same event renders differently for different cultural observers           |
| **Schema compliance**      | Grammars stored as JSON, DTOs generated via QuickType                     |

---

## 3. Core Components

### 3.1 Project Structure

```
project/
├── contracts/
│   └── SimWorld.Text/                    # Contracts for text generation
│       ├── ITraceryEngine.cs             # Core grammar expansion interface
│       ├── IGrammarRegistry.cs           # Grammar storage and retrieval
│       ├── INameComposer.cs              # Primordial name composition
│       ├── INarrativeRenderer.cs         # Event-to-prose rendering
│       ├── ICultureVoice.cs              # Culture-specific styling
│       └── Dto/                          # QuickType-generated DTOs
│           └── TraceryGrammar.g.cs       # Generated from schema
│
├── plugins/
│   └── SimWorld.Text.Tracery/            # Tracery implementation
│       ├── TraceryEngine.cs              # Grammar expansion engine
│       ├── DeterministicExpander.cs      # Seeded random expansion
│       ├── GrammarRegistry.cs            # Grammar management
│       ├── PrimordialNameComposer.cs     # True name composition
│       ├── EventNarrativeRenderer.cs     # Event prose generation
│       ├── CultureVoiceRegistry.cs       # Culture voice management
│       └── Grammars/                     # Built-in grammar definitions
│           ├── primordial.grammar.json
│           ├── events/
│           │   ├── geology.grammar.json
│           │   ├── species.grammar.json
│           │   ├── culture.grammar.json
│           │   └── political.grammar.json
│           └── cultures/
│               ├── default.voice.json
│               └── templates/
│
└── schemas/
    └── tracery-grammar.schema.json       # Grammar definition schema
```

### 3.2 Grammar Schema

```json
{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "$id": "https://sim-world.local/schemas/tracery-grammar.schema.json",
  "title": "TraceryGrammar",
  "type": "object",
  "required": ["id", "version", "rules"],
  "properties": {
    "id": {
      "type": "string",
      "pattern": "^[a-z][a-z0-9_-]*$",
      "description": "Unique grammar identifier"
    },
    "version": {
      "type": "integer",
      "minimum": 1,
      "description": "Grammar version for migration tracking"
    },
    "description": {
      "type": "string",
      "description": "Human-readable description of grammar purpose"
    },
    "domainLayer": {
      "type": "string",
      "enum": [
        "Primordial",
        "Geology",
        "Climate",
        "Species",
        "Culture",
        "Political",
        "Language",
        "General"
      ],
      "description": "Domain layer this grammar serves"
    },
    "rules": {
      "type": "object",
      "additionalProperties": {
        "oneOf": [
          { "type": "string" },
          {
            "type": "array",
            "items": { "type": "string" },
            "minItems": 1
          }
        ]
      },
      "description": "Tracery rules mapping symbols to expansions"
    },
    "modifiers": {
      "type": "array",
      "items": { "type": "string" },
      "description": "Custom modifier functions available in this grammar"
    },
    "requiredSymbols": {
      "type": "array",
      "items": { "type": "string" },
      "description": "Symbols that must be provided by caller"
    }
  }
}
```

---

## 4. Core Interfaces

### 4.1 Tracery Engine

```csharp
namespace SimWorld.Text;

/// <summary>
/// Core grammar expansion engine with deterministic seeding.
/// </summary>
public interface ITraceryEngine
{
    /// <summary>
    /// Expand a grammar starting from the origin symbol.
    /// </summary>
    /// <param name="grammarId">The grammar to use</param>
    /// <param name="seed">Deterministic seed for reproducible expansion</param>
    /// <param name="symbols">External symbols to inject into grammar</param>
    /// <returns>Expanded text and expansion metadata</returns>
    TraceryExpansionResult Expand(
        string grammarId,
        TracerySeed seed,
        IReadOnlyDictionary<string, string>? symbols = null);

    /// <summary>
    /// Expand a specific rule within a grammar.
    /// </summary>
    TraceryExpansionResult ExpandRule(
        string grammarId,
        string ruleName,
        TracerySeed seed,
        IReadOnlyDictionary<string, string>? symbols = null);

    /// <summary>
    /// Expand raw grammar rules without using registered grammar.
    /// </summary>
    TraceryExpansionResult ExpandRaw(
        IReadOnlyDictionary<string, IReadOnlyList<string>> rules,
        string startRule,
        TracerySeed seed);
}

/// <summary>
/// Deterministic seed for reproducible grammar expansion.
/// </summary>
/// <remarks>
/// Seed components combined via SHA256 to produce expansion seed.
/// Same seed always produces identical expansion.
/// </remarks>
public readonly record struct TracerySeed
{
    public required string WorldId { get; init; }
    public required string EntityId { get; init; }
    public required long Tick { get; init; }
    public string? CultureId { get; init; }
    public string? AdditionalSalt { get; init; }

    /// <summary>
    /// Compute the integer seed for Random from components.
    /// </summary>
    public int ComputeIntegerSeed()
    {
        var canonical = $"{WorldId}|{EntityId}|{Tick}|{CultureId ?? ""}|{AdditionalSalt ?? ""}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(canonical));
        return BitConverter.ToInt32(hash, 0);
    }
}

/// <summary>
/// Result of grammar expansion including metadata for traceability.
/// </summary>
public record TraceryExpansionResult
{
    public required string Text { get; init; }
    public required string GrammarId { get; init; }
    public required int GrammarVersion { get; init; }
    public required TracerySeed Seed { get; init; }

    /// <summary>
    /// Expansion trace for debugging (which rules were chosen).
    /// </summary>
    public IReadOnlyList<string>? ExpansionTrace { get; init; }
}
```

### 4.2 Grammar Registry

```csharp
namespace SimWorld.Text;

/// <summary>
/// Registry for grammar definitions with versioning support.
/// </summary>
public interface IGrammarRegistry
{
    /// <summary>
    /// Get a grammar by ID, optionally at a specific version.
    /// </summary>
    TraceryGrammar? GetGrammar(string grammarId, int? version = null);

    /// <summary>
    /// Register a grammar definition.
    /// </summary>
    void RegisterGrammar(TraceryGrammar grammar);

    /// <summary>
    /// Get all grammars for a domain layer.
    /// </summary>
    IReadOnlyList<TraceryGrammar> GetGrammarsForLayer(string domainLayer);

    /// <summary>
    /// List all registered grammar IDs.
    /// </summary>
    IReadOnlyList<string> ListGrammarIds();
}
```

### 4.3 Name Composer

```csharp
namespace SimWorld.Text;

/// <summary>
/// Composes Primordial true names using grammar-based patterns.
/// Integrates with RFC-004 PrimordialNameGenerator.
/// </summary>
public interface INameComposer
{
    /// <summary>
    /// Generate a Primordial true name for a semantic concept.
    /// </summary>
    PrimordialNameResult ComposePrimordialName(
        SemanticField field,
        IReadOnlyList<string> modifiers,
        TracerySeed seed);

    /// <summary>
    /// Generate a terrain feature name based on properties.
    /// </summary>
    PrimordialNameResult ComposeTerrainName(
        TerrainNameContext context,
        TracerySeed seed);

    /// <summary>
    /// Generate a species true name based on traits.
    /// </summary>
    PrimordialNameResult ComposeSpeciesName(
        SpeciesNameContext context,
        TracerySeed seed);

    /// <summary>
    /// Generate a culture-specific toponym from a Primordial name.
    /// </summary>
    CulturalNameResult ComposeCulturalName(
        string primordialName,
        string cultureId,
        ToponymPattern pattern,
        TracerySeed seed);
}

public record PrimordialNameResult
{
    public required string TrueForm { get; init; }
    public required string Meaning { get; init; }
    public required SemanticField PrimaryField { get; init; }
    public required IReadOnlyList<string> Components { get; init; }
    public required TraceryExpansionResult ExpansionResult { get; init; }
}

public record CulturalNameResult
{
    public required string SurfaceForm { get; init; }
    public required string CultureId { get; init; }
    public required ToponymPattern Pattern { get; init; }
    public required string BasePrimordialName { get; init; }
    public required TraceryExpansionResult ExpansionResult { get; init; }
}

/// <summary>
/// Patterns for culture-specific toponyms.
/// </summary>
public enum ToponymPattern
{
    Direct,           // Primordial name adapted to culture's phonology
    River,            // "River {baseName}", "{baseName} River"
    Mount,            // "Mount {baseName}", "{baseName} Peak"
    Fort,             // "Fort {baseName}", "{baseName}hold"
    New,              // "New {baseName}"
    Great,            // "Great {baseName}"
    Little,           // "Little {baseName}"
    Old,              // "Old {baseName}"
    Port,             // "Port {baseName}", "{baseName}haven"
    Sacred,           // "Holy {baseName}", "Blessed {baseName}"
    Custom            // Culture-specific pattern from grammar
}

public record TerrainNameContext
{
    public required TerrainType Type { get; init; }
    public required double Elevation { get; init; }
    public required bool HasRiver { get; init; }
    public required bool IsVolcanic { get; init; }
    public required bool IsCoastal { get; init; }
    public Dictionary<string, object>? AdditionalProperties { get; init; }
}

public record SpeciesNameContext
{
    public required string Habitat { get; init; }
    public required string Diet { get; init; }
    public required double Size { get; init; }
    public required IReadOnlyList<string> DistinctiveTraits { get; init; }
}
```

### 4.4 Narrative Renderer

```csharp
namespace SimWorld.Text;

/// <summary>
/// Renders world events and causal chains into readable prose.
/// </summary>
public interface INarrativeRenderer
{
    /// <summary>
    /// Render a single event as prose.
    /// </summary>
    NarrativeResult RenderEvent(
        WorldEvent evt,
        NarrativeContext context);

    /// <summary>
    /// Render a causal chain as a connected narrative.
    /// </summary>
    NarrativeResult RenderCausalChain(
        IReadOnlyList<WorldEvent> chain,
        NarrativeContext context);

    /// <summary>
    /// Render a chronicle for an entity (region, culture, state).
    /// </summary>
    NarrativeResult RenderChronicle(
        string entityId,
        IReadOnlyList<WorldEvent> relevantEvents,
        NarrativeContext context);
}

public record NarrativeContext
{
    /// <summary>
    /// The culture whose "voice" to use for narration.
    /// If null, uses neutral/omniscient voice.
    /// </summary>
    public string? ObserverCultureId { get; init; }

    /// <summary>
    /// Detail level for narrative generation.
    /// </summary>
    public NarrativeDetail DetailLevel { get; init; } = NarrativeDetail.Standard;

    /// <summary>
    /// Calendar to use for date references.
    /// If null, uses canonical tick format.
    /// </summary>
    public string? CalendarId { get; init; }

    /// <summary>
    /// Additional context symbols to inject.
    /// </summary>
    public IReadOnlyDictionary<string, string>? AdditionalSymbols { get; init; }

    /// <summary>
    /// Seed for deterministic expansion.
    /// </summary>
    public required TracerySeed Seed { get; init; }
}

public enum NarrativeDetail
{
    Minimal,      // Single sentence summaries
    Standard,     // Paragraph-length descriptions
    Detailed,     // Multi-paragraph with context
    Chronicle     // Full historical account style
}

public record NarrativeResult
{
    public required string Text { get; init; }
    public required string? ObserverCultureId { get; init; }
    public required NarrativeDetail DetailLevel { get; init; }
    public required IReadOnlyList<TraceryExpansionResult> Expansions { get; init; }
}
```

### 4.5 Culture Voice

```csharp
namespace SimWorld.Text;

/// <summary>
/// Defines culture-specific narrative styles and rhetoric.
/// </summary>
public interface ICultureVoice
{
    string CultureId { get; }
    CultureVoiceProfile Profile { get; }

    /// <summary>
    /// Get grammar overrides for this culture's voice.
    /// </summary>
    IReadOnlyDictionary<string, TraceryGrammar> GetVoiceGrammars();
}

/// <summary>
/// Profile defining a culture's narrative style.
/// </summary>
public record CultureVoiceProfile
{
    public required string CultureId { get; init; }
    public required SyntaxStyle SyntaxStyle { get; init; }
    public required IReadOnlyList<string> PreferredMetaphors { get; init; }
    public required double Formality { get; init; }  // 0.0 (casual) to 1.0 (ceremonial)

    /// <summary>
    /// Topics this culture emphasizes in narratives.
    /// </summary>
    public required IReadOnlyList<string> EmphasisTopics { get; init; }

    /// <summary>
    /// Topics this culture downplays or avoids.
    /// </summary>
    public IReadOnlyList<string>? AvoidedTopics { get; init; }

    /// <summary>
    /// Custom grammar IDs for different narrative types.
    /// </summary>
    public required IReadOnlyDictionary<string, string> NarrativeGrammars { get; init; }
}

public enum SyntaxStyle
{
    Terse,        // Short, direct sentences
    Balanced,     // Standard prose
    Ornate,       // Complex, decorated sentences
    Poetic,       // Rhythmic, metaphor-heavy
    Ceremonial    // Formal, ritualistic language
}

/// <summary>
/// Registry for culture voice profiles.
/// </summary>
public interface ICultureVoiceRegistry
{
    /// <summary>
    /// Get voice profile for a culture.
    /// </summary>
    ICultureVoice? GetVoice(string cultureId);

    /// <summary>
    /// Register a voice profile.
    /// </summary>
    void RegisterVoice(ICultureVoice voice);

    /// <summary>
    /// Get the default/neutral voice.
    /// </summary>
    ICultureVoice GetDefaultVoice();
}
```

---

## 5. Grammar Examples

### 5.1 Primordial Name Grammar

```json
{
  "id": "primordial-terrain",
  "version": 1,
  "description": "Primordial true names for terrain features",
  "domainLayer": "Primordial",
  "rules": {
    "origin": ["#terrain_name#"],

    "terrain_name": [
      "#elevation_prefix##water_root#",
      "#water_root##elevation_suffix#",
      "#fire_root#-#earth_root#",
      "#earth_root#-#water_root#"
    ],

    "elevation_prefix": ["kâr-", "thal-", "mîn-", ""],
    "elevation_suffix": ["-kâr", "-oth", "-dûn", ""],

    "water_root": ["lîn", "nén", "sîr", "ael"],
    "earth_root": ["ond", "gond", "dor", "bar"],
    "fire_root": ["ûr", "nâr", "gûl", "ang"],

    "modifier.great": ["kâr", "bel", "aran"],
    "modifier.small": ["mîn", "tir", "pîn"],
    "modifier.ancient": ["for", "iaur", "orn"],
    "modifier.dark": ["dûr", "mor", "fuin"],
    "modifier.light": ["cal", "gal", "sil"]
  },
  "requiredSymbols": ["terrainType", "hasWater", "elevation"]
}
```

### 5.2 Event Narrative Grammar (Geology)

```json
{
  "id": "event-geology-uplift",
  "version": 1,
  "description": "Narratives for PlateUplift events",
  "domainLayer": "Geology",
  "rules": {
    "origin": ["#opening# #description# #consequence#"],

    "opening": [
      "In #timeReference#,",
      "During the #era#,",
      "As the ages turned,"
    ],

    "description": [
      "the earth #verb.rise# in #region#",
      "great forces #verb.push# the land of #region# #direction#",
      "the #terrain# of #region# #verb.rise# toward the heavens"
    ],

    "verb.rise": ["rose", "lifted", "heaved", "thrust upward"],
    "verb.push": ["pushed", "drove", "forced", "thrust"],

    "direction": ["skyward", "upward", "toward the clouds", "high above"],

    "terrain": ["mountains", "peaks", "highlands", "ranges"],

    "consequence": [
      "forever changing the face of the land.",
      "casting shadows across the plains below.",
      "birthing rivers from melting snows.",
      "dividing the peoples of east and west."
    ],

    "timeReference": ["tick #tick#", "#calendarDate#"],
    "era": ["#era.name#", "the age of #era.theme#"]
  },
  "requiredSymbols": ["region", "tick", "elevationChange"]
}
```

### 5.3 Culture-Specific Event Grammar

```json
{
  "id": "voice-maritime-battle",
  "version": 1,
  "description": "Battle narratives for maritime cultures",
  "domainLayer": "Culture",
  "rules": {
    "origin": ["#opening# #battle_description# #outcome#"],

    "opening": [
      "Upon the wine-dark waters,",
      "As gulls cried overhead,",
      "With salt spray on their lips,"
    ],

    "battle_description": [
      "the ships of #attacker# met those of #defender# in #location#",
      "our brave sailors clashed with the vessels of #defender#",
      "the fleets #verb.clash# like storms meeting at sea"
    ],

    "verb.clash": ["clashed", "met", "collided", "joined battle"],

    "outcome": [
      "The tides favored #victor#, whose ships returned laden with glory.",
      "#victor# claimed victory, their sails proud against the horizon.",
      "The sea took many, but #victor# sailed home triumphant."
    ]
  },
  "requiredSymbols": ["attacker", "defender", "victor", "location"]
}
```

### 5.4 Culture Voice Profile

```json
{
  "cultureId": "culture_river_people",
  "syntaxStyle": "Poetic",
  "preferredMetaphors": ["water", "rivers", "fish", "reeds", "floods"],
  "formality": 0.6,
  "emphasisTopics": ["trade", "navigation", "seasonal_floods", "fish_harvest"],
  "avoidedTopics": ["mountains", "deserts"],
  "narrativeGrammars": {
    "battle": "voice-riverfolk-battle",
    "settlement": "voice-riverfolk-settlement",
    "trade": "voice-riverfolk-trade",
    "migration": "voice-riverfolk-migration",
    "default": "voice-riverfolk-general"
  }
}
```

---

## 6. Integration Points

### 6.1 Primordial Name Generator Integration (RFC-004)

```csharp
/// <summary>
/// Tracery-backed implementation of IPrimordialNameGenerator.
/// </summary>
public class TraceryPrimordialNameGenerator : IPrimordialNameGenerator
{
    private readonly INameComposer _composer;

    public string GenerateTrueName(SemanticField field, params string[] modifiers)
    {
        var seed = new TracerySeed
        {
            WorldId = _currentWorldId,
            EntityId = $"primordial_{field}_{string.Join("_", modifiers)}",
            Tick = 0  // Primordial names exist at genesis
        };

        var result = _composer.ComposePrimordialName(field, modifiers, seed);
        return result.TrueForm;
    }

    public string GenerateTerrainName(TerrainFeature feature)
    {
        var seed = new TracerySeed
        {
            WorldId = _currentWorldId,
            EntityId = feature.Id,
            Tick = feature.FormedTick.Value
        };

        var context = new TerrainNameContext
        {
            Type = feature.Type,
            Elevation = feature.Elevation,
            HasRiver = feature.HasRiver,
            IsVolcanic = feature.IsVolcanic,
            IsCoastal = feature.IsCoastal
        };

        var result = _composer.ComposeTerrainName(context, seed);
        return result.TrueForm;
    }
}
```

### 6.2 Event Viewer Integration (RFC-014)

```csharp
/// <summary>
/// Narrative panel for Avalonia event viewer.
/// </summary>
public class EventNarrativeViewModel : ViewModelBase
{
    private readonly INarrativeRenderer _renderer;
    private readonly ICultureVoiceRegistry _voiceRegistry;

    public async Task<string> RenderEventAsync(WorldEvent evt, string? observerCultureId)
    {
        var context = new NarrativeContext
        {
            ObserverCultureId = observerCultureId,
            DetailLevel = _detailLevel,
            CalendarId = observerCultureId != null
                ? await GetCultureCalendarAsync(observerCultureId)
                : null,
            Seed = new TracerySeed
            {
                WorldId = evt.WorldId,
                EntityId = evt.Id.ToString("N"),
                Tick = evt.Tick,
                CultureId = observerCultureId
            }
        };

        var result = _renderer.RenderEvent(evt, context);
        return result.Text;
    }

    public async Task<string> RenderCausalChainAsync(string chainId, string? observerCultureId)
    {
        var events = await _eventStore.GetChainAsync(chainId);

        var context = new NarrativeContext
        {
            ObserverCultureId = observerCultureId,
            DetailLevel = NarrativeDetail.Chronicle,
            Seed = new TracerySeed
            {
                WorldId = events[0].WorldId,
                EntityId = chainId,
                Tick = events[^1].Tick,
                CultureId = observerCultureId
            }
        };

        var result = _renderer.RenderCausalChain(events, context);
        return result.Text;
    }
}
```

### 6.3 API Endpoint Integration (RFC-014)

```csharp
/// <summary>
/// API endpoints for narrative generation.
/// </summary>
[ApiController]
[Route("api/v1/worlds/{worldId}/narrative")]
public class NarrativeController : ControllerBase
{
    private readonly INarrativeRenderer _renderer;

    /// <summary>
    /// Get narrative for a single event.
    /// </summary>
    [HttpGet("events/{eventId}")]
    public async Task<ActionResult<NarrativeResponse>> GetEventNarrative(
        string worldId,
        string eventId,
        [FromQuery] string? observerCultureId = null,
        [FromQuery] NarrativeDetail detail = NarrativeDetail.Standard)
    {
        // ... implementation
    }

    /// <summary>
    /// Get chronicle for an entity.
    /// </summary>
    [HttpGet("chronicle/{entityType}/{entityId}")]
    public async Task<ActionResult<NarrativeResponse>> GetChronicle(
        string worldId,
        string entityType,
        string entityId,
        [FromQuery] string? observerCultureId = null,
        [FromQuery] long? fromTick = null,
        [FromQuery] long? toTick = null)
    {
        // ... implementation
    }

    /// <summary>
    /// Get lore snippet for quick display.
    /// </summary>
    [HttpGet("lore/{entityType}/{entityId}")]
    public async Task<ActionResult<string>> GetLoreSnippet(
        string worldId,
        string entityType,
        string entityId)
    {
        // ... implementation
    }
}
```

---

## 7. Deterministic Seeding Rules

### 7.1 Seed Composition

All text generation uses deterministic seeding to ensure:

1. **Reproducibility** - Same seed → same text
2. **Verifiability** - Can regenerate text from stored seed
3. **Consistency** - Same event always describes the same way

```csharp
public static class TracerySeedRules
{
    /// <summary>
    /// Create seed for primordial name (exists at genesis).
    /// </summary>
    public static TracerySeed ForPrimordialName(string worldId, string entityId) => new()
    {
        WorldId = worldId,
        EntityId = entityId,
        Tick = 0,
        CultureId = null,
        AdditionalSalt = "primordial"
    };

    /// <summary>
    /// Create seed for event narrative.
    /// </summary>
    public static TracerySeed ForEvent(WorldEvent evt, string? observerCultureId) => new()
    {
        WorldId = evt.WorldId,
        EntityId = evt.Id.ToString("N"),
        Tick = evt.Tick,
        CultureId = observerCultureId,
        AdditionalSalt = "narrative"
    };

    /// <summary>
    /// Create seed for cultural name derivation.
    /// </summary>
    public static TracerySeed ForCulturalName(
        string worldId,
        string primordialName,
        string cultureId,
        long namingTick) => new()
    {
        WorldId = worldId,
        EntityId = $"{primordialName}:{cultureId}",
        Tick = namingTick,
        CultureId = cultureId,
        AdditionalSalt = "cultural_name"
    };
}
```

### 7.2 Grammar Version Tracking

When rendering events, track which grammar version was used:

```csharp
public record NarrativeMetadata
{
    public required string GrammarId { get; init; }
    public required int GrammarVersion { get; init; }
    public required TracerySeed Seed { get; init; }

    /// <summary>
    /// Store this with the event for re-rendering with same or newer grammar.
    /// </summary>
    public JsonDocument ToJson() => JsonDocument.Parse(JsonSerializer.Serialize(this));
}
```

---

## 8. Test Fixture Generation

### 8.1 Fixture Generator

```csharp
namespace SimWorld.Tests.Fixtures;

/// <summary>
/// Generate structured test data using Tracery grammars.
/// </summary>
public interface IFixtureGenerator
{
    /// <summary>
    /// Generate a culture with random but consistent properties.
    /// </summary>
    Culture GenerateCulture(int seed);

    /// <summary>
    /// Generate a state with random but consistent properties.
    /// </summary>
    State GenerateState(int seed);

    /// <summary>
    /// Generate a series of plausible events.
    /// </summary>
    IReadOnlyList<WorldEvent> GenerateEventSequence(
        string domainLayer,
        int count,
        int seed);

    /// <summary>
    /// Generate descriptive names for debug displays.
    /// </summary>
    string GenerateDebugLabel(string entityType, int seed);
}
```

### 8.2 Test Grammar Example

```json
{
  "id": "test-culture-names",
  "version": 1,
  "description": "Generate culture names for testing",
  "domainLayer": "General",
  "rules": {
    "origin": ["#culture_name#"],

    "culture_name": [
      "The #adjective# #noun.plural#",
      "#noun.plural# of the #terrain#",
      "#terrain# #noun.plural#",
      "The #adjective# #terrain# #noun.plural#"
    ],

    "adjective": [
      "River",
      "Mountain",
      "Forest",
      "Desert",
      "Northern",
      "Southern",
      "Eastern",
      "Western",
      "High",
      "Low",
      "Ancient",
      "Young"
    ],

    "noun.plural": [
      "People",
      "Folk",
      "Tribes",
      "Clans",
      "Nations",
      "Kingdoms",
      "Realms"
    ],

    "terrain": [
      "Valley",
      "Plains",
      "Highlands",
      "Coast",
      "Delta",
      "Steppes",
      "Woodlands"
    ]
  }
}
```

---

## 9. ArangoDB Integration

### 9.1 Grammar Storage

Grammars can be stored in ArangoDB for dynamic updates:

```
Document Collections:
├── tracery_grammars     # Grammar definitions (versioned)
├── culture_voices       # Culture voice profiles
└── narrative_cache      # Cached narrative expansions (optional)

Edge Collections:
├── culture_uses_voice   # Culture → CultureVoiceProfile
└── grammar_supersedes   # Grammar version succession
```

### 9.2 Event Payload Extension

Events can optionally store narrative metadata:

```json
{
  "eventType": "SettlementFounded",
  "tick": 12500000,
  "payload": {
    "settlementId": "settlement_riverdale",
    "foundedBy": "culture_human_river",
    "_narrative": {
      "grammarId": "event-culture-settlement",
      "grammarVersion": 2,
      "seedHash": "abc123..."
    }
  }
}
```

---

## 10. Performance Considerations

### 10.1 Caching Strategy

```csharp
public interface INarrativeCache
{
    /// <summary>
    /// Get cached narrative if available and grammar version matches.
    /// </summary>
    string? GetCached(
        string entityId,
        string grammarId,
        int grammarVersion,
        TracerySeed seed);

    /// <summary>
    /// Cache a generated narrative.
    /// </summary>
    void Cache(
        string entityId,
        string grammarId,
        int grammarVersion,
        TracerySeed seed,
        string text,
        TimeSpan? expiry = null);
}
```

### 10.2 Lazy Generation

Narratives are generated on-demand, not stored with events:

- **Events store facts** (structured data)
- **Narratives are derived** (on read, optionally cached)
- **Re-generation is cheap** (deterministic seed)

---

## 11. Migration Path

### 11.1 Phase 1: Core Engine

1. Port .NET Tracery implementation to `SimWorld.Text.Tracery`
2. Add deterministic seeding support
3. Implement `ITraceryEngine` and `IGrammarRegistry`
4. Unit tests for grammar expansion

### 11.2 Phase 2: Name Composition

1. Create primordial name grammars
2. Implement `INameComposer`
3. Integrate with `IPrimordialNameGenerator` (RFC-004)
4. Integration tests with terrain/species naming

### 11.3 Phase 3: Event Narratives

1. Create event-type grammars for each domain layer
2. Implement `INarrativeRenderer`
3. Integrate with event viewer (RFC-014)
4. Add API endpoints

### 11.4 Phase 4: Culture Voices

1. Design voice profile schema
2. Implement `ICultureVoiceRegistry`
3. Create voice grammars for sample cultures
4. Multi-observer narrative comparison tests

---

## 12. Open Questions

1. **Grammar authoring UI** - Should Avalonia host include grammar editor?
2. **Localization** - Should grammars support multiple output languages?
3. **Grammar inheritance** - Can culture voices inherit from parent cultures?
4. **Real-time updates** - Hot-reload grammars without restart?

---

## 13. References

- **RFC-001**: Sim-World Architecture
- **RFC-002**: Event Sourcing & Hash Chain
- **RFC-003**: Multi-Script Language Evolution
- **RFC-004**: Canonical Time & Primordial Language
- **RFC-006**: Traceable Culture & Politics
- **RFC-010**: Cross-Layer Causality
- **RFC-014**: Avalonia Desktop Host
- **Tracery**: [tracery.io](https://tracery.io) - Kate Compton's grammar-based text generation
