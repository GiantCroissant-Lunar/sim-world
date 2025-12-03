# RFC-021: Schema-Driven Domain Model Architecture

## Status: Draft

## Author: (Planning Document)

## Created: 2025-12-03

## Depends On: RFC-001, RFC-002, RFC-011

---

## 1. Overview

This RFC formalizes the **3-layer architecture** for domain model code generation in Sim-World, establishing patterns for JSON Schema → DTOs → Domain Models → Mapping, with automated code generation to reduce boilerplate and maintain consistency.

**Problem**: Currently, 100+ lines of manual mapping code exist per domain type (Language, Lexeme, Species, Culture, etc.), creating maintenance burden and drift between DTOs and domain models.

**Solution**: Formalize the schema-first pattern with:

- **Layer 1**: JSON Schema (source of truth)
- **Layer 2**: DTOs (QuickType-generated, mutable, serialization-focused)
- **Layer 3**: Domain Models (immutable records, rich behavior)
- **Layer 4**: Mappers (Mapperly-generated, bidirectional)

---

## 2. Core Concepts

### 2.1 The 3-Layer Separation

```
┌─────────────────────────────────────────────────────────────────┐
│                    JSON Schema (Source of Truth)                 │
│                  project/schemas/lexeme.schema.json              │
└────────────────────────────┬────────────────────────────────────┘
                             │ QuickType
                             ▼
┌─────────────────────────────────────────────────────────────────┐
│                  DTO (Serialization Layer)                       │
│           contracts/*/Generated/LexemeDto.cs                     │
│  • Mutable (set properties)                                      │
│  • JSON annotations ([JsonProperty])                             │
│  • System.Text.Json / Newtonsoft.Json                            │
│  • Cross-language (TypeScript, Python via QuickType)             │
└────────────────────────────┬────────────────────────────────────┘
                             │ Mapperly
                             ▼
┌─────────────────────────────────────────────────────────────────┐
│               Domain Model (Business Logic Layer)                │
│          contracts/*/Models/Lexeme.cs                            │
│  • Immutable (init properties, records)                          │
│  • Rich behavior (computed properties, methods)                  │
│  • Domain validation                                             │
│  • Strongly-typed value objects (CanonicalTick, etc.)            │
└─────────────────────────────────────────────────────────────────┘
```

**Why separate layers?**

| Concern            | DTO                                | Domain Model                            |
| ------------------ | ---------------------------------- | --------------------------------------- |
| **Purpose**        | Data transfer, serialization       | Business logic, validation              |
| **Mutability**     | Mutable (for deserialization)      | Immutable (for safety)                  |
| **Dependencies**   | Newtonsoft.Json / System.Text.Json | Domain primitives (CanonicalTick, etc.) |
| **Generation**     | 100% generated (QuickType)         | Hybrid (generated + partial classes)    |
| **Cross-language** | Yes (TypeScript, Python)           | No (C#-specific)                        |

### 2.2 Why Automated Mapping?

**Current state** (manual mapping in `LanguageMappings.cs`):

```csharp
// 100+ lines of boring, error-prone code
public static Language ToDomain(this LanguageDto dto)
{
    if (dto is null) throw new ArgumentNullException(nameof(dto));
    if (dto.Phonemes is null) throw new ArgumentNullException(nameof(dto.Phonemes));

    var phonemes = new PhonemeInventory
    {
        Consonants = dto.Phonemes.Consonants ?? Array.Empty<string>(),
        Vowels = dto.Phonemes.Vowels ?? Array.Empty<string>(),
        Diphthongs = dto.Phonemes.Diphthongs ?? Array.Empty<string>()
    };

    var templates = (dto.SyllableTemplates ?? Array.Empty<Something>())
        .Select(s => new SyllableTemplate
        {
            Pattern = s.Pattern,
            Weight = s.Weight
        })
        .ToArray();

    return new Language
    {
        Id = dto.Id,
        Name = dto.Name,
        // ... 50+ more lines ...
    };
}
```

**Problems**:

- Tedious to write
- Error-prone (forget a field? Silent bug)
- Drift (add field to DTO, forget to map it)
- No compile-time safety for field names
- Hard to maintain

**With Mapperly**:

```csharp
[Mapper]
public partial class LanguageMapper
{
    // Mapperly generates 100+ lines of mapping code automatically!
    public partial Language ToDomain(LanguageDto dto);

    // Only write custom logic for special cases
    private CanonicalTick MapTick(long tick) => CanonicalTick.FromLong(tick);
}
```

---

## 3. Architecture

### 3.1 File Locations

```
project/
├── schemas/                         # Layer 1: Source of Truth
│   ├── language/
│   │   ├── lexeme.schema.json       # ← Single source of truth
│   │   └── language.schema.json
│   └── world-event.schema.json
│
├── contracts/SimWorld.Abstractions/
│   ├── Generated/                   # Layer 2: DTOs (QuickType)
│   │   └── Language/
│   │       ├── LexemeDto.cs         # ← Generated (DO NOT EDIT)
│   │       └── LanguageDto.cs
│   │
│   ├── Language/
│   │   ├── Models/                  # Layer 3: Domain Models
│   │   │   ├── Lexeme.cs            # ← Hand-written (rich behavior)
│   │   │   └── Language.cs
│   │   │
│   │   └── Mapping/                 # Layer 4: Mappers (Mapperly)
│   │       ├── LexemeMapper.cs      # ← Partial class (custom logic)
│   │       └── LanguageMapper.cs    # ← Mapperly generates rest
│   │
│   └── ILanguageModelMapper.cs
│
└── scripts/
    └── generate-dtos.ps1            # QuickType automation
```

### 3.2 Layer 1: JSON Schema (Source of Truth)

**Convention**: All schemas live in `project/schemas/`

```json
// project/schemas/language/lexeme.schema.json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "$id": "https://sim-world.local/schemas/lexeme/v1.schema.json",
  "title": "Lexeme",
  "version": "1.0.0",
  "type": "object",
  "required": ["id", "languageId", "gloss", "abstractPhonology", "createdTick"],
  "properties": {
    "id": {
      "type": "string",
      "description": "Unique identifier (e.g., 'lex_river_proto_001')"
    },
    "languageId": {
      "type": "string",
      "description": "Language this lexeme belongs to"
    },
    "gloss": {
      "type": "string",
      "minLength": 1,
      "maxLength": 200,
      "description": "Meaning (e.g., 'river')"
    },
    "abstractPhonology": {
      "type": "string",
      "pattern": "^[a-zɾʃʒθðŋɲjwxaeiouáéíóú]+$",
      "description": "Language-independent phonological form"
    },
    "createdTick": {
      "type": "integer",
      "minimum": 0,
      "description": "Simulation tick when created"
    }
  }
}
```

### 3.3 Layer 2: DTOs (QuickType-Generated)

**Generation**: Run `task generate-dtos` (PowerShell script using QuickType)

```csharp
// contracts/SimWorld.Abstractions/Generated/Language/LexemeDto.cs
// <auto-generated />
// DO NOT EDIT - Generated by QuickType from lexeme.schema.json

namespace SimWorld.Abstractions.Generated;

using Newtonsoft.Json;

/// <summary>
/// A lexeme entry with abstract phonology, semantics, and etymology tracking
/// </summary>
public partial class LexemeDto
{
    [JsonProperty("id")]
    public string Id { get; set; }  // ← Mutable for JSON deserialization

    [JsonProperty("languageId")]
    public string LanguageId { get; set; }

    [JsonProperty("gloss")]
    public string Gloss { get; set; }

    [JsonProperty("abstractPhonology")]
    public string AbstractPhonology { get; set; }

    [JsonProperty("createdTick")]
    public long CreatedTick { get; set; }
}
```

**Key characteristics**:

- ✅ Mutable (`set` properties) - required for JSON deserialization
- ✅ JSON attributes (`[JsonProperty]`) - serialization metadata
- ✅ No domain logic - pure data container
- ✅ Cross-language - same schema generates TypeScript/Python
- ⚠️ **NEVER EDIT** - regenerated on every `task generate-dtos`

### 3.4 Layer 3: Domain Models (Hand-Written)

**Convention**: Live in `contracts/*/Models/`

```csharp
// contracts/SimWorld.Abstractions/Language/Models/Lexeme.cs

namespace SimWorld.Abstractions.Language.Models;

using SimWorld.Abstractions.Time;

/// <summary>
/// Domain model for a lexeme with rich behavior and validation.
/// </summary>
public sealed record Lexeme
{
    // Properties match DTO but with domain types
    public required string Id { get; init; }
    public required string LanguageId { get; init; }
    public required string Gloss { get; init; }
    public required string AbstractPhonology { get; init; }

    // ← Domain-specific types (not in DTO)
    public required CanonicalTick CreatedTick { get; init; }

    public required SemanticField SemanticField { get; init; }
    public required PartOfSpeech PartOfSpeech { get; init; }

    // ← Rich domain behavior (not in DTO)
    public bool IsCompound => CompoundComponents is { Count: >= 2 };

    public bool IsAbstractPhonologyValid =>
        !string.IsNullOrWhiteSpace(AbstractPhonology) &&
        AbstractPhonologyPattern.IsMatch(AbstractPhonology);

    private static readonly Regex AbstractPhonologyPattern = new(
        @"^[a-zɾʃʒθðŋɲjwxaeiouáéíóú]+$",
        RegexOptions.Compiled);
}
```

**Key characteristics**:

- ✅ Immutable (`init` properties, `record` type)
- ✅ Rich behavior (computed properties, validation)
- ✅ Domain-specific types (`CanonicalTick`, enums, value objects)
- ✅ Hand-written (can add methods, partial classes)

### 3.5 Layer 4: Mappers (Mapperly-Generated)

**Convention**: Live in `contracts/*/Mapping/`

```csharp
// contracts/SimWorld.Abstractions/Language/Mapping/LexemeMapper.cs

using Riok.Mapperly.Abstractions;
using SimWorld.Abstractions.Generated;
using SimWorld.Abstractions.Language.Models;

namespace SimWorld.Abstractions.Language.Mapping;

[Mapper]
public partial class LexemeMapper
{
    // ← Mapperly auto-generates implementation at compile-time!
    public partial Lexeme ToDomain(LexemeDto dto);
    public partial LexemeDto ToDto(Lexeme domain);

    // ← Custom mapping for CanonicalTick
    private CanonicalTick MapTick(long tick) => CanonicalTick.FromLong(tick);
    private long MapTick(CanonicalTick tick) => tick.Value;

    // ← Custom mapping for enums (if DTO has string, domain has enum)
    [MapEnum(MappingStrategy.ByName)]
    private SemanticField MapSemanticField(string field) =>
        Enum.Parse<SemanticField>(field);
}
```

**How Mapperly works**:

1. At **compile-time**, Mapperly source generator reads `[Mapper]` attribute
2. Generates mapping code in `obj/` directory
3. Matches properties by name (configurable)
4. Uses custom methods for special cases (`MapTick`)
5. Compile-time safety - missing properties = compiler error

**Generated code** (conceptual, in `obj/`):

```csharp
// Mapperly generates this automatically:
public partial class LexemeMapper
{
    public partial Lexeme ToDomain(LexemeDto dto)
    {
        if (dto is null) throw new ArgumentNullException(nameof(dto));

        return new Lexeme
        {
            Id = dto.Id,
            LanguageId = dto.LanguageId,
            Gloss = dto.Gloss,
            AbstractPhonology = dto.AbstractPhonology,
            CreatedTick = MapTick(dto.CreatedTick),  // ← Uses custom method
            // ... all other properties mapped automatically
        };
    }
}
```

---

## 4. Workflow

### 4.1 Adding a New Domain Type

**Step 1: Define Schema**

```bash
# Create schema
code project/schemas/culture/artifact.schema.json
```

**Step 2: Generate DTO**

```bash
# Run QuickType
task generate-dtos
# or manually:
pwsh scripts/generate-dtos.ps1
```

**Step 3: Create Domain Model**

```csharp
// contracts/SimWorld.Abstractions/Culture/Models/Artifact.cs
public sealed record Artifact
{
    public required string Id { get; init; }
    // ... properties + domain logic
}
```

**Step 4: Create Mapper**

```csharp
// contracts/SimWorld.Abstractions/Culture/Mapping/ArtifactMapper.cs
[Mapper]
public partial class ArtifactMapper
{
    public partial Artifact ToDomain(ArtifactDto dto);
    public partial ArtifactDto ToDto(Artifact domain);
}
```

**Step 5: Build & Verify**

```bash
cd project
dotnet build  # ← Mapperly runs, mappers generated
dotnet test   # ← Verify no regressions
```

### 4.2 Modifying Existing Types

**Step 1: Update Schema**

```json
// Add new field to schema
{
  "properties": {
    "newField": { "type": "string" }
  }
}
```

**Step 2: Regenerate DTO**

```bash
task generate-dtos  # ← DTO updated automatically
```

**Step 3: Update Domain Model**

```csharp
// Add field to domain model
public sealed record Artifact
{
    // ... existing fields
    public string? NewField { get; init; }  // ← Add here
}
```

**Step 4: Build**

```bash
dotnet build  # ← Mapperly regenerates mapping code
              # ← Compiler error if you forgot to add field!
```

---

## 5. Integration with Existing RFCs

### 5.1 RFC-002: Event Sourcing

**Event payloads use DTOs**:

```csharp
// WorldEvent stores payload as JsonDocument
public sealed record WorldEvent
{
    public required JsonDocument Payload { get; init; }  // ← Raw JSON
}

// Handlers deserialize to DTO, then map to domain
public class SoundShiftHandler : IEventHandler
{
    public async Task Handle(WorldEvent evt)
    {
        // Deserialize to DTO
        var dto = JsonSerializer.Deserialize<SoundShiftPayloadDto>(
            evt.Payload.RootElement.GetRawText());

        // Map to domain
        var domain = _mapper.ToDomain(dto);

        // Apply domain logic
        await ApplySoundShift(domain);
    }
}
```

### 5.2 RFC-011: Versioning & Migration

**Schema versioning affects all layers**:

```csharp
// Old events: schema v1 → DTO v1 → Domain
// New events: schema v2 → DTO v2 → Domain

// Migration on read
public TPayload DeserializePayload<TPayload>(WorldEvent evt)
{
    return evt.SchemaVersion switch
    {
        1 => MigrateFromV1<TPayload>(evt.Payload),  // ← Old DTO → New DTO
        2 => DeserializeV2<TPayload>(evt.Payload),  // ← Current DTO
        _ => throw new NotSupportedException()
    };
}
```

### 5.3 RFC-003/005/006/007: Domain Layers

**All domain layers follow this pattern**:

| Domain   | Schema                 | DTO           | Domain Model | Mapper           |
| -------- | ---------------------- | ------------- | ------------ | ---------------- |
| Language | `language.schema.json` | `LanguageDto` | `Language`   | `LanguageMapper` |
| Species  | `species.schema.json`  | `SpeciesDto`  | `Species`    | `SpeciesMapper`  |
| Culture  | `culture.schema.json`  | `CultureDto`  | `Culture`    | `CultureMapper`  |
| Geology  | `plate.schema.json`    | `PlateDto`    | `Plate`      | `PlateMapper`    |

---

## 6. Implementation Plan

### Phase 1: Foundation (Week 1)

✅ **Goal**: Add Mapperly, establish pattern

- [ ] Add `Riok.Mapperly` to `Directory.Packages.props`
- [ ] Create `contracts/SimWorld.Abstractions/Language/Mapping/` directory
- [ ] Convert `LanguageMappings.cs` → `LanguageMapper.cs` (Mapperly)
- [ ] Convert `LexemeMappings.cs` → `LexemeMapper.cs` (Mapperly)
- [ ] Verify build passes, tests pass
- [ ] Document pattern in `.agent/rules/schema-management.md`

### Phase 2: Migration (Week 2-3)

✅ **Goal**: Migrate all existing mappers

- [ ] Audit all manual mapping code (Culture, Settlement, Geology, etc.)
- [ ] Convert to Mapperly mappers
- [ ] Delete old manual mapping code
- [ ] Update all call sites
- [ ] Run full test suite

### Phase 3: Standardization (Week 4)

✅ **Goal**: Enforce pattern project-wide

- [ ] Update `CLAUDE.md` quick reference
- [ ] Update `.agent/workflows/add-event-type.md`
- [ ] Add pre-commit hook: validate schema → DTO → domain sync
- [ ] Create example: end-to-end new domain type

### Phase 4: Optimization (Future)

🔮 **Optional**: Source-generate domain models

- [ ] Design custom source generator for domain models
- [ ] Generate base domain classes from schemas
- [ ] Use partial classes for custom behavior
- [ ] Evaluate if worth the complexity

---

## 7. Benefits

### 7.1 Developer Experience

**Before**:

- Write schema (5 min)
- Generate DTO (1 min)
- Hand-write domain model (10 min)
- Hand-write mapper (20 min)
- **Total: 36 minutes**

**After**:

- Write schema (5 min)
- Generate DTO (1 min)
- Hand-write domain model (10 min)
- Declare mapper interface (1 min)
- **Total: 17 minutes** (53% time saved)

### 7.2 Code Quality

- ✅ **Compile-time safety**: Forgot a field? Compiler error
- ✅ **No drift**: DTO and domain stay in sync
- ✅ **Less boilerplate**: 100+ lines → 10 lines
- ✅ **Maintainable**: Schema change → rebuild → done

### 7.3 Cross-Cutting

- ✅ **Event payloads**: Schema → DTO → Domain (RFC-002)
- ✅ **Versioning**: Schema versions propagate (RFC-011)
- ✅ **Cross-language**: DTOs generate TypeScript/Python (future UI)

---

## 8. Open Questions

### 8.1 Domain Model Generation?

**Question**: Should domain models also be source-generated?

**Option A: Hand-write (current)**

- ✅ Full control over domain logic
- ✅ Simple (no custom generator)
- ⚠️ Still manual (but less than before)

**Option B: Source-generate base + partial classes**

- ✅ Base properties auto-generated
- ✅ Partial classes for custom behavior
- ⚠️ Complex (need custom generator)
- ⚠️ Debugging harder (generated code)

**Recommendation**: Start with **Option A** (hand-write). If duplication becomes painful, revisit Option B in Phase 4.

### 8.2 Mapper Registration?

**Question**: How do we register mappers in DI?

**Option A: Manual registration**

```csharp
services.AddScoped<ILanguageModelMapper, LanguageMapper>();
```

**Option B: Auto-registration via reflection**

```csharp
services.AddMapperly();  // ← Scans for [Mapper] attribute
```

**Recommendation**: Start with **Option A** (explicit). Consider Option B if 50+ mappers.

---

## 9. File Naming Conventions

### 9.1 Schemas

```
project/schemas/{domain}/{entity}.schema.json
project/schemas/language/lexeme.schema.json
project/schemas/culture/artifact.schema.json
```

### 9.2 DTOs

```
contracts/SimWorld.Abstractions/Generated/{Domain}/{Entity}Dto.cs
contracts/SimWorld.Abstractions/Generated/Language/LexemeDto.cs
contracts/SimWorld.Abstractions/Generated/Culture/ArtifactDto.cs
```

### 9.3 Domain Models

```
contracts/SimWorld.Abstractions/{Domain}/Models/{Entity}.cs
contracts/SimWorld.Abstractions/Language/Models/Lexeme.cs
contracts/SimWorld.Abstractions/Culture/Models/Artifact.cs
```

### 9.4 Mappers

```
contracts/SimWorld.Abstractions/{Domain}/Mapping/{Entity}Mapper.cs
contracts/SimWorld.Abstractions/Language/Mapping/LexemeMapper.cs
contracts/SimWorld.Abstractions/Culture/Mapping/ArtifactMapper.cs
```

---

## 10. References

### 10.1 Tools

- **QuickType**: https://github.com/quicktype/quicktype
- **Mapperly**: https://github.com/riok/mapperly
- **JSON Schema**: https://json-schema.org/

### 10.2 Related RFCs

- **RFC-001**: Architecture Overview (contracts layer)
- **RFC-002**: Event Sourcing (payload serialization)
- **RFC-011**: Versioning & Migration (schema evolution)

### 10.3 Agent Documentation

- `.agent/rules/schema-management.md` - Practical workflow
- `.agent/workflows/add-event-type.md` - Event payload pattern

---

## Appendix A: Mapperly Configuration

### A.1 Global Configuration

```csharp
// contracts/SimWorld.Abstractions/Mapping/MapperDefaults.cs

using Riok.Mapperly.Abstractions;

[assembly: MapperDefaults(
    EnumMappingStrategy = EnumMappingStrategy.ByName,
    EnumMappingIgnoreCase = true,
    ThrowOnMappingNullMismatch = true,
    ThrowOnPropertyMappingNullMismatch = true
)]
```

### A.2 Custom Mappings

```csharp
[Mapper]
public partial class ExampleMapper
{
    // Ignore a property
    [MapperIgnoreTarget(nameof(Domain.ComputedProperty))]
    public partial Domain ToDomain(Dto dto);

    // Custom nested mapping
    private NestedDomain MapNested(NestedDto dto) => /* custom logic */;

    // Use existing service
    private readonly IMyService _service;

    [MapProperty(nameof(Dto.ServiceData), nameof(Domain.ProcessedData))]
    private ProcessedData MapWithService(string serviceData) =>
        _service.Process(serviceData);
}
```

---

## Appendix B: Migration Checklist

### B.1 Converting Manual Mapper to Mapperly

- [ ] Create `{Entity}Mapper.cs` in `Mapping/` folder
- [ ] Add `[Mapper]` attribute
- [ ] Declare `partial` methods: `ToDomain()`, `ToDto()`
- [ ] Add custom mapping methods for special types
- [ ] Delete old manual mapping code
- [ ] Update DI registration
- [ ] Build project (verify Mapperly generates code)
- [ ] Run tests

### B.2 Validation

```bash
# Build should succeed
dotnet build

# Look for generated mapper in obj/
ls obj/Debug/net9.0/generated/Riok.Mapperly/

# Tests should pass
dotnet test
```

---

_Last updated: 2025-12-03_
