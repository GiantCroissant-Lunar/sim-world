# Task List: Multi-Script Language Evolution System

**Based on Plan**: `.specify/specs/multi-script-language-evolution/plan.md`
**Based on Spec**: `.specify/specs/multi-script-language-evolution/spec.md`
**RFC Reference**: `docs/rfcs/003-multi-script-language-evolution.md`
**Created**: 2025-12-02
**Last Updated**: 2025-12-02

---

## Overview

**Total Tasks**: 42
**Estimated Effort**: Very Large (6-8 weeks)
**Current Phase**: Phase 4 - ArangoDB Storage Layer

This task list implements the multi-script language evolution system described in RFC-003, enabling languages to evolve through sound changes, support multiple writing systems (Latin and CJK-style), and maintain complete etymology tracking.

---

## Phase 1: Foundation - Schemas & Contracts (Tasks 1-8)

### Task 1: Create Language JSON Schema

**Priority**: High
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Small (2-3 hours)
**Status**: ✅ Completed

**Description**:
Create the JSON schema definition for the `Language` entity, including phoneme inventory, syllable templates, and language metadata.

**Acceptance Criteria**:

- [ ] Schema created at `project/schemas/language/language.schema.json`
- [ ] Schema ID: `https://sim-world.local/schemas/language/language.v1.schema.json`
- [ ] All fields defined: id, name, family, parentLanguageId, branchTick, phonemes, syllableTemplates, lexemeIds, scriptIds, cultureId, status
- [ ] PhonemeInventory sub-schema: consonants, vowels, diphthongs (all arrays of strings)
- [ ] SyllableTemplate sub-schema: pattern (string), weight (number 0-1)
- [ ] LanguageStatus enum: Living, Endangered, Extinct, Liturgical, Constructed
- [ ] Schema validates successfully with JSON Schema Draft 2020-12 validator

**Files to Create**:

- `project/schemas/language/language.schema.json`

**Testing**:

- Validate schema using `task validate-schemas`
- Create sample Language JSON and validate against schema

---

### Task 2: Create Lexeme JSON Schema

**Priority**: High
**Complexity**: Medium
**Dependencies**: None
**Estimated Effort**: Medium (3-4 hours)
**Status**: ✅ Completed

**Description**:
Create the JSON schema definition for the `Lexeme` entity, including abstract phonology, semantics, etymology tracking, and compound word support.

**Acceptance Criteria**:

- [ ] Schema created at `project/schemas/language/lexeme.schema.json`
- [ ] Schema ID: `https://sim-world.local/schemas/language/lexeme.v1.schema.json`
- [ ] All fields defined: id, languageId, gloss, semanticField, partOfSpeech, abstractPhonology, etymologyId, compoundComponents, createdTick, derivationHistory, orthFormIds, glyphIds
- [ ] SemanticField enum: WATER, EARTH, FIRE, AIR, LIFE, DEATH, PERSON, ANIMAL, PLANT, BODY, FOOD, TOOL, WEAPON, BUILDING, ABSTRACT, EMOTION, ACTION, QUANTITY, QUALITY, TIME, SPACE, SOCIETY, RELIGION, MAGIC
- [ ] PartOfSpeech enum: NOUN, VERB, ADJECTIVE, ADVERB, PRONOUN, PREPOSITION, CONJUNCTION, INTERJECTION, DETERMINER, NUMERAL, PARTICLE
- [ ] etymologyId nullable (null for proto-forms)
- [ ] compoundComponents nullable (null for non-compound words)
- [ ] Schema validates successfully

**Files to Create**:

- `project/schemas/language/lexeme.schema.json`

**Testing**:

- Validate schema
- Create sample proto-lexeme and derived lexeme JSONs

---

### Task 3: Create OrthForm and Glyph JSON Schemas

**Priority**: High
**Complexity**: Medium
**Dependencies**: None
**Estimated Effort**: Medium (3-4 hours)
**Status**: ✅ Completed

**Description**:
Create JSON schemas for `OrthForm` (Latin-style surface forms) and `Glyph` (CJK-style characters) entities.

**Acceptance Criteria**:

- [ ] OrthForm schema created at `project/schemas/language/orthform.schema.json`
- [ ] OrthForm fields: id, lexemeId, scriptId, surface, derivationChain, createdTick, ipa
- [ ] Glyph schema created at `project/schemas/language/glyph.schema.json`
- [ ] Glyph fields: id, lexemeId, scriptId, radical, phoneticComponent, components, glyphCode, strokeCount, simplifiedFrom, createdTick, style
- [ ] GlyphStyle enum: Oracle, Seal, Clerical, Regular, Running, Cursive, Simplified
- [ ] glyphCode pattern: `^U\+[0-9A-F]{4}$` (Unicode PUA format)
- [ ] Both schemas validate successfully

**Files to Create**:

- `project/schemas/language/orthform.schema.json`
- `project/schemas/language/glyph.schema.json`

**Testing**:

- Validate schemas
- Create sample OrthForm and Glyph JSONs

---

### Task 4: Create SoundChangeRule JSON Schema

**Priority**: High
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Small (2-3 hours)
**Status**: ✅ Completed

**Description**:
Create the JSON schema definition for `SoundChangeRule`, supporting linguistic notation and conditional application.

**Acceptance Criteria**:

- [ ] Schema created at `project/schemas/language/sound-change-rule.schema.json`
- [ ] All fields defined: id, name, pattern, replacement, environmentBefore, environmentAfter, requiredEra, requiredFamily, probability
- [ ] pattern and replacement are required strings
- [ ] environmentBefore and environmentAfter are nullable strings
- [ ] probability is number 0.0-1.0, default 1.0
- [ ] Schema validates successfully

**Files to Create**:

- `project/schemas/language/sound-change-rule.schema.json`

**Testing**:

- Validate schema
- Create sample rules (palatalization, lenition, etc.)

---

### Task 5: Generate C# DTOs from Schemas

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 1, 2, 3, 4
**Estimated Effort**: Small (1-2 hours)
**Status**: ✅ Completed

**Description**:
Use QuickType to generate C# DTOs from the JSON schemas created in Tasks 1-4.

**Acceptance Criteria**:

- [ ] Run `task generate-dtos` successfully
- [ ] DTOs generated in `project/contracts/SimWorld.Abstractions/Generated/Language/`
- [ ] Generated classes: LanguageDto, LexemeDto, OrthFormDto, GlyphDto, SoundChangeRuleDto
- [ ] All DTOs use `System.Text.Json` attributes
- [ ] All enums generated correctly
- [ ] DTOs compile without errors or warnings

**Files to Create**:

- `project/contracts/SimWorld.Abstractions/Generated/Language/LanguageDto.cs`
- `project/contracts/SimWorld.Abstractions/Generated/Language/LexemeDto.cs`
- `project/contracts/SimWorld.Abstractions/Generated/Language/OrthFormDto.cs`
- `project/contracts/SimWorld.Abstractions/Generated/Language/GlyphDto.cs`
- `project/contracts/SimWorld.Abstractions/Generated/Language/SoundChangeRuleDto.cs`

**Testing**:

- Run `dotnet build` in `project/` directory
- Verify zero errors and warnings

---

### Task 6: Create Domain Models from DTOs

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 5
**Estimated Effort**: Medium (3-4 hours)
**Status**: ✅ Completed

**Description**:
Create domain models (immutable records) from the generated DTOs, adding computed properties and validation.

**Acceptance Criteria**:

- [ ] Domain models created in `project/contracts/SimWorld.Abstractions/Language/Models/`
- [ ] Language record with computed property `Notation` for sound change rules
- [ ] Lexeme record with validation for abstract phonology format
- [ ] OrthForm record with computed IPA formatting
- [ ] Glyph record with computed properties for stroke count estimation
- [ ] All models use `required` properties for non-nullable fields
- [ ] All models are immutable (init-only properties)
- [ ] Models compile without errors

**Files to Create**:

- `project/contracts/SimWorld.Abstractions/Language/Models/Language.cs`
- `project/contracts/SimWorld.Abstractions/Language/Models/Lexeme.cs`
- `project/contracts/SimWorld.Abstractions/Language/Models/OrthForm.cs`
- `project/contracts/SimWorld.Abstractions/Language/Models/Glyph.cs`
- `project/contracts/SimWorld.Abstractions/Language/Models/SoundChangeRule.cs`
- `project/contracts/SimWorld.Abstractions/Language/Models/Radical.cs`

**Testing**:

- Run `dotnet build`
- Create unit tests for computed properties

---

### Task 7: Create Repository Interfaces

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 6
**Estimated Effort**: Small (2-3 hours)
**Status**: ✅ Completed

**Description**:
Define repository interfaces for CRUD operations on language entities.

**Acceptance Criteria**:

- [ ] Interfaces created in `project/contracts/SimWorld.Abstractions/Language/`
- [ ] ILanguageRepository: GetAsync, GetByFamilyAsync, CreateAsync, UpdateAsync
- [ ] ILexemeRepository: GetAsync, GetByLanguageAsync, CreateAsync, UpdateAsync, UpdateBatchAsync
- [ ] IOrthFormRepository: GetAsync, GetByLexemeAsync, CreateAsync
- [ ] IGlyphRepository: GetAsync, GetByLexemeAsync, GetByScriptAsync, CreateAsync
- [ ] All methods async with CancellationToken parameter
- [ ] Return types use IReadOnlyList for collections
- [ ] Interfaces compile without errors

**Files to Create**:

- `project/contracts/SimWorld.Abstractions/Language/ILanguageRepository.cs`
- `project/contracts/SimWorld.Abstractions/Language/ILexemeRepository.cs`
- `project/contracts/SimWorld.Abstractions/Language/IOrthFormRepository.cs`
- `project/contracts/SimWorld.Abstractions/Language/IGlyphRepository.cs`

**Testing**:

- Run `dotnet build`
- Verify interface contracts are correct

---

### Task 8: Create Service Interfaces

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 6
**Estimated Effort**: Medium (3-4 hours)
**Status**: ✅ Completed

**Description**:
Define service interfaces for sound change engine, glyph generation, script reform, and etymology queries.

**Acceptance Criteria**:

- [ ] Interfaces created in `project/contracts/SimWorld.Abstractions/Language/`
- [ ] ISoundChangeEngine: ApplyRule, ApplyRuleSet, RuleMatches, GetMatchPositions
- [ ] ICjkScriptGenerator: GenerateGlyph, SimplifyGlyph
- [ ] IScriptReformEngine: GenerateSimplificationReform, ApplyReformAsync
- [ ] IEtymologyService: GetEtymologyChainAsync, FindCognatesAsync
- [ ] All methods properly documented with XML comments
- [ ] Interfaces compile without errors

**Files to Create**:

- `project/contracts/SimWorld.Abstractions/Language/ISoundChangeEngine.cs`
- `project/contracts/SimWorld.Abstractions/Language/ICjkScriptGenerator.cs`
- `project/contracts/SimWorld.Abstractions/Language/IScriptReformEngine.cs`
- `project/contracts/SimWorld.Abstractions/Language/IEtymologyService.cs`

**Testing**:

- Run `dotnet build`
- Verify method signatures are correct

---

## Phase 2: Sound Change Engine (Tasks 9-13)

### Task 9: Implement Sound Change Pattern Builder

**Priority**: High
**Complexity**: Complex
**Dependencies**: Task 8
**Estimated Effort**: Large (6-8 hours)
**Status**: ✅ Completed

**Description**:
Implement the pattern builder that converts linguistic notation (e.g., `k → tʃ / _[ie]`) to regular expressions.

**Acceptance Criteria**:

- [ ] Class created: `SoundChangeEngine` in `project/plugins/SimWorld.Language/Services/`
- [ ] Method `BuildPattern(SoundChangeRule rule)` converts notation to regex
- [ ] Support for linguistic notation:
  - [ ] V → any vowel `[aeiouáéíóúàèìòù]`
  - [ ] C → any consonant `[bcdfghjklmnpqrstvwxyzʃʒθð]`
  - [ ] # → word boundary `\b`
  - [ ] N → nasal `[mnŋ]`
  - [ ] [ie] → character class (front vowels)
  - [ ] \_ → target position
- [ ] Method `ConvertNotation(string notation)` handles special symbols
- [ ] Supports lookahead and lookbehind for environments
- [ ] Unit tests cover all notation types

**Files to Create**:

- `project/plugins/SimWorld.Language/Services/SoundChangeEngine.cs`
- `project/tests/SimWorld.Tests.Unit/Language/SoundChangeEngineTests.cs`

**Testing**:

- [ ] Test palatalization: `k → tʃ / _[ie]`
- [ ] Test lenition: `p → f / V_V`
- [ ] Test final devoicing: `b → p / _#`
- [ ] Test invalid patterns throw exceptions
- Run `dotnet build && dotnet test`

---

### Task 10: Implement Sound Change Application Logic

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 9
**Estimated Effort**: Medium (4-5 hours)
**Status**: ✅ Completed

**Description**:
Implement the core logic for applying sound change rules to input strings.

**Acceptance Criteria**:

- [ ] Method `ApplyRule(string input, SoundChangeRule rule)` implemented
- [ ] Regex-based pattern matching with replacement
- [ ] Support for probabilistic application (rule.Probability < 1.0)
- [ ] Use seed-based randomness for determinism
- [ ] Method `RuleMatches(string input, SoundChangeRule rule)` implemented
- [ ] Method `GetMatchPositions(string input, SoundChangeRule rule)` implemented
- [ ] Unit tests cover happy path and edge cases

**Files to Modify**:

- `project/plugins/SimWorld.Language/Services/SoundChangeEngine.cs`

**Files to Create**:

- `project/tests/SimWorld.Tests.Unit/Language/SoundChangeApplicationTests.cs`

**Testing**:

- [ ] Test rule application: `kino` → `tʃino` with palatalization
- [ ] Test probabilistic application with seed
- [ ] Test no-match returns unchanged input
- [ ] Test empty input returns empty
- Run `dotnet build && dotnet test`

---

### Task 11: Implement Sound Change Rule Set Application

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 10
**Estimated Effort**: Medium (3-4 hours)
**Status**: ✅ Completed

**Description**:
Implement sequential application of multiple sound change rules to simulate historical linguistic changes.

**Acceptance Criteria**:

- [ ] Method `ApplyRuleSet(string input, IReadOnlyList<SoundChangeRule> rules)` implemented
- [ ] Rules applied in order (rule order matters)
- [ ] Each rule operates on output of previous rule
- [ ] Track which rules were applied (for derivation history)
- [ ] Handle empty rule sets gracefully
- [ ] Unit tests cover rule interaction scenarios

**Files to Modify**:

- `project/plugins/SimWorld.Language/Services/SoundChangeEngine.cs`

**Files to Create**:

- `project/tests/SimWorld.Tests.Unit/Language/SoundChangeRuleSetTests.cs`

**Testing**:

- [ ] Test sequential application: rule1 then rule2
- [ ] Test rule interaction: first rule creates input for second
- [ ] Test empty rule set returns unchanged input
- Run `dotnet build && dotnet test`

---

### Task 12: Implement Common Sound Change Presets

**Priority**: Medium
**Complexity**: Simple
**Dependencies**: Task 11
**Estimated Effort**: Small (2-3 hours)
**Status**: ✅ Completed

**Description**:
Create preset definitions for common historical sound changes (palatalization, lenition, etc.) as static factory methods.

**Acceptance Criteria**:

- [ ] Static class `CommonSoundChanges` created
- [ ] Factory methods for common rules:
  - [ ] `Palatalization()` - k → tʃ / \_[ie]
  - [ ] `Lenition()` - p → f / V_V
  - [ ] `FinalDevoicing()` - b → p / \_#
  - [ ] `VowelRaising()` - e → i / \_N
  - [ ] `Syncope()` - V → ∅ / VC_CV
  - [ ] `Assimilation()` - n → m / \_[pbm]
- [ ] Each preset properly documented with examples
- [ ] Unit tests verify each preset produces expected output

**Files to Create**:

- `project/plugins/SimWorld.Language/Services/CommonSoundChanges.cs`
- `project/tests/SimWorld.Tests.Unit/Language/CommonSoundChangesTests.cs`

**Testing**:

- Test each preset with example words
- Verify linguistic accuracy
- Run `dotnet build && dotnet test`

---

### Task 13: Optimize Sound Change Performance

**Priority**: Medium
**Complexity**: Medium
**Dependencies**: Task 11
**Estimated Effort**: Medium (4-5 hours)
**Status**: ✅ Completed

**Description**:
Optimize sound change application for batch processing of 10,000+ lexemes.

**Acceptance Criteria**:

- [ ] Implement `CompiledSoundChangeRule` class with pre-compiled regex
- [ ] Implement `ApplyRuleSetBatchAsync` for parallel processing
- [ ] Use `Parallel.ForEach` for independent lexemes
- [ ] Batch size configurable (default 1000)
- [ ] Early exit if rule doesn't match any lexeme
- [ ] Performance benchmark: 10,000 lexemes in < 100ms
- [ ] Unit tests verify correctness with parallelization

**Files to Modify**:

- `project/plugins/SimWorld.Language/Services/SoundChangeEngine.cs`

**Files to Create**:

- `project/tests/SimWorld.Tests.Unit/Language/SoundChangePerformanceTests.cs`

**Testing**:

- Benchmark with 10,000 synthetic lexemes
- Verify parallel results match sequential results
- Run `dotnet build && dotnet test`

---

## Phase 3: CJK Script Generator (Tasks 14-18)

### Task 14: Define Radical System

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 6
**Estimated Effort**: Small (2-3 hours)
**Status**: ✅ Completed

**Description**:
Define the radical system for CJK-style glyphs, mapping semantic fields to visual radicals.

**Acceptance Criteria**:

- [ ] `Radical` record created with id, name, unicode, semanticField, strokeCount, position
- [ ] RadicalPosition enum: Left, Right, Top, Bottom, Enclosure, Inside
- [ ] Static class `StandardRadicals` with common radicals:
  - [ ] WATER (氵) - 3 strokes, Left
  - [ ] PERSON (亻) - 2 strokes, Left
  - [ ] TREE (木) - 4 strokes, varies
  - [ ] FIRE (火) - 4 strokes, Bottom
  - [ ] EARTH (土) - 3 strokes, varies
  - [ ] At least 20 standard radicals defined
- [ ] Method `SelectRadical(SemanticField field)` maps field to radical
- [ ] Unit tests verify mapping completeness

**Files to Create**:

- `project/contracts/SimWorld.Abstractions/Language/Models/Radical.cs`
- `project/plugins/SimWorld.Language/Services/StandardRadicals.cs`
- `project/tests/SimWorld.Tests.Unit/Language/RadicalSystemTests.cs`

**Testing**:

- Test every SemanticField has a corresponding radical
- Test radical properties are correct
- Run `dotnet build && dotnet test`

---

### Task 15: Implement Phonetic Component Generation

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 14
**Estimated Effort**: Small (2-3 hours)
**Status**: ✅ Completed

**Description**:
Implement logic to generate phonetic components from lexeme abstract phonology.

**Acceptance Criteria**:

- [ ] Method `GeneratePhoneticComponent(string abstractPhonology)` implemented
- [ ] Takes first syllable (up to 3 characters) from abstract phonology
- [ ] Converts to uppercase marker (e.g., "linvaar" → "LIN")
- [ ] Handles short forms (1-2 character input)
- [ ] Method `EstimatePhoneticStrokes(string phonetic)` estimates complexity
- [ ] Unit tests cover various input formats

**Files to Create**:

- `project/plugins/SimWorld.Language/Services/CjkScriptGenerator.cs`
- `project/tests/SimWorld.Tests.Unit/Language/PhoneticComponentTests.cs`

**Testing**:

- Test various abstract phonology inputs
- Verify consistent output format
- Run `dotnet build && dotnet test`

---

### Task 16: Implement Stable PUA Code Generation

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 15
**Estimated Effort**: Medium (4-5 hours)
**Status**: ✅ Completed

**Description**:
Implement deterministic Unicode Private Use Area (PUA) code point assignment using hash-based offset.

**Acceptance Criteria**:

- [ ] Method `GenerateStableGlyphCode(string lexemeId, string scriptId, string worldId)` implemented
- [ ] Uses SHA256 hash of `worldId:scriptId:lexemeId`
- [ ] Maps hash to PUA range U+E000 to U+F8FF (6400 code points)
- [ ] Uses modulo to ensure range constraint
- [ ] Returns format "U+XXXX" (e.g., "U+E001")
- [ ] Deterministic: same inputs always produce same code
- [ ] Collision probability < 0.001% for 1000 glyphs
- [ ] Unit tests verify stability and distribution

**Files to Modify**:

- `project/plugins/SimWorld.Language/Services/CjkScriptGenerator.cs`

**Files to Create**:

- `project/tests/SimWorld.Tests.Unit/Language/GlyphCodeGenerationTests.cs`

**Testing**:

- [ ] Test same inputs produce same code (determinism)
- [ ] Test different inputs produce different codes
- [ ] Test code is within PUA range
- [ ] Test 1000 unique glyphs have < 1 collision
- Run `dotnet build && dotnet test`

---

### Task 17: Implement Glyph Generation

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 16
**Estimated Effort**: Medium (4-5 hours)
**Status**: ✅ Completed

**Description**:
Implement complete glyph generation from lexeme, combining radical, phonetic, and PUA code.

**Acceptance Criteria**:

- [ ] Method `GenerateGlyph(Lexeme lexeme, string scriptId, string worldId, GlyphStyle style, int tick)` implemented
- [ ] Selects radical based on semantic field
- [ ] Generates phonetic component from abstract phonology
- [ ] Assigns stable PUA code
- [ ] Calculates stroke count (radical + phonetic)
- [ ] Sets all glyph properties correctly
- [ ] Supports all GlyphStyle values
- [ ] Unit tests cover all semantic fields

**Files to Modify**:

- `project/plugins/SimWorld.Language/Services/CjkScriptGenerator.cs`

**Files to Create**:

- `project/tests/SimWorld.Tests.Unit/Language/GlyphGenerationTests.cs`

**Testing**:

- [ ] Test glyph for each semantic field uses correct radical
- [ ] Test glyph codes are stable
- [ ] Test stroke count calculation
- [ ] Test all glyph styles produce valid output
- Run `dotnet build && dotnet test`

---

### Task 18: Implement Glyph Simplification

**Priority**: Medium
**Complexity**: Medium
**Dependencies**: Task 17
**Estimated Effort**: Medium (3-4 hours)
**Status**: ✅ Completed

**Description**:
Implement glyph simplification logic for script reform, reducing stroke counts while maintaining semantic/phonetic information.

**Acceptance Criteria**:

- [ ] Method `SimplifyGlyph(Glyph original, int targetStrokes, int tick)` implemented
- [ ] Creates new glyph with reduced stroke count
- [ ] Sets `simplifiedFrom` to original glyph ID
- [ ] Maintains radical and phonetic (simplified forms)
- [ ] Assigns new PUA code for simplified version
- [ ] Sets style to `Simplified`
- [ ] Unit tests verify simplification properties

**Files to Modify**:

- `project/plugins/SimWorld.Language/Services/CjkScriptGenerator.cs`

**Files to Create**:

- `project/tests/SimWorld.Tests.Unit/Language/GlyphSimplificationTests.cs`

**Testing**:

- [ ] Test stroke count reduction
- [ ] Test simplified glyph links to original
- [ ] Test simplified glyph has new PUA code
- Run `dotnet build && dotnet test`

---

## Phase 4: ArangoDB Storage Layer (Tasks 19-24)

### Task 19: Create ArangoDB Collection Definitions

**Priority**: High
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Define ArangoDB document and edge collections for language entities.

**Acceptance Criteria**:

- [ ] AQL script created: `project/scripts/language/init-collections.aql`
- [ ] Document collections:
  - [ ] `languages`
  - [ ] `lexemes`
  - [ ] `orthforms`
  - [ ] `glyphs`
  - [ ] `sound_change_rules`
- [ ] Edge collections:
  - [ ] `lexeme_derives_from` (Lexeme → Lexeme)
  - [ ] `language_descends` (Language → Language)
  - [ ] `orthform_of` (OrthForm → Lexeme)
  - [ ] `glyph_evolves_from` (Glyph → Glyph)
- [ ] Graph definition: `language_graph`
- [ ] Script is idempotent (can run multiple times)

**Files to Create**:

- `project/scripts/language/init-collections.aql`

**Testing**:

- Run script against local ArangoDB instance
- Verify all collections created
- Verify graph definition exists

---

### Task 20: Create ArangoDB Indexes

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 19
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Create indexes for efficient querying of language entities and graph traversal.

**Acceptance Criteria**:

- [ ] AQL script created: `project/scripts/language/init-indexes.aql`
- [ ] Indexes created:
  - [ ] `languages`: \_key, family, parentLanguageId
  - [ ] `lexemes`: \_key, languageId, gloss, semanticField
  - [ ] `orthforms`: \_key, lexemeId, scriptId
  - [ ] `glyphs`: \_key, lexemeId, scriptId
  - [ ] `lexeme_derives_from`: \_from, \_to (for graph traversal)
  - [ ] `language_descends`: \_from, \_to
- [ ] Script is idempotent

**Files to Create**:

- `project/scripts/language/init-indexes.aql`

**Testing**:

- Run script against local ArangoDB
- Verify indexes exist with `db._collection('languages').getIndexes()`

---

### Task 21: Implement Language Repository

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 19, 20
**Estimated Effort**: Medium (4-5 hours)
**Status**: ⏳ Pending

**Description**:
Implement ArangoDB repository for Language CRUD operations.

**Acceptance Criteria**:

- [ ] Class `ArangoLanguageRepository : ILanguageRepository` created
- [ ] Implement `GetAsync(string id)` - get by document key
- [ ] Implement `GetByFamilyAsync(string family)` - filter by family
- [ ] Implement `CreateAsync(Language language)` - insert document
- [ ] Implement `UpdateAsync(Language language)` - update document
- [ ] All methods handle ArangoDB exceptions gracefully
- [ ] Integration tests verify CRUD operations

**Files to Create**:

- `project/plugins/SimWorld.Storage.ArangoDB/Repositories/ArangoLanguageRepository.cs`
- `project/tests/SimWorld.Tests.Integration/Language/LanguageRepositoryTests.cs`

**Testing**:

- [ ] Integration test: Create language
- [ ] Integration test: Get language by ID
- [ ] Integration test: Get languages by family
- [ ] Integration test: Update language
- Run `dotnet build && dotnet test`

---

### Task 22: Implement Lexeme Repository

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 19, 20
**Estimated Effort**: Medium (4-5 hours)
**Status**: ⏳ Pending

**Description**:
Implement ArangoDB repository for Lexeme CRUD operations with batch update support.

**Acceptance Criteria**:

- [ ] Class `ArangoLexemeRepository : ILexemeRepository` created
- [ ] Implement `GetAsync(string id)`
- [ ] Implement `GetByLanguageAsync(string languageId)` - returns all lexemes for language
- [ ] Implement `CreateAsync(Lexeme lexeme)` - creates document and etymology edge
- [ ] Implement `UpdateAsync(Lexeme lexeme)`
- [ ] Implement `UpdateBatchAsync(IReadOnlyList<Lexeme> lexemes)` - batch update for sound changes
- [ ] Integration tests verify operations

**Files to Create**:

- `project/plugins/SimWorld.Storage.ArangoDB/Repositories/ArangoLexemeRepository.cs`
- `project/tests/SimWorld.Tests.Integration/Language/LexemeRepositoryTests.cs`

**Testing**:

- [ ] Test create lexeme with etymology edge
- [ ] Test get by language returns all lexemes
- [ ] Test batch update (sound change scenario)
- Run `dotnet build && dotnet test`

---

### Task 23: Implement Etymology Service

**Priority**: High
**Complexity**: Complex
**Dependencies**: Task 22
**Estimated Effort**: Large (6-8 hours)
**Status**: ⏳ Pending

**Description**:
Implement ArangoDB graph traversal service for etymology chains and cognate finding.

**Acceptance Criteria**:

- [ ] Class `ArangoEtymologyService : IEtymologyService` created
- [ ] Implement `GetEtymologyChainAsync(string lexemeId)` using AQL graph traversal
- [ ] Traverses `lexeme_derives_from` edges backward (OUTBOUND)
- [ ] Returns list of `EtymologyNode` with lexeme, language, sound changes, depth
- [ ] Implement `FindCognatesAsync(string protoLexemeId)` - finds all descendants
- [ ] Traverses `lexeme_derives_from` edges forward (INBOUND)
- [ ] Returns list of `Cognate` with language, form, gloss
- [ ] AQL queries optimized (BFS, depth limit 50)
- [ ] Integration tests verify graph traversal

**Files to Create**:

- `project/plugins/SimWorld.Storage.ArangoDB/Repositories/ArangoEtymologyService.cs`
- `project/contracts/SimWorld.Abstractions/Language/Models/EtymologyNode.cs`
- `project/contracts/SimWorld.Abstractions/Language/Models/Cognate.cs`
- `project/tests/SimWorld.Tests.Integration/Language/EtymologyServiceTests.cs`

**Testing**:

- [ ] Test etymology chain: proto → classical → modern (3 levels)
- [ ] Test cognates: 1 proto → 3 daughter languages
- [ ] Test performance: 20 generations in < 50ms
- Run `dotnet build && dotnet test`

---

### Task 24: Implement OrthForm and Glyph Repositories

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 19, 20
**Estimated Effort**: Medium (3-4 hours)
**Status**: ⏳ Pending

**Description**:
Implement ArangoDB repositories for OrthForm and Glyph CRUD operations.

**Acceptance Criteria**:

- [ ] Class `ArangoOrthFormRepository : IOrthFormRepository` created
- [ ] Methods: GetAsync, GetByLexemeAsync, CreateAsync
- [ ] Class `ArangoGlyphRepository : IGlyphRepository` created
- [ ] Methods: GetAsync, GetByLexemeAsync, GetByScriptAsync, CreateAsync
- [ ] Both repositories handle edge creation (`orthform_of`, `glyph_evolves_from`)
- [ ] Integration tests verify operations

**Files to Create**:

- `project/plugins/SimWorld.Storage.ArangoDB/Repositories/ArangoOrthFormRepository.cs`
- `project/plugins/SimWorld.Storage.ArangoDB/Repositories/ArangoGlyphRepository.cs`
- `project/tests/SimWorld.Tests.Integration/Language/OrthFormRepositoryTests.cs`
- `project/tests/SimWorld.Tests.Integration/Language/GlyphRepositoryTests.cs`

**Testing**:

- Test create OrthForm and verify edge to lexeme
- Test get glyphs by script
- Run `dotnet build && dotnet test`

---

## Phase 5: ECS Systems (Tasks 25-32)

### Task 25: Define ECS Components

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 6
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Define ECS components (data-only structs) for language state in the simulation.

**Acceptance Criteria**:

- [ ] Components created in `project/plugins/SimWorld.Language/Components/`
- [ ] `LanguageComponent` struct: languageId, currentEra, lastEvolutionTick
- [ ] `LexiconComponent` struct: lexemeIds (List<string>)
- [ ] `SoundChangeStateComponent` struct: appliedRuleIds, pendingRuleIds
- [ ] All components are structs (value types)
- [ ] All components are data-only (no methods)
- [ ] Compiles without errors

**Files to Create**:

- `project/plugins/SimWorld.Language/Components/LanguageComponent.cs`
- `project/plugins/SimWorld.Language/Components/LexiconComponent.cs`
- `project/plugins/SimWorld.Language/Components/SoundChangeStateComponent.cs`

**Testing**:

- Run `dotnet build`
- Verify components are structs

---

### Task 26: Implement LanguageSplitSystem

**Priority**: High
**Complexity**: Complex
**Dependencies**: Task 21, 22, 25
**Estimated Effort**: Large (6-8 hours)
**Status**: ⏳ Pending

**Description**:
Implement ECS system for language splitting when cultures diverge geographically.

**Acceptance Criteria**:

- [ ] Class `LanguageSplitSystem` created in `project/plugins/SimWorld.Language/Systems/`
- [ ] Inherits from appropriate ECS base system
- [ ] Method `SplitLanguageAsync(Language parent, int tick, string reason)` implemented
- [ ] Creates daughter language with inherited phoneme inventory
- [ ] Copies all lexemes from parent to daughter
- [ ] Creates etymology edges for all copied lexemes
- [ ] Creates language descent edge (daughter → parent)
- [ ] Emits `LanguageSplitEvent` via IEventStore
- [ ] Event includes hash chain fields
- [ ] Unit tests with mocked repositories

**Files to Create**:

- `project/plugins/SimWorld.Language/Systems/LanguageSplitSystem.cs`
- `project/tests/SimWorld.Tests.Unit/Language/LanguageSplitSystemTests.cs`

**Testing**:

- [ ] Test split creates daughter with inherited properties
- [ ] Test split copies all lexemes
- [ ] Test split emits event with correct payload
- [ ] Test event hash chain integrity
- Run `dotnet build && dotnet test`

---

### Task 27: Implement SoundChangeSystem

**Priority**: High
**Complexity**: Complex
**Dependencies**: Task 13, 22, 25
**Estimated Effort**: Large (6-8 hours)
**Status**: ⏳ Pending

**Description**:
Implement ECS system for applying sound change rules to a language's lexemes.

**Acceptance Criteria**:

- [ ] Class `SoundChangeSystem` created in `project/plugins/SimWorld.Language/Systems/`
- [ ] Method `ApplySoundChangeAsync(Language language, SoundChangeRule rule, int tick)` implemented
- [ ] Loads all lexemes for language
- [ ] Applies sound change rule using `ISoundChangeEngine`
- [ ] Batch updates affected lexemes
- [ ] Tracks affected lexeme IDs and examples (before/after)
- [ ] Emits `SoundShiftEvent` with examples
- [ ] Event maintains hash chain integrity
- [ ] Unit tests with mocked dependencies

**Files to Create**:

- `project/plugins/SimWorld.Language/Systems/SoundChangeSystem.cs`
- `project/tests/SimWorld.Tests.Unit/Language/SoundChangeSystemTests.cs`

**Testing**:

- [ ] Test sound change affects matching lexemes
- [ ] Test sound change doesn't affect non-matching lexemes
- [ ] Test event includes correct examples
- [ ] Test batch update performance
- Run `dotnet build && dotnet test`

---

### Task 28: Implement LexemeGenerationSystem

**Priority**: Medium
**Complexity**: Medium
**Dependencies**: Task 22, 25
**Estimated Effort**: Medium (4-5 hours)
**Status**: ⏳ Pending

**Description**:
Implement ECS system for creating new lexemes through derivation or compounding.

**Acceptance Criteria**:

- [ ] Class `LexemeGenerationSystem` created
- [ ] Method `CreateDerivedLexemeAsync(Lexeme parent, string newForm, int tick)` - create via sound change
- [ ] Method `CreateCompoundLexemeAsync(List<Lexeme> components, int tick)` - create compound word
- [ ] Sets etymology links correctly
- [ ] Sets compound component IDs for compound words
- [ ] Emits `LexemeCreatedEvent`
- [ ] Unit tests verify lexeme creation

**Files to Create**:

- `project/plugins/SimWorld.Language/Systems/LexemeGenerationSystem.cs`
- `project/tests/SimWorld.Tests.Unit/Language/LexemeGenerationSystemTests.cs`

**Testing**:

- [ ] Test derived lexeme has etymology link
- [ ] Test compound lexeme has component list
- [ ] Test event emission
- Run `dotnet build && dotnet test`

---

### Task 29: Implement OrthographySystem

**Priority**: Medium
**Complexity**: Medium
**Dependencies**: Task 17, 24
**Estimated Effort**: Medium (4-5 hours)
**Status**: ⏳ Pending

**Description**:
Implement ECS system for generating orthographic forms (Latin and CJK) for lexemes.

**Acceptance Criteria**:

- [ ] Class `OrthographySystem` created
- [ ] Method `GenerateLatinFormAsync(Lexeme lexeme, string scriptId, int tick)` - create OrthForm
- [ ] Method `GenerateCjkFormAsync(Lexeme lexeme, string scriptId, string worldId, int tick)` - create Glyph
- [ ] Uses `ICjkScriptGenerator` for glyph generation
- [ ] Saves OrthForm and Glyph to repositories
- [ ] Updates lexeme with orthFormIds/glyphIds
- [ ] Unit tests verify form generation

**Files to Create**:

- `project/plugins/SimWorld.Language/Systems/OrthographySystem.cs`
- `project/tests/SimWorld.Tests.Unit/Language/OrthographySystemTests.cs`

**Testing**:

- [ ] Test Latin form generation
- [ ] Test CJK glyph generation
- [ ] Test lexeme updated with form IDs
- Run `dotnet build && dotnet test`

---

### Task 30: Implement ScriptReformSystem

**Priority**: Medium
**Complexity**: Complex
**Dependencies**: Task 18, 24
**Estimated Effort**: Large (5-7 hours)
**Status**: ⏳ Pending

**Description**:
Implement ECS system for script simplification reforms, reducing stroke counts for literacy improvement.

**Acceptance Criteria**:

- [ ] Class `ScriptReformSystem` created
- [ ] Method `SimplifyScriptAsync(string scriptId, int targetStrokeReduction, int tick)` implemented
- [ ] Loads all glyphs for script
- [ ] Simplifies each glyph using `ICjkScriptGenerator.SimplifyGlyph`
- [ ] Creates evolution edges (simplified → original)
- [ ] Calculates statistics (avg stroke reduction, affected count)
- [ ] Emits `ScriptReformEvent` with examples
- [ ] Unit tests verify simplification

**Files to Create**:

- `project/plugins/SimWorld.Language/Systems/ScriptReformSystem.cs`
- `project/tests/SimWorld.Tests.Unit/Language/ScriptReformSystemTests.cs`

**Testing**:

- [ ] Test all glyphs simplified
- [ ] Test evolution edges created
- [ ] Test statistics calculated correctly
- [ ] Test event emission
- Run `dotnet build && dotnet test`

---

### Task 31: Implement LanguageEvolutionSystem

**Priority**: High
**Complexity**: Complex
**Dependencies**: Task 26, 27, 28, 29, 30
**Estimated Effort**: Large (6-8 hours)
**Status**: ⏳ Pending

**Description**:
Implement master ECS system that orchestrates language evolution based on policy rules.

**Acceptance Criteria**:

- [ ] Class `LanguageEvolutionSystem` created
- [ ] Method `EvolveLanguageAsync(Language language, WorldContext context, int tick)` implemented
- [ ] Integrates with Microsoft.RulesEngine to evaluate policies
- [ ] Triggers sub-systems based on policy results:
  - [ ] Language split (LanguageSplitSystem)
  - [ ] Sound changes (SoundChangeSystem)
  - [ ] Script reforms (ScriptReformSystem)
- [ ] Passes world context to policy evaluation
- [ ] Unit tests with mocked sub-systems

**Files to Create**:

- `project/plugins/SimWorld.Language/Systems/LanguageEvolutionSystem.cs`
- `project/tests/SimWorld.Tests.Unit/Language/LanguageEvolutionSystemTests.cs`

**Testing**:

- [ ] Test policy triggers correct system
- [ ] Test multiple policies can trigger in one tick
- [ ] Test system orchestration
- Run `dotnet build && dotnet test`

---

### Task 32: Register Language Plugin

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 31
**Estimated Effort**: Small (1-2 hours)
**Status**: ⏳ Pending

**Description**:
Create plugin registration class to wire up all language systems and services with dependency injection.

**Acceptance Criteria**:

- [ ] Class `LanguagePlugin` created
- [ ] Implements plugin registration interface
- [ ] Registers all systems: LanguageEvolutionSystem, LanguageSplitSystem, etc.
- [ ] Registers all services: SoundChangeEngine, CjkScriptGenerator, etc.
- [ ] Registers all repositories: ArangoLanguageRepository, ArangoLexemeRepository, etc.
- [ ] Plugin loads successfully on simulation startup
- [ ] Integration test verifies all dependencies resolve

**Files to Create**:

- `project/plugins/SimWorld.Language/LanguagePlugin.cs`
- `project/tests/SimWorld.Tests.Integration/Language/LanguagePluginTests.cs`

**Testing**:

- [ ] Test plugin registration
- [ ] Test dependency resolution
- Run `dotnet build && dotnet test`

---

## Phase 6: Policy Integration (Tasks 33-35)

### Task 33: Define Language Evolution Policies

**Priority**: Medium
**Complexity**: Medium
**Dependencies**: None
**Estimated Effort**: Medium (3-4 hours)
**Status**: ⏳ Pending

**Description**:
Create Microsoft.RulesEngine policy JSON defining when language evolution events should trigger.

**Acceptance Criteria**:

- [ ] JSON file created: `project/plugins/SimWorld.Language/Policies/language-evolution-policies.json`
- [ ] Policy: "Elvish Classical Sound Shift" - applies palatalization to Elvish family
- [ ] Policy: "Script Simplification Threshold" - triggers reform if strokes > 12 and literacy < 30%
- [ ] Policy: "Language Split Condition" - splits if separation > 500km and years > 200
- [ ] Each policy has expression, success event, and context
- [ ] JSON validates against RulesEngine schema
- [ ] Policies are well-documented with comments

**Files to Create**:

- `project/plugins/SimWorld.Language/Policies/language-evolution-policies.json`

**Testing**:

- Validate JSON with RulesEngine
- Manual review for linguistic accuracy

---

### Task 34: Integrate RulesEngine with LanguageEvolutionSystem

**Priority**: Medium
**Complexity**: Medium
**Dependencies**: Task 31, 33
**Estimated Effort**: Medium (4-5 hours)
**Status**: ⏳ Pending

**Description**:
Integrate Microsoft.RulesEngine into LanguageEvolutionSystem to evaluate policies dynamically.

**Acceptance Criteria**:

- [ ] Load policies from JSON file on system initialization
- [ ] Create `RulesEngine` instance with loaded policies
- [ ] Prepare input parameters from Language and WorldContext
- [ ] Execute `ExecuteAllRulesAsync("LanguageEvolutionPolicies", input)`
- [ ] Parse results and trigger appropriate systems
- [ ] Handle policy success events correctly
- [ ] Unit tests verify policy evaluation

**Files to Modify**:

- `project/plugins/SimWorld.Language/Systems/LanguageEvolutionSystem.cs`

**Files to Create**:

- `project/tests/SimWorld.Tests.Unit/Language/PolicyEvaluationTests.cs`

**Testing**:

- [ ] Test policy matches condition and triggers system
- [ ] Test policy doesn't match and system not triggered
- [ ] Test multiple policies trigger in one evaluation
- Run `dotnet build && dotnet test`

---

### Task 35: Create Policy Testing Suite

**Priority**: Low
**Complexity**: Simple
**Dependencies**: Task 34
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Create comprehensive unit tests for all policy definitions.

**Acceptance Criteria**:

- [ ] Test suite created for each policy
- [ ] Test "Elvish Classical Sound Shift" triggers on correct era
- [ ] Test "Script Simplification" triggers on threshold
- [ ] Test "Language Split" triggers on conditions
- [ ] Test policies don't trigger outside conditions
- [ ] All tests pass

**Files to Create**:

- `project/tests/SimWorld.Tests.Unit/Language/PolicyTests.cs`

**Testing**:

- Run `dotnet test`
- Verify all policy scenarios covered

---

## Phase 7: Event Sourcing Integration (Tasks 36-39)

### Task 36: Create Language Event Schemas

**Priority**: High
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Create JSON schemas for all language event payloads.

**Acceptance Criteria**:

- [ ] Schema created: `project/schemas/events/language-split.event.schema.json`
- [ ] Payload fields: parentLanguageId, splitReason, initialDivergence, inheritedLexemeCount, inheritedPhonemes
- [ ] Schema created: `project/schemas/events/sound-shift.event.schema.json`
- [ ] Payload fields: ruleId, pattern, affectedLexemeCount, examples
- [ ] Schema created: `project/schemas/events/script-reform.event.schema.json`
- [ ] Payload fields: reformName, reformType, affectedGlyphCount, averageStrokeReduction, exampleChanges
- [ ] Schema created: `project/schemas/events/lexeme-created.event.schema.json`
- [ ] Payload fields: languageId, gloss, abstractPhonology, semanticField, creationType, compoundComponents
- [ ] All schemas validate successfully

**Files to Create**:

- `project/schemas/events/language-split.event.schema.json`
- `project/schemas/events/sound-shift.event.schema.json`
- `project/schemas/events/script-reform.event.schema.json`
- `project/schemas/events/lexeme-created.event.schema.json`

**Testing**:

- Run `task validate-schemas`
- Create sample event JSONs

---

### Task 37: Generate Event Payload DTOs

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 36
**Estimated Effort**: Small (1-2 hours)
**Status**: ⏳ Pending

**Description**:
Generate C# DTOs for event payloads using QuickType.

**Acceptance Criteria**:

- [ ] Run `task generate-dtos`
- [ ] DTOs generated in `project/contracts/SimWorld.Abstractions/Generated/Events/`
- [ ] Classes: LanguageSplitPayloadDto, SoundShiftPayloadDto, ScriptReformPayloadDto, LexemeCreatedPayloadDto
- [ ] All DTOs compile without errors

**Files to Create**:

- `project/contracts/SimWorld.Abstractions/Generated/Events/LanguageSplitPayloadDto.cs`
- `project/contracts/SimWorld.Abstractions/Generated/Events/SoundShiftPayloadDto.cs`
- `project/contracts/SimWorld.Abstractions/Generated/Events/ScriptReformPayloadDto.cs`
- `project/contracts/SimWorld.Abstractions/Generated/Events/LexemeCreatedPayloadDto.cs`

**Testing**:

- Run `dotnet build`

---

### Task 38: Implement Event Emitters in Systems

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 37
**Estimated Effort**: Medium (4-5 hours)
**Status**: ⏳ Pending

**Description**:
Update all language systems to emit events via IEventStore with proper hash chain integrity.

**Acceptance Criteria**:

- [ ] LanguageSplitSystem emits LanguageSplitEvent
- [ ] SoundChangeSystem emits SoundShiftEvent
- [ ] ScriptReformSystem emits ScriptReformEvent
- [ ] LexemeGenerationSystem emits LexemeCreatedEvent
- [ ] All events include: tick, entityId, payload, previousHash, hash
- [ ] Events use SHA256 for hash computation
- [ ] Events maintain causal chain (causalEventId, causalChainId)
- [ ] Unit tests verify event structure

**Files to Modify**:

- `project/plugins/SimWorld.Language/Systems/LanguageSplitSystem.cs`
- `project/plugins/SimWorld.Language/Systems/SoundChangeSystem.cs`
- `project/plugins/SimWorld.Language/Systems/ScriptReformSystem.cs`
- `project/plugins/SimWorld.Language/Systems/LexemeGenerationSystem.cs`

**Testing**:

- [ ] Test each system emits event with correct payload
- [ ] Test hash chain integrity
- [ ] Test causal chain links
- Run `dotnet build && dotnet test`

---

### Task 39: Implement Event Projectors

**Priority**: High
**Complexity**: Complex
**Dependencies**: Task 38
**Estimated Effort**: Large (6-8 hours)
**Status**: ⏳ Pending

**Description**:
Implement projectors to rebuild language state from event history (event replay support).

**Acceptance Criteria**:

- [ ] Class `LanguageSplitProjector` created in `project/plugins/SimWorld.Projectors/`
- [ ] Recreates language entity and lexeme copies from LanguageSplitEvent
- [ ] Class `SoundShiftProjector` - reapplies sound changes to lexemes
- [ ] Class `ScriptReformProjector` - recreates simplified glyphs
- [ ] Class `LexemeCreatedProjector` - recreates lexeme entities
- [ ] All projectors update ArangoDB state
- [ ] Integration tests verify replay accuracy

**Files to Create**:

- `project/plugins/SimWorld.Projectors/Language/LanguageSplitProjector.cs`
- `project/plugins/SimWorld.Projectors/Language/SoundShiftProjector.cs`
- `project/plugins/SimWorld.Projectors/Language/ScriptReformProjector.cs`
- `project/plugins/SimWorld.Projectors/Language/LexemeCreatedProjector.cs`
- `project/tests/SimWorld.Tests.Integration/Language/EventReplayTests.cs`

**Testing**:

- [ ] Test replay of language split event
- [ ] Test replay of sound shift event
- [ ] Test replay of full event sequence
- [ ] Test replayed state matches original state
- Run `dotnet build && dotnet test`

---

## Phase 8: UI Queries & Testing (Tasks 40-42)

### Task 40: Create UI Query APIs

**Priority**: Medium
**Complexity**: Medium
**Dependencies**: Task 23
**Estimated Effort**: Medium (4-5 hours)
**Status**: ⏳ Pending

**Description**:
Create query APIs for UI to display etymology chains, multi-script forms, and language family trees.

**Acceptance Criteria**:

- [ ] Class `LanguageQueryService` created
- [ ] Method `GetEtymologyChainAsync(string lexemeId)` - full derivation path
- [ ] Method `FindCognatesAsync(string protoLexemeId)` - related words
- [ ] Method `GetMultiScriptFormsAsync(string lexemeId)` - all OrthForms and Glyphs
- [ ] Method `GetLanguageFamilyTreeAsync(string languageId)` - language descent tree
- [ ] All queries return structured DTOs for UI consumption
- [ ] Unit tests verify query results

**Files to Create**:

- `project/plugins/SimWorld.Language/Services/LanguageQueryService.cs`
- `project/tests/SimWorld.Tests.Unit/Language/LanguageQueryServiceTests.cs`

**Testing**:

- [ ] Test etymology query returns complete chain
- [ ] Test cognate query finds all descendants
- [ ] Test multi-script query returns both Latin and CJK
- Run `dotnet build && dotnet test`

---

### Task 41: Create Oracle Test Data

**Priority**: Medium
**Complexity**: Medium
**Dependencies**: Task 40
**Estimated Effort**: Medium (4-5 hours)
**Status**: ⏳ Pending

**Description**:
Create canonical test data for etymology chains and cognates to verify query correctness.

**Acceptance Criteria**:

- [ ] JSON file created: `project/tests/SimWorld.Tests.Oracle/Language/Fixtures/etymology-test-data.json`
- [ ] Canonical test case: Proto-Elvish → Classical → Modern (3 generations)
- [ ] Canonical test case: 1 proto-lexeme → 3 cognates (language split)
- [ ] Canonical test case: Compound word etymology (2 components)
- [ ] Oracle tests created: `EtymologyOracleTests.cs`, `CognateOracleTests.cs`
- [ ] All oracle tests pass

**Files to Create**:

- `project/tests/SimWorld.Tests.Oracle/Language/Fixtures/etymology-test-data.json`
- `project/tests/SimWorld.Tests.Oracle/Language/EtymologyOracleTests.cs`
- `project/tests/SimWorld.Tests.Oracle/Language/CognateOracleTests.cs`

**Testing**:

- Run `dotnet test --filter "Category=Oracle"`
- Verify results match canonical data exactly

---

### Task 42: Create End-to-End Workflow Test

**Priority**: High
**Complexity**: Complex
**Dependencies**: All previous tasks
**Estimated Effort**: Large (6-8 hours)
**Status**: ⏳ Pending

**Description**:
Create comprehensive end-to-end test that exercises the complete language evolution workflow.

**Acceptance Criteria**:

- [ ] Test created: `CompleteLanguageEvolution_WorkflowTest`
- [ ] Test steps:
  1. Create proto-language with 100 lexemes
  2. Split into Classical language
  3. Apply palatalization sound change
  4. Generate CJK glyphs for all lexemes
  5. Simplify script
  6. Query etymology chain
  7. Find cognates
  8. Verify hash chain integrity
- [ ] Test verifies all state transitions
- [ ] Test verifies all events emitted correctly
- [ ] Test passes consistently

**Files to Create**:

- `project/tests/SimWorld.Tests.Integration/Language/EndToEndWorkflowTests.cs`

**Testing**:

- Run `dotnet test --filter "FullyQualifiedName~EndToEnd"`
- Verify test completes in reasonable time (< 10 seconds)

---

## Summary

### Phase Progress

| Phase                         | Tasks | Status         | Dependencies   |
| ----------------------------- | ----- | -------------- | -------------- |
| Phase 1: Foundation           | 1-8   | ⏳ Not Started | None           |
| Phase 2: Sound Change Engine  | 9-13  | ⏳ Not Started | Phase 1        |
| Phase 3: CJK Script Generator | 14-18 | ⏳ Not Started | Phase 1        |
| Phase 4: ArangoDB Storage     | 19-24 | ⏳ Not Started | Phase 1        |
| Phase 5: ECS Systems          | 25-32 | ⏳ Not Started | Phases 2, 3, 4 |
| Phase 6: Policy Integration   | 33-35 | ⏳ Not Started | Phase 5        |
| Phase 7: Event Sourcing       | 36-39 | ⏳ Not Started | Phases 5, 6    |
| Phase 8: UI Queries & Testing | 40-42 | ⏳ Not Started | All phases     |

### Critical Path

1. **Week 1-2**: Phases 1 (Foundation) - Schemas, DTOs, contracts
2. **Week 3**: Phases 2-3 (Engines) - Sound changes and glyph generation
3. **Week 4**: Phase 4 (Storage) - ArangoDB repositories and graph queries
4. **Week 5-6**: Phase 5 (Systems) - ECS systems implementation
5. **Week 7**: Phases 6-7 (Policies & Events) - RulesEngine and event sourcing
6. **Week 8**: Phase 8 (Testing) - Oracle tests and E2E validation

### Next Steps

1. Begin with **Task 1**: Create Language JSON Schema
2. Work sequentially through Phase 1 (Foundation)
3. Run `dotnet build && dotnet test` after each task
4. Update task status in this file as tasks complete
5. Mark tasks ✅ Done when all acceptance criteria met

---

**Task List Status**: Ready for implementation
**Total Estimated Effort**: 6-8 weeks (1 developer)
