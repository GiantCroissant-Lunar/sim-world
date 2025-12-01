# RFC-003: Multi-Script Language Evolution System

## Status: Draft

## Author: (Planning Document)

## Created: 2024-12-01

## Depends On: RFC-001, RFC-002

---

## 1. Overview

This RFC defines the **multi-script language evolution system** for Sim-World, supporting:

1. **Abstract lexemes** - Language-independent word meanings
2. **Latin-style orthography** - Alphabetic scripts like "Linvaar"
3. **CJK-style symbolic scripts** - Logographic characters with radicals
4. **Rule-based sound changes** - Historical linguistics simulation
5. **Script evolution** - Simplification reforms, style changes
6. **Full etymology tracking** - Every word traceable to proto-form

---

## 2. Three-Layer Model

### 2.1 Architecture

```
┌─────────────────────────────────────────────────────────────┐
│                    Layer 1: LEXEMES                          │
│         (Abstract meanings, independent of script)           │
│                                                              │
│   Lexeme { id, gloss, semanticField, protoForm, POS }       │
└─────────────────────────────────────────────────────────────┘
                              │
                              │ derived_from (etymology)
                              │ belongs_to (language)
                              ▼
┌─────────────────────────────────────────────────────────────┐
│                    Layer 2: ORTHOGRAPHY                      │
│           (Script-specific surface representations)          │
│                                                              │
│  ┌─────────────────────┐      ┌─────────────────────────┐   │
│  │   LATIN SCRIPT      │      │    CJK-STYLE SCRIPT     │   │
│  │                     │      │                          │   │
│  │ OrthForm {          │      │ Glyph {                  │   │
│  │   lexemeId,         │      │   lexemeId,              │   │
│  │   surface: "linvaar"│      │   radical: "WATER",      │   │
│  │   derivationChain   │      │   phoneticCode: "LIN",   │   │
│  │ }                   │      │   glyphCode: "U+E001",   │   │
│  │                     │      │   strokeCount: 8         │   │
│  └─────────────────────┘      └─────────────────────────┘   │
└─────────────────────────────────────────────────────────────┘
```

### 2.2 Why This Separation?

| Benefit                            | Explanation                                                         |
| ---------------------------------- | ------------------------------------------------------------------- |
| **Same meaning, multiple scripts** | "River" can be `linvaar` (Latin) AND `氵林` (CJK-style)             |
| **Independent evolution**          | Sound changes affect Latin forms; stroke simplification affects CJK |
| **Etymology tracking**             | Both scripts trace back to same proto-lexeme                        |
| **Culture diversity**              | Cultures can adopt different scripts for same language              |
| **Script reform events**           | CJK simplification doesn't affect Latin                             |

### 2.3 Relationship to Primordial Language (RFC-004)

For early languages, `Lexeme.AbstractPhonology` can be seeded from `PrimordialLexeme.TrueForm` (RFC-004). This establishes the path:

```
Primordial Root (TrueForm) → Proto Lexeme (AbstractPhonology) → Daughter Lexemes
```

When `Lexeme.EtymologyId` points to a document in `primordial_lexemes`, it indicates direct derivation from the Primordial Language.

---

## 3. Domain Models

### 3.0 ArangoDB Collections

```
Document Collections:
├── languages           # Language entities
├── lexemes             # Lexeme entries (meaning + phonology)
├── orthforms           # Script-specific surface forms
├── glyphs              # CJK-style glyphs with radicals
└── sound_change_rules  # Versioned sound change rule sets

Edge Collections:
├── lexeme_derives_from  # Etymology edges (lexeme → parent lexeme)
├── language_descends   # Language family tree (language → parent language)
├── orthform_of         # Lexeme → OrthForm (one lexeme, many scripts)
└── glyph_evolves_from  # Glyph simplification/reform edges
```

> **Etymology Edges**: The `lexeme_derives_from` edge collection is the canonical way to track etymology. Each edge connects a lexeme to its etymological parent (which may be in the same language, a proto-language, or `primordial_lexemes` per RFC-004).

### 3.1 Language

```csharp
public record Language
{
    public required string Id { get; init; }
    public required string Name { get; init; }              // "Modern Elvish"
    public required string Family { get; init; }            // "Elvish"
    public required string? ParentLanguageId { get; init; } // Proto-Elvish
    public required int BranchTick { get; init; }           // When it split

    // Phonology
    public required PhonemeInventory Phonemes { get; init; }
    public required List<SyllableTemplate> SyllableTemplates { get; init; }

    // Current state
    public required List<string> LexemeIds { get; init; }   // Words in this language
    public required List<string> ScriptIds { get; init; }   // Scripts used

    // Metadata
    public required string? CultureId { get; init; }        // Primary culture
    public required LanguageStatus Status { get; init; }    // Living, Extinct, Liturgical
}

public enum LanguageStatus { Living, Endangered, Extinct, Liturgical, Constructed }

public record PhonemeInventory(
    List<string> Consonants,    // ["p", "t", "k", "m", "n", "l", "r", "s"]
    List<string> Vowels,        // ["a", "e", "i", "o", "u"]
    List<string> Diphthongs     // ["ai", "au", "ei"]
);

public record SyllableTemplate(
    string Pattern,             // "CVC", "CV", "CVCC"
    float Weight                // Probability weight
);
```

### 3.2 Lexeme

```csharp
public record Lexeme
{
    public required string Id { get; init; }
    public required string LanguageId { get; init; }

    // Semantics
    public required string Gloss { get; init; }             // "river"
    public required SemanticField SemanticField { get; init; }  // WATER
    public required PartOfSpeech PartOfSpeech { get; init; }    // NOUN

    // Phonology
    /// <summary>
    /// The abstract phonological form (language-independent underlying representation).
    /// This is the "input" to sound change rules.
    /// Note: This is NOT script-dependent - see OrthForm for surface forms.
    /// Legacy name in AQL queries: "protoForm" (maps to this field).
    /// </summary>
    public required string AbstractPhonology { get; init; }  // "lin"

    /// <summary>
    /// Parent lexeme for etymology tracking.
    /// May point to another lexeme in this language, a proto-language lexeme,
    /// or a PrimordialLexeme in the primordial_lexemes collection (RFC-004).
    /// </summary>
    public required string? EtymologyId { get; init; }

    // Compound tracking
    /// <summary>
    /// If this lexeme is a compound word, lists the component lexeme IDs.
    /// Example: "linvaar" (great-river) = ["lex_lin_001", "lex_vaar_001"]
    /// Null for non-compound words.
    /// </summary>
    public List<string>? CompoundComponents { get; init; }

    // Evolution tracking
    public required int CreatedTick { get; init; }
    public required List<string> DerivationHistory { get; init; }  // Sound changes applied

    // Related forms
    public required List<string> OrthFormIds { get; init; }  // Latin renderings
    public required List<string> GlyphIds { get; init; }     // CJK renderings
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

### 3.3 OrthForm (Latin-style)

```csharp
public record OrthForm
{
    public required string Id { get; init; }
    public required string LexemeId { get; init; }
    public required string ScriptId { get; init; }          // "latin", "runic"

    // Surface form
    public required string Surface { get; init; }           // "linvaar"

    // Derivation
    public required List<string> DerivationChain { get; init; }  // Rules applied
    public required int CreatedTick { get; init; }

    // Pronunciation
    /// <summary>
    /// IPA transcription of the pronunciation.
    /// This is the phonemic realization in this specific script/dialect.
    /// Separates orthography (Surface) from phonology (IPA).
    /// </summary>
    public required string? IPA { get; init; }              // /linva:r/
}
```

### 3.4 Glyph (CJK-style)

```csharp
public record Glyph
{
    public required string Id { get; init; }
    public required string LexemeId { get; init; }
    public required string ScriptId { get; init; }          // "cjk_elvish"

    // Character composition
    public required string Radical { get; init; }           // "WATER" (氵)
    public required string? PhoneticComponent { get; init; } // "LIN"
    public required List<string> Components { get; init; }  // Sub-parts

    // Encoding
    public required string GlyphCode { get; init; }         // "U+E001" (PUA)
    public required int StrokeCount { get; init; }

    // Evolution
    public required string? SimplifiedFrom { get; init; }   // Pre-reform version
    public required int CreatedTick { get; init; }
    public required GlyphStyle Style { get; init; }
}

public enum GlyphStyle
{
    Oracle,         // Ancient oracle bone script
    Seal,           // Formal seal script
    Clerical,       // Clerical/official script
    Regular,        // Standard form
    Running,        // Semi-cursive
    Cursive,        // Fully cursive
    Simplified      // Modern simplified
}
```

---

## 4. Sound Change Engine

### 4.1 Rule Definition

```csharp
public record SoundChangeRule
{
    public required string Id { get; init; }
    public required string Name { get; init; }              // "Palatalization"

    // Pattern matching
    public required string Pattern { get; init; }           // "k"
    public required string Replacement { get; init; }       // "tʃ"
    public required string? EnvironmentBefore { get; init; } // null
    public required string? EnvironmentAfter { get; init; }  // "[ie]" (before front vowel)

    // Conditions
    public required string? RequiredEra { get; init; }      // "Classical"
    public required string? RequiredFamily { get; init; }   // "Elvish"
    public required float Probability { get; init; }        // 1.0 = always applies

    // Standard notation
    public string Notation =>
        $"{Pattern} → {Replacement} / {EnvironmentBefore ?? "_"}_{EnvironmentAfter ?? ""}";
}
```

### 4.2 Common Sound Changes

| Rule            | Notation        | Example        |
| --------------- | --------------- | -------------- |
| Palatalization  | k → tʃ / \_[ie] | keno → tʃeno   |
| Lenition        | p → f / V_V     | apa → afa      |
| Final devoicing | b → p / \_#     | kab → kap      |
| Vowel raising   | e → i / \_N     | ken → kin      |
| Syncope         | V → ∅ / VC_CV   | kalamo → kalmo |
| Metathesis      | CV₁C₂ → C₂V₁C   | ask → aks      |
| Assimilation    | n → m / \_[pbm] | inbo → imbo    |

### 4.3 Rule Application Engine

```csharp
public interface ISoundChangeEngine
{
    /// <summary>
    /// Apply a single sound change rule to a proto-form.
    /// </summary>
    string ApplyRule(string input, SoundChangeRule rule);

    /// <summary>
    /// Apply a sequence of sound changes (in order).
    /// </summary>
    string ApplyRuleSet(string input, IReadOnlyList<SoundChangeRule> rules);

    /// <summary>
    /// Check if a rule matches the input form.
    /// </summary>
    bool RuleMatches(string input, SoundChangeRule rule);

    /// <summary>
    /// Get all positions where a rule would apply.
    /// </summary>
    IReadOnlyList<int> GetMatchPositions(string input, SoundChangeRule rule);
}

public class SoundChangeEngine : ISoundChangeEngine
{
    public string ApplyRule(string input, SoundChangeRule rule)
    {
        // Build regex from linguistic notation
        var pattern = BuildPattern(rule);
        var regex = new Regex(pattern, RegexOptions.IgnoreCase);

        return regex.Replace(input, match =>
        {
            // Random application based on probability
            if (rule.Probability < 1.0 && Random.Shared.NextDouble() > rule.Probability)
                return match.Value;

            return ApplyReplacement(match, rule);
        });
    }

    private string BuildPattern(SoundChangeRule rule)
    {
        var before = rule.EnvironmentBefore ?? "";
        var after = rule.EnvironmentAfter ?? "";

        // Convert linguistic notation to regex
        // [ie] = character class
        // V = any vowel
        // C = any consonant
        // # = word boundary
        // _ = target position

        var target = Regex.Escape(rule.Pattern);
        var lookbehind = before.Length > 0 ? $"(?<={ConvertNotation(before)})" : "";
        var lookahead = after.Length > 0 ? $"(?={ConvertNotation(after)})" : "";

        return $"{lookbehind}{target}{lookahead}";
    }

    private string ConvertNotation(string notation)
    {
        return notation
            .Replace("V", "[aeiouáéíóúàèìòù]")
            .Replace("C", "[bcdfghjklmnpqrstvwxyzʃʒθð]")
            .Replace("#", @"\b")
            .Replace("N", "[mnŋ]")
            .Replace("_", "");
    }
}
```

---

## 5. CJK Script Generation

### 5.1 Radical System

```csharp
public record Radical
{
    public required string Id { get; init; }
    public required string Name { get; init; }              // "WATER"
    public required string Unicode { get; init; }           // "氵"
    public required SemanticField SemanticField { get; init; }
    public required int StrokeCount { get; init; }
    public required RadicalPosition Position { get; init; } // Left, Top, Enclosure
}

public enum RadicalPosition { Left, Right, Top, Bottom, Enclosure, Inside }

// Standard radicals
public static class StandardRadicals
{
    public static readonly Radical WATER = new()
    {
        Id = "rad_water",
        Name = "WATER",
        Unicode = "氵",
        SemanticField = SemanticField.WATER,
        StrokeCount = 3,
        Position = RadicalPosition.Left
    };

    public static readonly Radical PERSON = new()
    {
        Id = "rad_person",
        Name = "PERSON",
        Unicode = "亻",
        SemanticField = SemanticField.PERSON,
        StrokeCount = 2,
        Position = RadicalPosition.Left
    };

    // ... more radicals
}
```

### 5.2 Glyph Generation

```csharp
public interface ICjkScriptGenerator
{
    /// <summary>
    /// Generate a CJK-style glyph for a lexeme.
    /// </summary>
    /// <param name="lexeme">The lexeme to generate a glyph for</param>
    /// <param name="scriptId">Script identifier (e.g., "cjk_elvish")</param>
    /// <param name="worldId">World identifier for stable PUA code generation</param>
    /// <param name="style">Glyph style (Oracle, Regular, Simplified, etc.)</param>
    /// <param name="tick">Creation tick</param>
    Glyph GenerateGlyph(
        Lexeme lexeme,
        string scriptId,
        string worldId,
        GlyphStyle style,
        int tick);

    /// <summary>
    /// Simplify a glyph (reduce stroke count).
    /// </summary>
    Glyph SimplifyGlyph(Glyph original, int targetStrokes, int tick);
}

public class CjkScriptGenerator : ICjkScriptGenerator
{
    /// <summary>
    /// Generate stable, deterministic PUA code for a glyph.
    /// Uses hash to prevent collisions across worlds/scripts.
    /// </summary>
    private static string GenerateStableGlyphCode(string lexemeId, string scriptId, string worldId)
    {
        // Deterministic glyph code based on lexeme + script + world
        var input = $"{worldId}:{scriptId}:{lexemeId}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        var offset = BitConverter.ToUInt16(hash, 0) % 6400; // 6400 slots in PUA

        // Use PUA Block: U+E000 to U+F8FF (6,400 code points)
        var codePoint = 0xE000 + offset;
        return $"U+{codePoint:X4}";
    }

    public Glyph GenerateGlyph(Lexeme lexeme, string scriptId, string worldId, GlyphStyle style, int tick)
    {
        // Select radical based on semantic field
        var radical = SelectRadical(lexeme.SemanticField);

        // Generate phonetic component from abstract phonology
        var phonetic = GeneratePhoneticComponent(lexeme.AbstractPhonology);

        // Assign STABLE PUA code point (deterministic, no collisions)
        var glyphCode = GenerateStableGlyphCode(lexeme.Id, scriptId, worldId);

        // Calculate stroke count
        var strokes = radical.StrokeCount + EstimatePhoneticStrokes(phonetic);

        return new Glyph
        {
            Id = $"glyph_{lexeme.Id}_{scriptId}",
            LexemeId = lexeme.Id,
            ScriptId = scriptId,
            Radical = radical.Name,
            PhoneticComponent = phonetic,
            Components = new List<string> { radical.Id, $"phonetic_{phonetic}" },
            GlyphCode = glyphCode,
            StrokeCount = strokes,
            SimplifiedFrom = null,
            CreatedTick = tick,
            Style = style
        };
    }

    private string GeneratePhoneticComponent(string abstractPhonology)
    {
        // Take first syllable, convert to phonetic marker
        // "linvaar" → "LIN"
        var syllable = abstractPhonology.Length <= 3
            ? abstractPhonology
            : abstractPhonology[..3];
        return syllable.ToUpperInvariant();
    }

    private int EstimatePhoneticStrokes(string phonetic)
    {
        // Estimate strokes based on phonetic complexity
        return phonetic.Length * 2 + 3;
    }
}
```

---

## 6. Script Evolution

### 6.1 Script Reform Events

```csharp
public record ScriptReformEvent
{
    public required string ScriptId { get; init; }
    public required string ReformName { get; init; }        // "Great Simplification"
    public required int Tick { get; init; }

    public required ScriptReformType Type { get; init; }
    public required List<GlyphSimplification> Changes { get; init; }

    // Statistics
    public required int AffectedGlyphCount { get; init; }
    public required float AverageStrokeReduction { get; init; }
}

public enum ScriptReformType
{
    Simplification,     // Reduce strokes
    Standardization,    // Unify variants
    RadicalChange,      // Change radical assignments
    StyleShift          // Seal → Regular → Simplified
}

public record GlyphSimplification(
    string GlyphId,
    string OldGlyphCode,
    string NewGlyphCode,
    int OldStrokes,
    int NewStrokes,
    string SimplificationRule  // "Remove middle strokes"
);
```

### 6.2 Reform Application

```csharp
public interface IScriptReformEngine
{
    /// <summary>
    /// Generate a script simplification reform.
    /// </summary>
    ScriptReformEvent GenerateSimplificationReform(
        string scriptId,
        int targetAverageStrokeReduction,
        int tick);

    /// <summary>
    /// Apply a reform to all glyphs.
    /// </summary>
    Task ApplyReformAsync(
        ScriptReformEvent reform,
        IEventStore events,
        CancellationToken ct = default);
}
```

---

## 7. Language Family Trees

### 7.1 Graph Structure (ArangoDB)

```
Languages Collection:
├── lang_proto_elvish     (ParentId: null)
├── lang_classical_elvish (ParentId: lang_proto_elvish)
├── lang_modern_elvish    (ParentId: lang_classical_elvish)
├── lang_silvan_elvish    (ParentId: lang_classical_elvish)
└── lang_drow_elvish      (ParentId: lang_proto_elvish)

Edges: evolves_from
lang_classical_elvish -[evolves_from]-> lang_proto_elvish
lang_modern_elvish    -[evolves_from]-> lang_classical_elvish
lang_silvan_elvish    -[evolves_from]-> lang_classical_elvish
lang_drow_elvish      -[evolves_from]-> lang_proto_elvish
```

### 7.2 Queries

```aql
// Get entire language family tree
FOR lang IN languages
    FILTER lang.family == "Elvish"
    FOR ancestor IN 0..10 OUTBOUND lang evolves_from
        RETURN DISTINCT { language: lang.name, ancestor: ancestor.name }

// Get etymology of a word across languages
LET sourceWord = DOCUMENT("lexemes", "lex_river_modern_elvish")
FOR ancestor, edge, path IN 1..10 OUTBOUND sourceWord derived_from
    RETURN {
        form: ancestor.protoForm,
        language: DOCUMENT("languages", ancestor.languageId).name,
        soundChanges: edge.appliedRules
    }

// Find cognates (words with same etymology in different languages)
LET protoLexeme = DOCUMENT("lexemes", "lex_river_proto")
FOR descendant IN 1..10 INBOUND protoLexeme derived_from
    LET lang = DOCUMENT("languages", descendant.languageId)
    RETURN {
        language: lang.name,
        form: descendant.protoForm,
        gloss: descendant.gloss
    }
```

---

## 8. Integration with Rule Engine

### 8.1 Policy Rules (Microsoft.RulesEngine)

```json
{
  "WorkflowName": "LanguageEvolutionPolicies",
  "Rules": [
    {
      "RuleName": "Elvish Classical Sound Shift",
      "SuccessEvent": "ApplySoundChangeSet",
      "Expression": "input.Family == \"Elvish\" AND input.Era == \"Classical\"",
      "Actions": {
        "OnSuccess": {
          "Name": "OutputExpression",
          "Context": {
            "ruleSetId": "ELVISH_CLASSICAL_SHIFTS"
          }
        }
      }
    },
    {
      "RuleName": "Script Simplification Threshold",
      "SuccessEvent": "TriggerScriptReform",
      "Expression": "input.AverageStrokeCount > 12 AND input.LiteracyRate < 0.3",
      "Actions": {
        "OnSuccess": {
          "Name": "OutputExpression",
          "Context": {
            "reformType": "Simplification",
            "targetReduction": 4
          }
        }
      }
    },
    {
      "RuleName": "Language Split Condition",
      "SuccessEvent": "CreateDaughterLanguage",
      "Expression": "input.GeographicSeparation > 500 AND input.YearsSinceSplit > 200",
      "Actions": {
        "OnSuccess": {
          "Name": "OutputExpression",
          "Context": {
            "divergenceLevel": "High"
          }
        }
      }
    }
  ]
}
```

### 8.2 Policy Engine Integration

```csharp
public class LanguageEvolutionService
{
    private readonly RulesEngine _rulesEngine;
    private readonly ISoundChangeEngine _soundEngine;
    private readonly IEventStore _events;

    public async Task EvolveLanguageAsync(
        Language language,
        WorldContext context,
        int tick,
        CancellationToken ct = default)
    {
        // Evaluate rules
        var input = new RuleParameter("input", new
        {
            Family = language.Family,
            Era = context.CurrentEra,
            AverageStrokeCount = await GetAverageStrokeCountAsync(language),
            LiteracyRate = context.GetLiteracyRate(language.CultureId),
            GeographicSeparation = context.GetDialectSpread(language.Id),
            YearsSinceSplit = tick - language.BranchTick
        });

        var results = await _rulesEngine.ExecuteAllRulesAsync("LanguageEvolutionPolicies", input);

        foreach (var result in results.Where(r => r.IsSuccess))
        {
            switch (result.Rule.SuccessEvent)
            {
                case "ApplySoundChangeSet":
                    var ruleSetId = result.ActionResult.Output["ruleSetId"];
                    await ApplySoundChangeSetAsync(language, ruleSetId, tick, ct);
                    break;

                case "TriggerScriptReform":
                    await TriggerScriptReformAsync(language, result.ActionResult.Output, tick, ct);
                    break;

                case "CreateDaughterLanguage":
                    await SplitLanguageAsync(language, result.ActionResult.Output, tick, ct);
                    break;
            }
        }
    }
}
```

---

## 9. Event Examples

### 9.1 Language Split Event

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

### 9.2 Sound Shift Event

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
    "affectedLexemes": 147,
    "examples": [
      { "lexemeId": "lex_king_001", "before": "kino", "after": "tʃino" },
      { "lexemeId": "lex_keep_001", "before": "kep", "after": "tʃep" }
    ]
  }
}
```

### 9.3 Script Reform Event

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

---

## 10. UI Query Examples

### 10.1 "Why does this word exist?"

User clicks on word "tʃinolvar" (king-river = royal canal)

```aql
// Get full etymology
LET word = FIRST(FOR l IN lexemes FILTER l.protoForm == "tʃinolvar" RETURN l)

// Get derivation chain
LET etymology = (
    FOR ancestor, edge IN 1..20 OUTBOUND word derived_from
    RETURN {
        form: ancestor.protoForm,
        language: DOCUMENT("languages", ancestor.languageId).name,
        change: edge.soundChangeApplied
    }
)

// Get compound parts
LET compounds = (
    FOR part IN word.compoundParts
    LET partLex = DOCUMENT("lexemes", part)
    RETURN { partForm: partLex.protoForm, partGloss: partLex.gloss }
)

RETURN {
    currentForm: word.protoForm,
    gloss: word.gloss,
    etymology: REVERSE(etymology),
    compounds: compounds
}
```

Result:

```json
{
  "currentForm": "tʃinolvar",
  "gloss": "royal canal",
  "etymology": [
    { "form": "kino", "language": "Proto-Elvish", "change": null },
    { "form": "kino", "language": "Classical Elvish", "change": null },
    { "form": "tʃino", "language": "Modern Elvish", "change": "k → tʃ / _i" }
  ],
  "compounds": [
    { "partForm": "tʃino", "partGloss": "king" },
    { "partForm": "olvar", "partGloss": "river/canal" }
  ]
}
```

### 10.2 "Show both scripts"

```aql
LET lexeme = DOCUMENT("lexemes", "lex_river_001")

LET latinForm = FIRST(
    FOR o IN orthforms
    FILTER o.lexemeId == lexeme._key AND o.scriptId == "latin"
    RETURN o
)

LET cjkForm = FIRST(
    FOR g IN glyphs
    FILTER g.lexemeId == lexeme._key AND g.scriptId == "cjk_elvish"
    RETURN g
)

RETURN {
    meaning: lexeme.gloss,
    latin: { surface: latinForm.surface, ipa: latinForm.ipa },
    cjk: {
        code: cjkForm.glyphCode,
        radical: cjkForm.radical,
        strokes: cjkForm.strokeCount,
        style: cjkForm.style
    }
}
```

Result:

```json
{
  "meaning": "river",
  "latin": { "surface": "linvaar", "ipa": "/linva:r/" },
  "cjk": {
    "code": "U+E001",
    "radical": "WATER",
    "strokes": 8,
    "style": "Regular"
  }
}
```

---

## 11. Implementation Phases

### Phase 1: Core Models

- [ ] `Language`, `Lexeme`, `OrthForm`, `Glyph` domain models
- [ ] ArangoDB collections and indexes
- [ ] Basic CRUD operations

### Phase 2: Sound Change Engine

- [ ] `SoundChangeRule` model
- [ ] Pattern matching with linguistic notation
- [ ] Rule application with probability

### Phase 3: CJK Script Generator

- [ ] Radical system
- [ ] Glyph generation from semantic + phonetic
- [ ] Unicode PUA assignment

### Phase 4: Evolution Events

- [ ] Event emission for sound shifts
- [ ] Event emission for script reforms
- [ ] Etymology tracking edges

### Phase 5: Rule Engine Integration

- [ ] Microsoft.RulesEngine setup
- [ ] Language evolution policies
- [ ] Script reform triggers

### Phase 6: UI Queries

- [ ] Etymology chain queries (using `lexeme_derives_from`)
- [ ] Cognate finder
- [ ] Multi-script display

---

_This RFC defines the language evolution system. RFC-007 details the species evolution system._
