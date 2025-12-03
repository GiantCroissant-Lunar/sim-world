# Technical Plan: Multi-Script Language Evolution System

**Feature Name**: Multi-Script Language Evolution System
**Based on Spec**: `.specify/specs/multi-script-language-evolution/spec.md`
**RFC Reference**: `docs/rfcs/003-multi-script-language-evolution.md`
**Created**: 2025-12-02
**Status**: Draft

---

## 1. Technical Approach

### 1.1 Architecture Overview

The Multi-Script Language Evolution System follows Sim-World's layered architecture:

```
┌─────────────────────────────────────────────────────────────┐
│                     Domain Layer 10: LANGUAGE                │
├─────────────────────────────────────────────────────────────┤
│  ECS Systems (Behavior)                                      │
│  ├── LanguageEvolutionSystem                                 │
│  ├── SoundChangeSystem                                       │
│  ├── LexemeGenerationSystem                                  │
│  ├── ScriptReformSystem                                      │
│  └── OrthographySystem                                       │
├─────────────────────────────────────────────────────────────┤
│  Contracts (Abstractions)                                    │
│  ├── ILanguageRepository                                     │
│  ├── ILexemeRepository                                       │
│  ├── ISoundChangeEngine                                      │
│  ├── ICjkScriptGenerator                                     │
│  └── IScriptReformEngine                                     │
├─────────────────────────────────────────────────────────────┤
│  Storage Adapters                                            │
│  ├── ArangoLanguageRepository                                │
│  ├── ArangoLexemeRepository                                  │
│  └── Graph Traversal (Etymology, Cognates)                   │
├─────────────────────────────────────────────────────────────┤
│  Event Sourcing                                              │
│  ├── LanguageSplitEvent                                      │
│  ├── SoundShiftEvent                                         │
│  ├── ScriptReformEvent                                       │
│  └── LexemeCreatedEvent                                      │
└─────────────────────────────────────────────────────────────┘
```

### 1.2 Three-Layer Data Model

**Layer 1: Lexemes** (Abstract Meanings)

- Language-independent semantic units
- Abstract phonology (input to sound changes)
- Semantic field and part of speech
- Etymology relationships

**Layer 2: Orthography** (Script-Specific Forms)

- **OrthForms**: Latin-style alphabetic representations
- **Glyphs**: CJK-style logographic characters
- Both link back to lexemes
- Independent evolution paths

**Layer 3: Surface Realization**

- OrthForm.Surface: Rendered spelling
- OrthForm.IPA: Pronunciation
- Glyph.GlyphCode: Unicode PUA assignment

### 1.3 Technology Choices

| Component             | Technology                     | Rationale                                  |
| --------------------- | ------------------------------ | ------------------------------------------ |
| **ECS Framework**     | Arch ECS                       | Sim-world standard, component-driven       |
| **Graph Database**    | ArangoDB                       | Native graph support for etymology/descent |
| **Policy Engine**     | Microsoft.RulesEngine          | Dynamic rule evaluation for sound changes  |
| **Hashing**           | SHA256                         | Consistent with RFC-002 hash chain         |
| **Serialization**     | System.Text.Json               | Sim-world standard                         |
| **Schema Generation** | QuickType                      | Generate DTOs from JSON Schema             |
| **Pattern Matching**  | System.Text.RegularExpressions | Sound change rule matching                 |

### 1.4 Key Design Decisions

#### Decision 1: Lexeme vs OrthForm Separation

**Choice**: Separate lexeme (meaning) from orthography (writing)
**Rationale**: Enables same word to exist in multiple scripts without duplication
**Alternative Rejected**: Store script forms directly on lexeme (too rigid)

#### Decision 2: Graph-Based Etymology

**Choice**: Use ArangoDB edges for etymology relationships
**Rationale**: Enables efficient traversal, natural representation of language trees
**Alternative Rejected**: Store parent IDs only (harder to query)

#### Decision 3: Deterministic Glyph Codes

**Choice**: Hash-based PUA assignment using worldId + scriptId + lexemeId
**Rationale**: Stable codes across saves, no collision risk, reproducible
**Alternative Rejected**: Sequential assignment (not deterministic)

#### Decision 4: Regex-Based Sound Changes

**Choice**: Convert linguistic notation to regex patterns
**Rationale**: Flexible, well-tested, supports lookahead/lookbehind
**Alternative Rejected**: Custom parser (reinventing wheel)

#### Decision 5: ECS Systems for Evolution

**Choice**: Separate systems for sound changes, script reform, lexeme generation
**Rationale**: Single responsibility, parallelizable, testable
**Alternative Rejected**: Monolithic language system (too complex)

---

## 2. Implementation Phases

### Phase 1: Foundation - Schemas & Contracts (5-7 days)

**Goal**: Define data models and interfaces

**Tasks**:

1. Create JSON Schemas

   - `language.schema.json` - Language entity with phoneme inventory
   - `lexeme.schema.json` - Lexeme with abstract phonology and etymology
   - `orthform.schema.json` - Latin-style surface forms
   - `glyph.schema.json` - CJK-style glyphs with radicals
   - `sound-change-rule.schema.json` - Sound change definitions

2. Generate C# DTOs

   - Run QuickType: `task generate-dtos`
   - Verify generated code compiles

3. Create Contracts (Interfaces)

   - `ILanguageRepository` - CRUD for languages
   - `ILexemeRepository` - CRUD for lexemes
   - `ISoundChangeEngine` - Apply sound changes
   - `ICjkScriptGenerator` - Generate glyphs
   - `IScriptReformEngine` - Script simplification
   - `IEtymologyService` - Query etymology chains

4. Define Event Schemas
   - `language-split.event.schema.json`
   - `sound-shift.event.schema.json`
   - `script-reform.event.schema.json`
   - `lexeme-created.event.schema.json`

**Complexity**: Medium
**Dependencies**: None
**Output**: Schemas, DTOs, Interfaces

---

### Phase 2: Sound Change Engine (4-6 days)

**Goal**: Implement rule-based phonological transformations

**Tasks**:

1. Implement `SoundChangeRule` model

   - Pattern, Replacement, Environment (before/after)
   - Probability, RequiredEra, RequiredFamily

2. Implement `SoundChangeEngine`

   - `ApplyRule(input, rule)` - Apply single rule
   - `ApplyRuleSet(input, rules)` - Apply sequence
   - `BuildPattern(rule)` - Convert linguistic notation to regex
   - `ConvertNotation(notation)` - Map V → vowels, C → consonants

3. Pattern Matching

   - Support lookahead/lookbehind for environments
   - Support character classes `[ie]` for front vowels
   - Support word boundaries `#`
   - Support special symbols (V, C, N)

4. Probabilistic Application

   - Use `rule.Probability` for random application
   - Seed-based randomness for determinism

5. Unit Tests
   - Test common sound changes (palatalization, lenition, etc.)
   - Test environment matching (before/after)
   - Test probability application
   - Test edge cases (empty input, no match)

**Complexity**: Medium-High
**Dependencies**: Phase 1 (schemas)
**Output**: `SoundChangeEngine`, unit tests

---

### Phase 3: CJK Script Generator (5-7 days)

**Goal**: Generate logographic glyphs with radicals and phonetics

**Tasks**:

1. Define Radical System

   - `Radical` model (Id, Name, Unicode, SemanticField, StrokeCount, Position)
   - Standard radicals (WATER, PERSON, TREE, FIRE, EARTH, etc.)
   - Map SemanticField → Radical

2. Implement `CjkScriptGenerator`

   - `GenerateGlyph(lexeme, scriptId, worldId, style, tick)`
   - `SimplifyGlyph(original, targetStrokes, tick)`
   - `GenerateStableGlyphCode(lexemeId, scriptId, worldId)` - Hash-based PUA

3. Glyph Composition

   - Select radical based on semantic field
   - Generate phonetic component from abstract phonology
   - Calculate stroke count (radical + phonetic)
   - Assign stable PUA code (U+E000 to U+F8FF range)

4. Glyph Styles

   - Support Oracle, Seal, Clerical, Regular, Simplified
   - Different stroke count estimates per style

5. Unit Tests
   - Test radical selection for each semantic field
   - Test PUA code stability (same inputs → same code)
   - Test PUA collision avoidance (different inputs → different codes)
   - Test stroke count calculation

**Complexity**: High
**Dependencies**: Phase 1 (schemas)
**Output**: `CjkScriptGenerator`, unit tests

---

### Phase 4: ArangoDB Storage Layer (5-7 days)

**Goal**: Implement graph database persistence

**Tasks**:

1. Define ArangoDB Collections

   - **Document Collections**:
     - `languages` - Language entities
     - `lexemes` - Lexeme entries
     - `orthforms` - Latin-style forms
     - `glyphs` - CJK-style characters
     - `sound_change_rules` - Rule definitions
   - **Edge Collections**:
     - `lexeme_derives_from` - Etymology edges
     - `language_descends` - Language family tree
     - `orthform_of` - Lexeme → OrthForm relationship
     - `glyph_evolves_from` - Script reform edges

2. Create Database Initialization Script

   - `scripts/init-language-collections.aql`
   - Create collections, indexes, graph definitions

3. Implement Repository Adapters

   - `ArangoLanguageRepository : ILanguageRepository`
   - `ArangoLexemeRepository : ILexemeRepository`
   - CRUD operations for all entities

4. Implement Etymology Service

   - `ArangoEtymologyService : IEtymologyService`
   - `GetEtymologyChain(lexemeId)` - Traverse derives_from edges
   - `FindCognates(protoLexemeId)` - Find all descendants
   - AQL query generation for graph traversal

5. Indexes

   - `languages`: Index on `_key`, `family`, `parentLanguageId`
   - `lexemes`: Index on `_key`, `languageId`, `gloss`
   - `orthforms`: Index on `lexemeId`, `scriptId`
   - `glyphs`: Index on `lexemeId`, `scriptId`

6. Integration Tests
   - Test CRUD operations
   - Test graph traversal (etymology chains)
   - Test cognate finding
   - Test referential integrity

**Complexity**: High
**Dependencies**: Phase 1 (schemas, interfaces)
**Output**: Repository implementations, AQL queries, integration tests

---

### Phase 5: ECS Systems (6-8 days)

**Goal**: Implement behavior systems for language evolution

**Tasks**:

1. **LanguageEvolutionSystem**

   - Entry point for language evolution tick
   - Evaluates Microsoft.RulesEngine policies
   - Triggers sub-systems based on policy results

2. **LanguageSplitSystem**

   - Handles language divergence
   - Creates daughter language
   - Copies lexemes from parent to daughter
   - Emits `LanguageSplitEvent`

3. **SoundChangeSystem**

   - Applies sound change rules to language
   - Loads rules from `sound_change_rules` collection
   - Updates affected lexemes
   - Emits `SoundShiftEvent` with examples

4. **LexemeGenerationSystem**

   - Creates new lexemes (derivation, compounding)
   - Sets etymology links
   - Emits `LexemeCreatedEvent`

5. **OrthographySystem**

   - Generates OrthForms from lexemes
   - Applies orthographic rules
   - Generates Glyphs using `CjkScriptGenerator`

6. **ScriptReformSystem**

   - Triggers script simplification
   - Creates simplified glyphs
   - Links to pre-reform versions
   - Emits `ScriptReformEvent`

7. ECS Components (Data-Only Structs)

   - `LanguageComponent` - Language state
   - `LexiconComponent` - List of lexeme IDs
   - `SoundChangeStateComponent` - Current sound change era

8. Unit Tests
   - Test each system in isolation
   - Mock repositories and engines
   - Verify event emission
   - Verify hash chain integrity

**Complexity**: High
**Dependencies**: Phase 2 (sound engine), Phase 3 (glyph gen), Phase 4 (storage)
**Output**: ECS systems, components, unit tests

---

### Phase 6: Policy Integration (3-5 days)

**Goal**: Integrate Microsoft.RulesEngine for dynamic evolution

**Tasks**:

1. Define Policy Rules

   - `language-evolution-policies.json`
   - Rules for sound shift triggers
   - Rules for script reform triggers
   - Rules for language split conditions

2. Policy Examples

   - "Elvish Classical Sound Shift" - Apply palatalization
   - "Script Simplification Threshold" - Trigger reform if stroke count > 12 and literacy < 30%
   - "Language Split Condition" - Split if geographic separation > 500km and years > 200

3. Integrate RulesEngine

   - Load policies in `LanguageEvolutionSystem`
   - Evaluate on each language evolution tick
   - Execute actions based on policy results

4. Unit Tests
   - Test policy evaluation with mock inputs
   - Verify correct system triggered
   - Test policy composition (multiple rules)

**Complexity**: Medium
**Dependencies**: Phase 5 (ECS systems)
**Output**: Policy definitions, RulesEngine integration, tests

---

### Phase 7: Event Sourcing Integration (4-6 days)

**Goal**: Ensure all language changes emit events with hash chain integrity

**Tasks**:

1. Define Event Payloads

   - `LanguageSplitPayload` - Parent ID, reason, inherited lexeme count
   - `SoundShiftPayload` - Rule ID, pattern, affected lexemes, examples
   - `ScriptReformPayload` - Reform name, type, affected glyphs, statistics
   - `LexemeCreatedPayload` - Lexeme details, etymology, compound components

2. Implement Event Emitters

   - Each system emits events via `IEventStore.AppendEventAsync`
   - Events include tick, entityId, payload, hash, previousHash
   - Events maintain causal chain (causalEventId, causalChainId)

3. Event Replay Support

   - Implement projectors for each event type
   - `LanguageSplitProjector` - Recreate language entities
   - `SoundShiftProjector` - Reapply sound changes
   - `ScriptReformProjector` - Recreate glyphs
   - `LexemeCreatedProjector` - Recreate lexemes

4. Hash Chain Verification

   - Verify event hash matches computed hash
   - Verify previousHash references are correct
   - Verify no breaks in chain

5. Integration Tests
   - Test event emission from each system
   - Test event replay rebuilds correct state
   - Test hash chain integrity
   - Test causal chain tracking

**Complexity**: Medium-High
**Dependencies**: Phase 5 (ECS systems), RFC-002 (event store)
**Output**: Event emitters, projectors, integration tests

---

### Phase 8: UI Queries & Testing (3-5 days)

**Goal**: Provide query APIs for UI and comprehensive testing

**Tasks**:

1. Query APIs

   - `GetEtymologyChain(lexemeId)` - Full derivation path
   - `FindCognates(protoLexemeId)` - Related words across languages
   - `GetMultiScriptForms(lexemeId)` - All orthforms and glyphs
   - `GetLanguageFamily(languageId)` - Language tree

2. AQL Query Optimization

   - Use graph traversal for etymology
   - Use indexes for cognate finding
   - Cache frequently accessed data

3. Oracle Tests

   - Canonical test data for etymology chains
   - Verify query results against oracle
   - Test edge cases (orphaned lexemes, circular refs)

4. End-to-End Tests
   - Create proto-language → Split → Apply sound changes → Reform script
   - Verify full workflow produces expected state
   - Verify all events emitted correctly

**Complexity**: Medium
**Dependencies**: All previous phases
**Output**: Query APIs, oracle tests, E2E tests

---

## 3. Data Models

### 3.1 Core Entities

#### Language

```csharp
public record Language
{
    public string Id { get; init; }                      // lang_proto_elvish
    public string Name { get; init; }                    // "Proto-Elvish"
    public string Family { get; init; }                  // "Elvish"
    public string? ParentLanguageId { get; init; }       // null for proto-languages
    public int BranchTick { get; init; }                 // When it split

    // Phonology
    public PhonemeInventory Phonemes { get; init; }
    public List<SyllableTemplate> SyllableTemplates { get; init; }

    // Current state
    public List<string> LexemeIds { get; init; }         // Words in this language
    public List<string> ScriptIds { get; init; }         // Scripts used

    // Metadata
    public string? CultureId { get; init; }              // Primary culture
    public LanguageStatus Status { get; init; }          // Living, Extinct, etc.
}

public record PhonemeInventory(
    List<string> Consonants,
    List<string> Vowels,
    List<string> Diphthongs
);

public record SyllableTemplate(
    string Pattern,        // "CVC", "CV", "CVCC"
    float Weight           // Probability
);

public enum LanguageStatus
{
    Living, Endangered, Extinct, Liturgical, Constructed
}
```

#### Lexeme

```csharp
public record Lexeme
{
    public string Id { get; init; }                      // lex_river_proto_001
    public string LanguageId { get; init; }              // lang_proto_elvish

    // Semantics
    public string Gloss { get; init; }                   // "river"
    public SemanticField SemanticField { get; init; }    // WATER
    public PartOfSpeech PartOfSpeech { get; init; }      // NOUN

    // Phonology
    public string AbstractPhonology { get; init; }       // "lin"

    // Etymology
    public string? EtymologyId { get; init; }            // Parent lexeme or primordial

    // Compound tracking
    public List<string>? CompoundComponents { get; init; }  // For compound words

    // Evolution tracking
    public int CreatedTick { get; init; }
    public List<string> DerivationHistory { get; init; } // Sound change IDs applied

    // Related forms
    public List<string> OrthFormIds { get; init; }       // Latin forms
    public List<string> GlyphIds { get; init; }          // CJK forms
}

public enum SemanticField
{
    WATER, EARTH, FIRE, AIR, LIFE, DEATH, PERSON, ANIMAL, PLANT,
    BODY, FOOD, TOOL, WEAPON, BUILDING, ABSTRACT, EMOTION, ACTION,
    QUANTITY, QUALITY, TIME, SPACE, SOCIETY, RELIGION, MAGIC
}

public enum PartOfSpeech
{
    NOUN, VERB, ADJECTIVE, ADVERB, PRONOUN, PREPOSITION,
    CONJUNCTION, INTERJECTION, DETERMINER, NUMERAL, PARTICLE
}
```

#### OrthForm (Latin-Style)

```csharp
public record OrthForm
{
    public string Id { get; init; }                      // orth_river_latin_001
    public string LexemeId { get; init; }                // lex_river_proto_001
    public string ScriptId { get; init; }                // "latin", "runic"

    // Surface form
    public string Surface { get; init; }                 // "linvaar"

    // Derivation
    public List<string> DerivationChain { get; init; }   // Sound change IDs
    public int CreatedTick { get; init; }

    // Pronunciation
    public string? IPA { get; init; }                    // /linva:r/
}
```

#### Glyph (CJK-Style)

```csharp
public record Glyph
{
    public string Id { get; init; }                      // glyph_river_cjk_001
    public string LexemeId { get; init; }                // lex_river_proto_001
    public string ScriptId { get; init; }                // "cjk_elvish"

    // Character composition
    public string Radical { get; init; }                 // "WATER" (氵)
    public string? PhoneticComponent { get; init; }      // "LIN"
    public List<string> Components { get; init; }        // Sub-parts

    // Encoding
    public string GlyphCode { get; init; }               // "U+E001" (PUA)
    public int StrokeCount { get; init; }                // 8

    // Evolution
    public string? SimplifiedFrom { get; init; }         // Pre-reform glyph ID
    public int CreatedTick { get; init; }
    public GlyphStyle Style { get; init; }               // Regular, Simplified, etc.
}

public enum GlyphStyle
{
    Oracle, Seal, Clerical, Regular, Running, Cursive, Simplified
}
```

#### SoundChangeRule

```csharp
public record SoundChangeRule
{
    public string Id { get; init; }                      // rule_palatalization_001
    public string Name { get; init; }                    // "Palatalization"

    // Pattern matching
    public string Pattern { get; init; }                 // "k"
    public string Replacement { get; init; }             // "tʃ"
    public string? EnvironmentBefore { get; init; }      // null
    public string? EnvironmentAfter { get; init; }       // "[ie]"

    // Conditions
    public string? RequiredEra { get; init; }            // "Classical"
    public string? RequiredFamily { get; init; }         // "Elvish"
    public float Probability { get; init; }              // 1.0 = always

    // Notation
    public string Notation =>
        $"{Pattern} → {Replacement} / {EnvironmentBefore ?? "_"}_{EnvironmentAfter ?? ""}";
}
```

### 3.2 Graph Relationships

**Edge Collections:**

1. **lexeme_derives_from** (Lexeme → Lexeme)

   - Etymology tracking
   - Properties: `soundChangesApplied`, `createdTick`

2. **language_descends** (Language → Language)

   - Language family tree
   - Properties: `branchTick`, `divergenceReason`

3. **orthform_of** (OrthForm → Lexeme)

   - Links surface forms to meanings
   - Properties: `scriptId`

4. **glyph_evolves_from** (Glyph → Glyph)
   - Script reform tracking
   - Properties: `reformTick`, `strokeReduction`

### 3.3 Event Payloads

#### LanguageSplitEvent

```json
{
  "eventType": "LanguageSplit",
  "domainLayer": "Language",
  "entityType": "Language",
  "entityId": "lang_classical_elvish",
  "tick": 50000,
  "payload": {
    "parentLanguageId": "lang_proto_elvish",
    "splitReason": "GeographicIsolation",
    "initialDivergence": 0.15,
    "inheritedLexemeCount": 2847,
    "inheritedPhonemes": {
      "consonants": ["p", "t", "k", "m", "n", "l", "r", "s"],
      "vowels": ["a", "e", "i", "o", "u"]
    }
  }
}
```

#### SoundShiftEvent

```json
{
  "eventType": "SoundShift",
  "domainLayer": "Language",
  "entityType": "Language",
  "entityId": "lang_modern_elvish",
  "tick": 75000,
  "payload": {
    "ruleId": "ELV_SHIFT_05",
    "pattern": "k → tʃ / _[ie]",
    "affectedLexemeCount": 147,
    "examples": [
      { "lexemeId": "lex_king_001", "before": "kino", "after": "tʃino" },
      { "lexemeId": "lex_keep_001", "before": "kep", "after": "tʃep" }
    ]
  }
}
```

#### ScriptReformEvent

```json
{
  "eventType": "ScriptReform",
  "domainLayer": "Language",
  "entityType": "Script",
  "entityId": "script_cjk_elvish",
  "tick": 80000,
  "payload": {
    "reformName": "Imperial Simplification Edict",
    "reformType": "Simplification",
    "affectedGlyphCount": 1247,
    "averageStrokeReduction": 4.2,
    "reason": "Improve literacy rate",
    "exampleChanges": [
      {
        "lexemeId": "lex_river_001",
        "oldGlyphCode": "U+E001",
        "newGlyphCode": "U+E101",
        "oldStrokes": 12,
        "newStrokes": 7,
        "rule": "Simplified water radical + reduced phonetic"
      }
    ]
  }
}
```

#### LexemeCreatedEvent

```json
{
  "eventType": "LexemeCreated",
  "domainLayer": "Language",
  "entityType": "Lexeme",
  "entityId": "lex_royal_canal_001",
  "tick": 85000,
  "payload": {
    "languageId": "lang_modern_elvish",
    "gloss": "royal canal",
    "abstractPhonology": "tʃinolvar",
    "semanticField": "WATER",
    "partOfSpeech": "NOUN",
    "creationType": "Compound",
    "compoundComponents": ["lex_king_001", "lex_river_001"],
    "etymologyId": null
  }
}
```

---

## 4. Integration Points

### 4.1 Contracts Layer

**Project**: `project/contracts/SimWorld.Abstractions/`

**New Namespaces**:

- `SimWorld.Abstractions.Language` - Core interfaces
- `SimWorld.Abstractions.Language.Events` - Event definitions
- `SimWorld.Abstractions.Language.Models` - Domain models (from generated DTOs)

**Key Interfaces**:

```csharp
namespace SimWorld.Abstractions.Language;

public interface ILanguageRepository
{
    Task<Language?> GetAsync(string id, CancellationToken ct = default);
    Task<IReadOnlyList<Language>> GetByFamilyAsync(string family, CancellationToken ct = default);
    Task<Language> CreateAsync(Language language, CancellationToken ct = default);
    Task UpdateAsync(Language language, CancellationToken ct = default);
}

public interface ILexemeRepository
{
    Task<Lexeme?> GetAsync(string id, CancellationToken ct = default);
    Task<IReadOnlyList<Lexeme>> GetByLanguageAsync(string languageId, CancellationToken ct = default);
    Task<Lexeme> CreateAsync(Lexeme lexeme, CancellationToken ct = default);
    Task UpdateAsync(Lexeme lexeme, CancellationToken ct = default);
}

public interface ISoundChangeEngine
{
    string ApplyRule(string input, SoundChangeRule rule);
    string ApplyRuleSet(string input, IReadOnlyList<SoundChangeRule> rules);
    bool RuleMatches(string input, SoundChangeRule rule);
    IReadOnlyList<int> GetMatchPositions(string input, SoundChangeRule rule);
}

public interface ICjkScriptGenerator
{
    Glyph GenerateGlyph(Lexeme lexeme, string scriptId, string worldId, GlyphStyle style, int tick);
    Glyph SimplifyGlyph(Glyph original, int targetStrokes, int tick);
}

public interface IScriptReformEngine
{
    ScriptReformEvent GenerateSimplificationReform(string scriptId, int targetStrokeReduction, int tick);
    Task ApplyReformAsync(ScriptReformEvent reform, IEventStore events, CancellationToken ct = default);
}

public interface IEtymologyService
{
    Task<IReadOnlyList<EtymologyNode>> GetEtymologyChainAsync(string lexemeId, CancellationToken ct = default);
    Task<IReadOnlyList<Cognate>> FindCognatesAsync(string protoLexemeId, CancellationToken ct = default);
}
```

### 4.2 Plugin Implementation

**Project**: `project/plugins/SimWorld.Language/`

**Structure**:

```
SimWorld.Language/
├── Systems/                    # ECS Systems
│   ├── LanguageEvolutionSystem.cs
│   ├── LanguageSplitSystem.cs
│   ├── SoundChangeSystem.cs
│   ├── LexemeGenerationSystem.cs
│   ├── OrthographySystem.cs
│   └── ScriptReformSystem.cs
├── Components/                 # ECS Components
│   ├── LanguageComponent.cs
│   ├── LexiconComponent.cs
│   └── SoundChangeStateComponent.cs
├── Services/                   # Domain Services
│   ├── SoundChangeEngine.cs
│   ├── CjkScriptGenerator.cs
│   ├── ScriptReformEngine.cs
│   └── EtymologyService.cs
├── Policies/                   # RulesEngine Policies
│   └── language-evolution-policies.json
└── LanguagePlugin.cs           # Plugin registration
```

### 4.3 Storage Implementation

**Project**: `project/plugins/SimWorld.Storage.ArangoDB/`

**New Files**:

```
SimWorld.Storage.ArangoDB/
├── Repositories/
│   ├── ArangoLanguageRepository.cs
│   ├── ArangoLexemeRepository.cs
│   ├── ArangoOrthFormRepository.cs
│   ├── ArangoGlyphRepository.cs
│   └── ArangoEtymologyService.cs
├── Collections/
│   ├── Language.Collection.cs
│   ├── Lexeme.Collection.cs
│   ├── OrthForm.Collection.cs
│   └── Glyph.Collection.cs
└── scripts/
    └── init-language-collections.aql
```

### 4.4 Event Flow

**Domain Layer**: Language (Layer 10)

**Events Flow**:

```
Culture Events (Layer 7)
   ↓
Language Events (Layer 10)
   ↓
[No downstream layers - Language is terminal]
```

**Event Store Integration**:

```csharp
// Systems emit events via IEventStore
var @event = new WorldEvent
{
    Id = Guid.NewGuid().ToString(),
    WorldId = worldId,
    Tick = currentTick,
    EventType = "LanguageSplit",
    DomainLayer = "Language",
    EntityType = "Language",
    EntityId = daughterLanguage.Id,
    Payload = JsonSerializer.Serialize(payload),
    PreviousHash = lastEvent.Hash,
    Hash = HashComputer.ComputeHash(...),
    CausalEventId = parentCultureEvent?.Id,
    CausalChainId = parentCultureEvent?.CausalChainId ?? Guid.NewGuid().ToString()
};

await _eventStore.AppendEventAsync(@event, ct);
```

### 4.5 Dependencies on Other RFCs

**RFC-001**: World Architecture

- Uses `WorldEvent` structure
- Uses domain layer enumeration

**RFC-002**: Event Sourcing and Hash Chain

- Uses `IEventStore.AppendEventAsync`
- Uses `HashComputer` for event hashing
- Implements projectors for event replay

**RFC-004**: Primordial Language and Canonical Time

- `Lexeme.EtymologyId` can point to `primordial_lexemes` collection
- Early languages seed from `PrimordialLexeme.TrueForm`

---

## 5. Testing Strategy

### 5.1 Unit Tests

**Project**: `project/tests/SimWorld.Tests.Unit/Language/`

**Test Files**:

```
SimWorld.Tests.Unit/Language/
├── SoundChangeEngineTests.cs          # Sound change logic
├── CjkScriptGeneratorTests.cs         # Glyph generation
├── LanguageSplitSystemTests.cs        # Language splitting
├── SoundChangeSystemTests.cs          # Sound change application
├── ScriptReformSystemTests.cs         # Script simplification
└── EtymologyServiceTests.cs           # Etymology queries
```

**Test Scenarios**:

1. **SoundChangeEngineTests**

   - `ApplyRule_Palatalization_TransformsKToTʃBeforeFrontVowels`
   - `ApplyRule_Lenition_TransformsPToFBetweenVowels`
   - `ApplyRule_WithProbability_AppliesRandomly`
   - `BuildPattern_ConvertsLinguisticNotationToRegex`

2. **CjkScriptGeneratorTests**

   - `GenerateGlyph_ForWaterSemantic_UsesWaterRadical`
   - `GenerateStableGlyphCode_SameInputs_ProducesSameCode`
   - `GenerateStableGlyphCode_DifferentInputs_ProducesDifferentCodes`
   - `SimplifyGlyph_ReducesStrokeCount`

3. **LanguageSplitSystemTests**
   - `Split_CreatesChildLanguage_WithInheritedLexemes`
   - `Split_EmitsLanguageSplitEvent_WithCorrectPayload`
   - `Split_CreatesGraphEdge_ChildDescendsFromParent`

### 5.2 Integration Tests

**Project**: `project/tests/SimWorld.Tests.Integration/Language/`

**Test Files**:

```
SimWorld.Tests.Integration/Language/
├── LanguageRepositoryTests.cs         # ArangoDB CRUD
├── EtymologyGraphTests.cs             # Graph traversal
├── EventSourcingIntegrationTests.cs   # Event replay
└── EndToEndEvolutionTests.cs          # Full workflow
```

**Test Scenarios**:

1. **LanguageRepositoryTests**

   - `CreateLanguage_PersistsToArangoDB`
   - `GetByFamily_ReturnsAllLanguagesInFamily`
   - `UpdateLanguage_ModifiesExistingEntity`

2. **EtymologyGraphTests**

   - `GetEtymologyChain_TraversesDerivesFromEdges`
   - `FindCognates_ReturnsAllDescendantsOfProtoLexeme`
   - `GetLanguageFamily_TraversesDescendsEdges`

3. **EventSourcingIntegrationTests**
   - `LanguageSplitEvent_Replays_ReconstructsChildLanguage`
   - `SoundShiftEvent_Replays_ReappliesSoundChanges`
   - `EventChain_MaintainsHashChainIntegrity`

### 5.3 Oracle Tests

**Project**: `project/tests/SimWorld.Tests.Oracle/Language/`

**Purpose**: Verify query correctness against canonical test data

**Test Files**:

```
SimWorld.Tests.Oracle/Language/
├── EtymologyOracleTests.cs
├── CognateOracleTests.cs
└── Fixtures/
    └── etymology-test-data.json       # Canonical etymology chains
```

**Canonical Test Data**:

```json
{
  "testCase": "ProtoElvish_To_ModernElvish_River",
  "protoLexeme": {
    "id": "lex_river_proto",
    "form": "lin",
    "language": "Proto-Elvish"
  },
  "derivationChain": [
    {
      "lexemeId": "lex_river_classical",
      "form": "lin",
      "language": "Classical Elvish",
      "soundChange": null
    },
    {
      "lexemeId": "lex_river_modern",
      "form": "lin",
      "language": "Modern Elvish",
      "soundChange": null
    }
  ],
  "cognates": [
    {
      "language": "Silvan Elvish",
      "form": "linn",
      "soundChange": "Gemination"
    },
    { "language": "Drow Elvish", "form": "lyn", "soundChange": "Vowel Raising" }
  ]
}
```

### 5.4 End-to-End Tests

**Workflow Test**:

```csharp
[Fact]
public async Task CompleteLanguageEvolution_WorkflowTest()
{
    // 1. Create proto-language with 100 lexemes
    var protoLanguage = await CreateProtoLanguageAsync("Proto-Elvish", 100);

    // 2. Split into Classical Elvish
    var classicalElvish = await SplitLanguageAsync(protoLanguage, tick: 10000);
    Assert.Equal(100, classicalElvish.LexemeIds.Count);

    // 3. Apply palatalization sound change
    var soundShiftEvent = await ApplySoundChangeAsync(
        classicalElvish,
        rule: "k → tʃ / _[ie]",
        tick: 15000
    );
    Assert.True(soundShiftEvent.Payload.AffectedLexemeCount > 0);

    // 4. Generate CJK glyphs for all lexemes
    var glyphs = await GenerateGlyphsAsync(classicalElvish, scriptId: "cjk_elvish");
    Assert.Equal(100, glyphs.Count);

    // 5. Simplify script
    var reformEvent = await SimplifyScriptAsync(
        scriptId: "cjk_elvish",
        targetReduction: 4,
        tick: 20000
    );
    Assert.Equal(100, reformEvent.Payload.AffectedGlyphCount);

    // 6. Verify etymology chain
    var etymology = await _etymologyService.GetEtymologyChainAsync(
        classicalElvish.LexemeIds[0]
    );
    Assert.Equal(2, etymology.Count); // proto → classical

    // 7. Verify hash chain integrity
    var events = await _eventStore.GetEventsAsync(worldId);
    Assert.True(VerifyHashChain(events));
}
```

---

## 6. Performance Considerations

### 6.1 Sound Change Optimization

**Challenge**: Applying sound changes to 10,000+ lexemes per tick

**Solutions**:

1. **Batch Processing**: Process lexemes in batches of 1000
2. **Parallel Processing**: Use `Parallel.ForEach` for independent lexemes
3. **Regex Compilation**: Pre-compile regex patterns for reuse
4. **Early Exit**: Skip rules that don't match any lexeme

**Implementation**:

```csharp
public async Task ApplySoundChangeSetAsync(
    Language language,
    IReadOnlyList<SoundChangeRule> rules,
    CancellationToken ct)
{
    var lexemes = await _lexemeRepo.GetByLanguageAsync(language.Id, ct);

    // Pre-compile regex patterns
    var compiledRules = rules
        .Select(r => new CompiledSoundChangeRule(r))
        .ToList();

    // Batch process in parallel
    var batches = lexemes.Chunk(1000);
    await Parallel.ForEachAsync(batches, ct, async (batch, ct) =>
    {
        foreach (var lexeme in batch)
        {
            var newForm = lexeme.AbstractPhonology;
            foreach (var rule in compiledRules)
            {
                newForm = rule.Apply(newForm);
            }

            if (newForm != lexeme.AbstractPhonology)
            {
                await _lexemeRepo.UpdateAsync(
                    lexeme with { AbstractPhonology = newForm },
                    ct
                );
            }
        }
    });
}
```

### 6.2 Etymology Query Optimization

**Challenge**: Traversing 20+ generations in graph database

**Solutions**:

1. **Indexed Edges**: Ensure `_from` and `_to` are indexed on edge collections
2. **Depth Limiting**: Stop traversal at max depth (e.g., 50 generations)
3. **Result Caching**: Cache frequent etymology queries
4. **AQL Optimization**: Use graph traversal syntax, not nested FOR loops

**AQL Query**:

```aql
// Optimized etymology chain query
LET startLexeme = DOCUMENT("lexemes", @lexemeId)

FOR ancestor, edge, path IN 1..50 OUTBOUND startLexeme lexeme_derives_from
    OPTIONS { uniqueVertices: "global", bfs: true }
    RETURN {
        lexemeId: ancestor._key,
        form: ancestor.abstractPhonology,
        language: DOCUMENT("languages", ancestor.languageId).name,
        soundChanges: edge.soundChangesApplied,
        depth: LENGTH(path.edges)
    }
```

### 6.3 Glyph Code Generation

**Challenge**: Ensuring deterministic PUA assignment without collisions

**Solution**: Hash-based assignment with deterministic offset

**Implementation**:

```csharp
private static string GenerateStableGlyphCode(
    string lexemeId,
    string scriptId,
    string worldId)
{
    // Deterministic hash based on IDs
    var input = $"{worldId}:{scriptId}:{lexemeId}";
    var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));

    // Map to PUA range (U+E000 to U+F8FF = 6400 code points)
    var offset = BitConverter.ToUInt16(hashBytes, 0) % 6400;
    var codePoint = 0xE000 + offset;

    return $"U+{codePoint:X4}";
}
```

**Collision Probability**: ~0.001% for 1000 glyphs (birthday paradox)

---

## 7. Migration and Deployment

### 7.1 Database Migrations

**Initial Setup**:

```aql
// Create document collections
CREATE COLLECTION languages
CREATE COLLECTION lexemes
CREATE COLLECTION orthforms
CREATE COLLECTION glyphs
CREATE COLLECTION sound_change_rules

// Create edge collections
CREATE COLLECTION lexeme_derives_from EDGE
CREATE COLLECTION language_descends EDGE
CREATE COLLECTION orthform_of EDGE
CREATE COLLECTION glyph_evolves_from EDGE

// Create indexes
CREATE INDEX languages_family ON languages (family)
CREATE INDEX lexemes_language ON lexemes (languageId)
CREATE INDEX orthforms_lexeme ON orthforms (lexemeId)
CREATE INDEX glyphs_lexeme ON glyphs (lexemeId)

// Create graph
CREATE GRAPH language_graph
    EDGE DEFINITIONS
        lexeme_derives_from FROM lexemes TO lexemes
        language_descends FROM languages TO languages
        glyph_evolves_from FROM glyphs TO glyphs
```

### 7.2 Schema Versioning

**Schema Files** (in `project/schemas/language/`):

- `language.v1.schema.json`
- `lexeme.v1.schema.json`
- `orthform.v1.schema.json`
- `glyph.v1.schema.json`

**Version Tracking**:

```csharp
public record LanguageDto
{
    [JsonPropertyName("$schema")]
    public string Schema { get; init; } = "https://sim-world.local/schemas/language.v1.schema.json";

    // ... properties
}
```

### 7.3 Deployment Checklist

**Pre-Deployment**:

- [ ] All unit tests pass
- [ ] All integration tests pass
- [ ] Oracle tests pass
- [ ] Database migration scripts tested
- [ ] Performance benchmarks meet targets

**Deployment Steps**:

1. Run database migrations (`scripts/init-language-collections.aql`)
2. Deploy updated `SimWorld.Abstractions` contract assembly
3. Deploy `SimWorld.Language` plugin assembly
4. Deploy `SimWorld.Storage.ArangoDB` updates
5. Restart simulation engine
6. Verify health checks pass

**Post-Deployment**:

- [ ] Smoke test: Create proto-language
- [ ] Smoke test: Split language
- [ ] Smoke test: Apply sound change
- [ ] Smoke test: Query etymology
- [ ] Monitor event hash chain integrity

---

## 8. Open Questions & Risks

### 8.1 Open Questions

1. **Q**: Should phonemes be IPA strings or structured objects?

   - **Options**:
     - A) Strings: `["p", "t", "k"]` (simple, flexible)
     - B) Objects: `[{ symbol: "p", features: ["voiceless", "bilabial", "stop"] }]` (structured, queryable)
   - **Recommendation**: Start with strings (A), migrate to objects if needed

2. **Q**: How do we handle sound change rule conflicts?

   - **Example**: Two rules match same position - which applies first?
   - **Options**:
     - A) Rule priority field (explicit ordering)
     - B) Rule order in list (implicit ordering)
   - **Recommendation**: Rule order in list (B) - simpler, matches linguistic practice

3. **Q**: Should we support script mixing (kanji + hiragana)?
   - **Impact**: Increases complexity significantly
   - **Recommendation**: Out of scope for Phase 1, add in Phase 2 if needed

### 8.2 Risks

| Risk                        | Impact                           | Probability | Mitigation                                      |
| --------------------------- | -------------------------------- | ----------- | ----------------------------------------------- |
| **PUA Collision**           | High - breaks glyph system       | Low (<1%)   | Use 64-bit hash instead of 16-bit               |
| **Performance**             | Medium - slow simulation         | Medium      | Batch processing, parallel execution            |
| **Regex Complexity**        | Medium - incorrect sound changes | Medium      | Comprehensive unit tests, linguistic validation |
| **Graph Query Performance** | Medium - slow etymology queries  | Low         | Proper indexing, result caching                 |
| **Hash Chain Breaks**       | High - data integrity loss       | Low         | Thorough testing, validation on append          |

---

## 9. Success Metrics

### 9.1 Functional Metrics

- [ ] Can create 100+ languages per world without errors
- [ ] Can apply sound changes to 10,000 lexemes in < 100ms
- [ ] Can query 20-generation etymology chain in < 50ms
- [ ] Can generate 10,000 glyphs with zero collisions
- [ ] All events maintain hash chain integrity (zero breaks)

### 9.2 Code Quality Metrics

- [ ] 80%+ unit test coverage for language systems
- [ ] 100% integration test coverage for critical paths
- [ ] Zero compiler warnings
- [ ] All schemas validate against JSON Schema Draft 2020-12
- [ ] All generated DTOs compile without errors

### 9.3 Performance Benchmarks

| Operation                         | Target  | Measured |
| --------------------------------- | ------- | -------- |
| Apply sound change to 10K lexemes | < 100ms | TBD      |
| Query etymology (20 generations)  | < 50ms  | TBD      |
| Generate 1000 glyphs              | < 500ms | TBD      |
| Language split with 5000 lexemes  | < 200ms | TBD      |
| Script reform (1000 glyphs)       | < 300ms | TBD      |

---

## 10. Next Steps

### Immediate Actions

1. **Review Plan**: Get stakeholder approval on technical approach
2. **Create Task List**: Break down into actionable tasks (`/speckit.tasks`)
3. **Set Up Project Structure**: Create plugin and test projects
4. **Phase 1 Kickoff**: Begin schema development

### Phase 1 Deliverables (Week 1-2)

- [ ] JSON schemas for all domain models
- [ ] Generated C# DTOs (via QuickType)
- [ ] Contract interfaces (`ILanguageRepository`, `ISoundChangeEngine`, etc.)
- [ ] Event payload schemas
- [ ] Initial unit test structure

---

**Plan Status**: Ready for task breakdown
**Next Command**: `/speckit.tasks` to create actionable task list
