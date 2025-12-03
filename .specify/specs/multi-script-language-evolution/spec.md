# Specification: Multi-Script Language Evolution System

**Feature Name**: Multi-Script Language Evolution System
**RFC Reference**: `docs/rfcs/003-multi-script-language-evolution.md`
**Created**: 2025-12-02
**Status**: Draft

---

## 1. Feature Overview

### What is being built?

A comprehensive language evolution system for Sim-World that supports:

- Multiple writing systems (Latin-style alphabetic scripts AND CJK-style logographic scripts) for the same language
- Historical sound changes that transform words over time
- Script evolution and reform (simplification, standardization)
- Full etymology tracking from proto-languages to modern forms
- Abstract lexemes (language-independent meanings) with script-specific surface representations

### Why is it needed?

Languages in Sim-World should feel authentic and deep:

- **Traceability**: Every word should have a documented history back to proto-forms
- **Cultural Diversity**: Different cultures should be able to use different scripts for the same language (like Japanese using kanji, hiragana, katakana)
- **Evolution**: Languages should change realistically over thousands of years
- **Authenticity**: Players should be able to click any word and see "why does this word exist?"

### Who will use it?

- **Simulation Engine**: Automatically evolves languages as cultures diverge
- **World Builders**: Create proto-languages and define sound change rules
- **Players**: Explore etymology, compare scripts, understand linguistic history
- **Modders**: Add custom language families with specific evolution patterns

---

## 2. Requirements

### Functional Requirements

#### FR1: Three-Layer Architecture

- **MUST** separate lexemes (abstract meanings) from orthography (script-specific forms)
- **MUST** support multiple orthographic representations per lexeme
- **MUST** maintain clear boundaries: Lexeme → OrthForm (Latin) AND Lexeme → Glyph (CJK)

#### FR2: Lexeme Management

- **MUST** store abstract phonology separate from surface representations
- **MUST** track semantic fields (WATER, EARTH, FIRE, etc.)
- **MUST** track part of speech (NOUN, VERB, etc.)
- **MUST** support compound words with component tracking
- **MUST** maintain etymology links to parent lexemes (including Primordial Language per RFC-004)

#### FR3: Sound Change Engine

- **MUST** apply rule-based sound changes to lexemes
- **MUST** support linguistic notation (e.g., `k → tʃ / _[ie]` for palatalization)
- **MUST** support conditional rules (environment, era, language family)
- **MUST** support probabilistic application (not all changes happen 100%)
- **MUST** maintain derivation history (which rules were applied)

#### FR4: Latin-Style Orthography

- **MUST** generate surface forms from abstract phonology
- **MUST** track IPA pronunciation separate from orthography
- **MUST** support multiple scripts per language (Latin, Runic, etc.)
- **MUST** maintain derivation chains (sound changes applied to create this form)

#### FR5: CJK-Style Glyphs

- **MUST** generate glyphs from semantic radicals + phonetic components
- **MUST** assign stable Unicode PUA (Private Use Area) code points
- **MUST** track glyph composition (radical + phonetic + sub-parts)
- **MUST** support multiple glyph styles (Oracle, Seal, Regular, Simplified)
- **MUST** track stroke count for each glyph

#### FR6: Script Evolution

- **MUST** support script reform events (simplification, standardization)
- **MUST** track pre-reform and post-reform glyph versions
- **MUST** calculate stroke reduction statistics
- **MUST** maintain glyph evolution edges in graph database

#### FR7: Language Family Trees

- **MUST** track language descent relationships (proto → classical → modern)
- **MUST** support language splits (geographic isolation, cultural divergence)
- **MUST** inherit phoneme inventory from parent languages
- **MUST** track branch tick (when language split occurred)

#### FR8: Etymology Tracking

- **MUST** use graph edges for etymology (`lexeme_derives_from`)
- **MUST** support cross-language etymology (cognates)
- **MUST** support etymology from Primordial Language (RFC-004)
- **MUST** track full derivation path (proto-form → sound changes → modern form)

#### FR9: Event Sourcing Integration

- **MUST** emit `LanguageSplit` events when languages diverge
- **MUST** emit `SoundShift` events when sound changes apply
- **MUST** emit `ScriptReform` events when writing systems change
- **MUST** emit `LexemeCreated` events for new words (borrowing, compounding)
- **MUST** maintain hash chain integrity for all language events

#### FR10: Graph Database Integration

- **MUST** use ArangoDB document collections for entities (languages, lexemes, orthforms, glyphs)
- **MUST** use ArangoDB edge collections for relationships (etymologies, language descent, glyph evolution)
- **MUST** support AQL queries for etymology chains
- **MUST** support AQL queries for cognate finding

### Non-Functional Requirements

#### NFR1: Performance

- **MUST** apply sound change rules in < 100ms for 10,000 lexemes
- **MUST** query etymology chain (20 generations) in < 50ms
- **SHOULD** cache computed glyph codes to avoid recomputation

#### NFR2: Determinism

- **MUST** generate stable glyph codes using hash-based PUA assignment
- **MUST** produce identical results given same seed and rules
- **MUST** maintain referential integrity in graph relationships

#### NFR3: Scalability

- **MUST** support 100+ languages per world
- **MUST** support 50,000+ lexemes per language
- **MUST** support 10,000+ glyphs per CJK-style script

#### NFR4: Extensibility

- **MUST** allow adding new semantic fields without breaking existing data
- **MUST** allow adding new sound change rule types
- **MUST** allow adding new glyph styles
- **SHOULD** support plugin-based radical systems for different cultural aesthetics

#### NFR5: Maintainability

- **MUST** use JSON Schema for all domain models (Language, Lexeme, OrthForm, Glyph)
- **MUST** generate C# DTOs from schemas using QuickType
- **MUST** document all sound change notation in code comments
- **SHOULD** provide comprehensive unit tests for sound change engine

---

## 3. User Stories

### US1: Language Family Creation

**As a** simulation engine
**I want** to create a new proto-language with phoneme inventory
**So that** daughter languages can inherit consistent sound patterns

**Acceptance Criteria:**

- [ ] Can create Language with consonants, vowels, diphthongs
- [ ] Can define syllable templates with probability weights
- [ ] Can set ParentLanguageId to null for proto-languages
- [ ] Language receives unique ID and creation tick

### US2: Language Split

**As a** world simulation
**I want** to split a language into daughter languages when cultures diverge
**So that** linguistic diversity emerges naturally over time

**Acceptance Criteria:**

- [ ] Can trigger language split based on geographic separation
- [ ] Daughter language inherits parent's phoneme inventory
- [ ] Daughter language inherits parent's lexemes as starting vocabulary
- [ ] `LanguageSplit` event emitted with hash chain integrity
- [ ] Graph edge created: daughter -[evolves_from]-> parent

### US3: Sound Change Application

**As a** language evolution system
**I want** to apply sound change rules to lexemes
**So that** languages transform realistically over centuries

**Acceptance Criteria:**

- [ ] Can define SoundChangeRule with pattern, replacement, environment
- [ ] Can apply rule with probability < 1.0 (not always applied)
- [ ] Affected lexemes updated with new phonology
- [ ] Derivation history tracks which rules were applied
- [ ] `SoundShift` event emitted with affected lexeme IDs and examples

### US4: Word Creation

**As a** language system
**I want** to create new lexemes through derivation or compounding
**So that** vocabularies expand over time

**Acceptance Criteria:**

- [ ] Can create lexeme with gloss, semantic field, abstract phonology
- [ ] Can set EtymologyId to link to parent lexeme
- [ ] Can set CompoundComponents for compound words
- [ ] Etymology edge created: lexeme -[derives_from]-> parent
- [ ] `LexemeCreated` event emitted

### US5: Latin Script Generation

**As a** orthography system
**I want** to generate surface forms for lexemes in Latin-style scripts
**So that** alphabetic writing systems are represented

**Acceptance Criteria:**

- [ ] Can generate OrthForm from lexeme's abstract phonology
- [ ] Can apply orthographic rules (e.g., sound changes affect spelling)
- [ ] Can store IPA pronunciation separate from surface form
- [ ] OrthForm tracks derivation chain

### US6: CJK Glyph Generation

**As a** script system
**I want** to generate CJK-style glyphs with radicals and phonetic components
**So that** logographic writing systems are represented

**Acceptance Criteria:**

- [ ] Can select radical based on semantic field
- [ ] Can generate phonetic component from abstract phonology
- [ ] Can assign stable PUA code point (deterministic, no collisions)
- [ ] Glyph tracks radical, phonetic, components, stroke count
- [ ] Multiple glyph styles supported (Oracle, Regular, Simplified)

### US7: Script Reform

**As a** cultural system
**I want** to simplify a CJK-style script to improve literacy
**So that** writing systems evolve like real-world script reforms

**Acceptance Criteria:**

- [ ] Can trigger script simplification reform
- [ ] Can reduce stroke counts for affected glyphs
- [ ] New simplified glyphs created with SimplifiedFrom links
- [ ] Graph edges created: new_glyph -[evolves_from]-> old_glyph
- [ ] `ScriptReform` event emitted with statistics

### US8: Etymology Exploration

**As a** player
**I want** to click on a word and see its complete etymology
**So that** I understand the linguistic history behind place names and terms

**Acceptance Criteria:**

- [ ] Can query etymology chain using AQL graph traversal
- [ ] Returns list of ancestor forms with languages and sound changes
- [ ] Can trace back to proto-language or Primordial Language
- [ ] Can show compound word components with their etymologies

### US9: Multi-Script Display

**As a** player
**I want** to see the same word in multiple scripts side-by-side
**So that** I understand how different cultures write the same concept

**Acceptance Criteria:**

- [ ] Can query all OrthForms for a lexeme
- [ ] Can query all Glyphs for a lexeme
- [ ] Returns Latin surface form with IPA
- [ ] Returns CJK glyph with code, radical, strokes, style

### US10: Cognate Discovery

**As a** linguist player
**I want** to find cognates (related words) across languages
**So that** I can study language family relationships

**Acceptance Criteria:**

- [ ] Can query all descendants of a proto-lexeme
- [ ] Returns cognates with language name, form, gloss
- [ ] Shows which sound changes diverged the forms

---

## 4. Success Criteria

### Core Functionality

- [ ] Can create proto-languages with phoneme inventories
- [ ] Can split languages with inherited vocabularies
- [ ] Can apply sound change rules to evolve lexemes
- [ ] Can generate Latin-style orthographic forms
- [ ] Can generate CJK-style glyphs with radicals
- [ ] Can trigger script reforms with simplification
- [ ] Can track full etymology chains back to proto-forms
- [ ] All language events maintain hash chain integrity

### Performance

- [ ] Sound change application processes 10,000 lexemes in < 100ms
- [ ] Etymology queries (20 generations) complete in < 50ms
- [ ] Glyph code generation is deterministic and collision-free

### Data Integrity

- [ ] All graph edges maintain referential integrity
- [ ] All events have valid previousHash references
- [ ] All etymologies trace back to proto-language or Primordial Language
- [ ] No orphaned lexemes (all have valid LanguageId)

### Extensibility

- [ ] New semantic fields can be added without schema migration
- [ ] New sound change rule types can be added via inheritance
- [ ] New glyph styles can be added without breaking existing glyphs

### Testing

- [ ] Unit tests for sound change engine (pattern matching, application)
- [ ] Unit tests for glyph generation (radical selection, PUA assignment)
- [ ] Integration tests for language split workflow
- [ ] Integration tests for script reform workflow
- [ ] Oracle tests for etymology query correctness

---

## 5. Out of Scope

### Explicitly NOT Part of This Feature

#### Language Semantics

- **NOT** implementing grammar rules or syntax
- **NOT** implementing word order or sentence structure
- **NOT** implementing morphology (prefixes, suffixes, inflections)
- **REASON**: These are complex linguistic features that require separate RFCs

#### Pronunciation Simulation

- **NOT** generating audio pronunciations
- **NOT** simulating phonetic drift in spoken language
- **REASON**: Audio generation is not a core sim-world feature

#### Script Rendering

- **NOT** rendering actual glyph fonts or SVG graphics
- **NOT** creating visual representations of characters
- **REASON**: UI rendering is handled by frontend, not simulation engine

#### Natural Language Processing

- **NOT** parsing or understanding human-readable text
- **NOT** translating between languages
- **REASON**: Sim-world generates languages, doesn't process natural language

#### Real-World Language Data

- **NOT** importing real-world language datasets (e.g., Swadesh lists)
- **NOT** modeling specific real-world language families (Indo-European, Sino-Tibetan)
- **REASON**: Sim-world creates fictional languages, not simulations of real ones

### Future Enhancements (Consider Later)

#### Morphology System (RFC-016)

- Prefixes, suffixes, infixes
- Noun cases, verb conjugations
- Derivational morphology (verb → noun, noun → adjective)

#### Grammar and Syntax (RFC-017)

- Word order (SOV, SVO, VSO)
- Agreement (subject-verb, noun-adjective)
- Complex clauses and embedding

#### Borrowing and Contact (RFC-018)

- Loanwords from neighboring languages
- Creole formation
- Language contact effects

#### Dialect Variation (RFC-019)

- Regional dialects within a language
- Sociolinguistic variation (formal vs informal)
- Code-switching

#### Writing System Adoption (RFC-020)

- Cultures adopting foreign scripts
- Script mixing (like Japanese kanji + hiragana)
- Transliteration systems

---

## 6. Integration Points

### Depends On

- **RFC-001**: Core world architecture and event sourcing
- **RFC-002**: Event sourcing and hash chain infrastructure
- **RFC-004**: Primordial language and canonical time (for early language seeding)

### Provides For

- **RFC-007**: Species evolution (species names have etymologies)
- **RFC-009**: Culture system (culture names, place names have etymologies)
- **RFC-010**: Settlement system (settlement names traced to founding language)

### Graph Database Schema

**Document Collections:**

- `languages` - Language entities
- `lexemes` - Word meanings with abstract phonology
- `orthforms` - Latin-style surface representations
- `glyphs` - CJK-style characters
- `sound_change_rules` - Versioned rule sets

**Edge Collections:**

- `lexeme_derives_from` - Etymology edges
- `language_descends` - Language family tree
- `orthform_of` - Lexeme → OrthForm relationship
- `glyph_evolves_from` - Script reform edges

### Event Types

- `LanguageSplit` - New language branches from parent
- `SoundShift` - Sound change rule applied
- `ScriptReform` - Writing system simplification/standardization
- `LexemeCreated` - New word created (derivation, borrowing, compounding)

---

## 7. Examples

### Example 1: Language Evolution Chain

**Proto-Elvish (Tick 0)**

- Lexeme: `lex_river_proto`
- AbstractPhonology: `lin`
- Gloss: "river"
- Language: Proto-Elvish

**Classical Elvish (Tick 10000)**

- Sound change: None (conservative)
- Lexeme: `lex_river_classical`
- AbstractPhonology: `lin`
- Etymology: `lex_river_proto`

**Modern Elvish (Tick 20000)**

- Sound change: `k → tʃ / _[ie]` (palatalization)
- Lexeme: `lex_river_modern`
- AbstractPhonology: `lin` (unchanged, but `king` becomes `tʃing`)
- Etymology: `lex_river_classical`

**Latin Script**: `linvaar` (great-river)
**CJK Script**: 氵林 (water-radical + LIN phonetic)

### Example 2: Script Reform

**Before Reform (Regular Style)**

- Glyph for "river": U+E001
- Radical: WATER (氵)
- Phonetic: LIN
- Strokes: 12

**After Simplification (Simplified Style)**

- Glyph for "river": U+E101
- Radical: WATER (氵) - simplified
- Phonetic: LIN - reduced
- Strokes: 7
- SimplifiedFrom: U+E001

---

## 8. Validation

### How to Verify This Specification

1. **Trace a word**: Pick any lexeme, traverse etymology edges back to proto-language
2. **Compare scripts**: Same lexeme should have both Latin OrthForm and CJK Glyph
3. **Apply sound change**: Define a rule, apply it, verify affected lexemes updated
4. **Reform script**: Trigger simplification, verify new glyphs created with evolution edges
5. **Find cognates**: Query proto-lexeme descendants across multiple languages

### Test Scenarios

**Scenario 1: Proto-Language Bootstrap**

1. Create proto-language with 100 lexemes
2. Verify all lexemes have abstractPhonology and semanticField
3. Verify no etymologyId (these are root forms)

**Scenario 2: Language Split**

1. Split proto-language into 2 daughters
2. Verify daughters inherit 100 lexemes each
3. Verify etymologies link daughter lexemes to proto lexemes

**Scenario 3: Sound Change Cascade**

1. Apply palatalization rule to Modern Elvish
2. Verify affected lexemes (kino → tʃino)
3. Verify unaffected lexemes unchanged
4. Verify SoundShift event emitted

**Scenario 4: Multi-Script Word**

1. Create lexeme "river"
2. Generate Latin OrthForm: "linvaar"
3. Generate CJK Glyph: U+E001 (氵 + LIN)
4. Verify both forms link to same lexeme

**Scenario 5: Etymology Query**

1. Query etymology for "tʃinolvar" (king-river = royal canal)
2. Verify chain: proto "kino" → classical "kino" → modern "tʃino" (palatalization)
3. Verify compound components: tʃino + olvar

---

## 9. Open Questions

### Questions to Resolve Before Implementation

1. **Phoneme Inventory Format**: Should phonemes be stored as IPA strings or as structured objects?
2. **Sound Change Priority**: If multiple rules match, how do we determine application order?
3. **Glyph Collision Handling**: If hash collision occurs in PUA assignment, what's the fallback?
4. **Etymology Ambiguity**: How do we handle uncertain etymologies (e.g., "possibly from X or Y")?
5. **Script Mixing**: Should we support mixed scripts (like Japanese kanji + hiragana) in Phase 1?
6. **Performance Optimization**: Should we pre-compute glyph codes or generate on-demand?
7. **Radical Consistency**: Should radicals be shared across all CJK-style scripts or script-specific?

---

**Next Steps:**

1. Review this specification with stakeholders
2. Create technical plan (plan.md) - HOW to implement
3. Break down into actionable tasks (tasks.md)
4. Begin Phase 1 implementation
