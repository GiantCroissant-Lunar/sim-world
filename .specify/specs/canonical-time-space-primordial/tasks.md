# Task List: Canonical Time, Space & Primordial Language

**Based on Plan**: `.specify/specs/canonical-time-space-primordial/plan.md`
**Based on Spec**: `.specify/specs/canonical-time-space-primordial/spec.md`
**RFC Reference**: `docs/rfcs/004-canonical-time-primordial-language.md`
**Created**: 2025-12-02
**Last Updated**: 2025-12-02

---

## Overview

**Total Tasks**: 38
**Estimated Effort**: Very Large (5-7 weeks)
**Current Phase**: Phase 1 - Canonical Time Foundation

This task list implements three foundational substrate systems: Canonical Time (ticks + calendars), Canonical Space (length/area + scale), and Primordial Language (true names + etymology).

---

## Phase 1: Canonical Time Foundation (Tasks 1-5)

### Task 1: Create CanonicalTick Value Type

**Priority**: High
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Small (2-3 hours)
**Status**: ✅ Done

**Description**:
Create the `CanonicalTick` immutable value type (readonly record struct) to represent absolute simulation time.

**Acceptance Criteria**:

- [x] Struct created: `CanonicalTick(long Value)`
- [x] Genesis constant: `CanonicalTick.Genesis = new(0)`
- [x] Methods: Next(), Add(long), Subtract(long)
- [x] Comparison operators: <, >, <=, >=, ==, !=
- [x] IComparable<CanonicalTick> implemented
- [x] ToString() returns "Tick {Value}"
- [x] XML documentation complete
- [x] Unit tests verify all operators and methods

**Files to Create**:

- `project/contracts/SimWorld.Abstractions/Time/CanonicalTick.cs`
- `project/tests/SimWorld.Tests.Unit/Time/CanonicalTickTests.cs`

**Testing**:

- [x] Test Genesis constant is 0
- [x] Test Next() increments by 1
- [x] Test Add(100) adds correctly
- [x] Test comparison operators
- [x] Test value equality
- [x] Run `dotnet build && dotnet test` (30 tests passed)

---

### Task 2: Create ICalendar Interface

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 1
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Define the `ICalendar` interface for cultural calendar implementations.

**Acceptance Criteria**:

- [ ] Interface created in `SimWorld.Abstractions/Time/`
- [ ] Property: `CanonicalTick OriginTick { get; }`
- [ ] Property: `string? CultureId { get; }`
- [ ] Method: `string? FormatDate(CanonicalTick tick)` - returns null if tick < originTick
- [ ] Method: `CanonicalTick? ParseDate(string dateString)` - returns null if invalid
- [ ] XML documentation complete with examples
- [ ] Interface compiles without errors

**Files to Create**:

- `project/contracts/SimWorld.Abstractions/Time/ICalendar.cs`

**Testing**:

- Run `dotnet build`
- Verify interface contract is correct

---

### Task 3: Create CalendarDefinition Model

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 1
**Estimated Effort**: Medium (3-4 hours)
**Status**: ⏳ Pending

**Description**:
Create the `CalendarDefinition` record for JSON-driven calendar definitions, supporting eras, cycles, and leap rules.

**Acceptance Criteria**:

- [ ] CalendarDefinition record: id, name, cultureId, originTick, eras, cycles, leapRules, overflowBehavior
- [ ] CalendarEra record: name, startTick, resetsYearCount
- [ ] CalendarCycle record: name, length, unit, nestedIn
- [ ] LeapRules record: baseYearLength, rules
- [ ] LeapRule record: frequency, offset, daysAdded, exception
- [ ] EraOverflowBehavior enum: ContinueCounting, ResetToOne, NegativeYears
- [ ] All models use `required` for non-nullable fields
- [ ] Unit tests verify model construction

**Files to Create**:

- `project/contracts/SimWorld.Abstractions/Time/CalendarDefinition.cs`
- `project/contracts/SimWorld.Abstractions/Time/CalendarEra.cs`
- `project/contracts/SimWorld.Abstractions/Time/CalendarCycle.cs`
- `project/contracts/SimWorld.Abstractions/Time/LeapRules.cs`
- `project/contracts/SimWorld.Abstractions/Time/EraOverflowBehavior.cs`
- `project/tests/SimWorld.Tests.Unit/Time/CalendarDefinitionTests.cs`

**Testing**:

- Test model creation with various era configurations
- Run `dotnet build && dotnet test`

---

### Task 4: Implement ElvishCalendar Example

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 2
**Estimated Effort**: Medium (4-5 hours)
**Status**: ⏳ Pending

**Description**:
Implement a code-based calendar example (ElvishCalendar) demonstrating ICalendar usage with eras and year formatting.

**Acceptance Criteria**:

- [ ] Class created: `ElvishCalendar : ICalendar`
- [ ] OriginTick = 10,500,000
- [ ] CultureId = "culture_elvish_highborn"
- [ ] FormatDate implements era-based year calculation:
  - [ ] First Age: tick 10,500,000 to 13,499,999
  - [ ] Second Age: tick 13,500,000+
  - [ ] Returns "Year {X} of the {Ordinal} Age"
- [ ] FormatDate returns null if tick < OriginTick
- [ ] ParseDate reverses FormatDate (basic implementation)
- [ ] Unit tests verify era transitions

**Files to Create**:

- `project/plugins/SimWorld.Time/Calendars/ElvishCalendar.cs`
- `project/tests/SimWorld.Tests.Unit/Time/ElvishCalendarTests.cs`

**Testing**:

- [ ] Test tick 10,500,000 → "Year 1 of the First Age"
- [ ] Test tick 11,000,000 → "Year 167 of the First Age"
- [ ] Test tick 13,500,000 → "Year 1 of the Second Age"
- [ ] Test tick 10,000,000 → null (before origin)
- Run `dotnet build && dotnet test`

---

### Task 5: Create Calendar JSON Schema

**Priority**: Medium
**Complexity**: Simple
**Dependencies**: Task 3
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Create JSON schema for CalendarDefinition to support declarative calendar definitions.

**Acceptance Criteria**:

- [ ] Schema created: `project/schemas/time/calendar-definition.schema.json`
- [ ] Schema ID: `https://sim-world.local/schemas/calendar-definition.v1.schema.json`
- [ ] All fields defined: id, name, cultureId, originTick, eras, cycles, leapRules, overflowBehavior
- [ ] CalendarEra sub-schema: name, startTick, resetsYearCount
- [ ] CalendarCycle sub-schema: name, length, unit, nestedIn
- [ ] LeapRules sub-schema: baseYearLength, rules
- [ ] Schema validates successfully

**Files to Create**:

- `project/schemas/time/calendar-definition.schema.json`

**Testing**:

- Run `task validate-schemas`
- Create sample calendar JSON and validate

---

## Phase 2: Canonical Space Foundation (Tasks 6-11)

### Task 6: Create CanonicalLength Value Type

**Priority**: High
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Create the `CanonicalLength` immutable value type for spatial distances, heights, and radii.

**Acceptance Criteria**:

- [ ] Struct created: `CanonicalLength(double Value)`
- [ ] Zero constant: `CanonicalLength.Zero = new(0)`
- [ ] Methods: Add, Subtract, Scale, Abs
- [ ] Operators: +, -, \*, /, <, >, <=, >=, ==, !=
- [ ] IComparable<CanonicalLength> implemented
- [ ] ToString() returns "{Value} CLU"
- [ ] XML documentation complete
- [ ] Unit tests verify all operations

**Files to Create**:

- `project/contracts/SimWorld.Abstractions/Space/CanonicalLength.cs`
- `project/tests/SimWorld.Tests.Unit/Space/CanonicalLengthTests.cs`

**Testing**:

- [ ] Test Zero constant
- [ ] Test addition: 10.0 + 5.0 = 15.0
- [ ] Test scaling: 10.0 \* 2.0 = 20.0
- [ ] Test comparison operators
- Run `dotnet build && dotnet test`

---

### Task 7: Create CanonicalArea Value Type

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 6
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Create the `CanonicalArea` immutable value type derived from CanonicalLength².

**Acceptance Criteria**:

- [ ] Struct created: `CanonicalArea(double Value)`
- [ ] Zero constant: `CanonicalArea.Zero = new(0)`
- [ ] Factory method: `FromSquare(CanonicalLength side)`
- [ ] Factory method: `FromRectangle(CanonicalLength width, height)`
- [ ] Method: `ToEquivalentSquareSide()` returns CanonicalLength
- [ ] Operators: +, -, \*, comparison
- [ ] ToString() returns "{Value} CLU²"
- [ ] Unit tests verify all operations

**Files to Create**:

- `project/contracts/SimWorld.Abstractions/Space/CanonicalArea.cs`
- `project/tests/SimWorld.Tests.Unit/Space/CanonicalAreaTests.cs`

**Testing**:

- [ ] Test FromSquare: side=10 → area=100
- [ ] Test FromRectangle: width=10, height=5 → area=50
- [ ] Test ToEquivalentSquareSide: area=100 → side=10
- Run `dotnet build && dotnet test`

---

### Task 8: Create CanonicalExtent Value Type

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 7
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Create the `CanonicalExtent` immutable value type for bounding boxes in canonical coordinates.

**Acceptance Criteria**:

- [ ] Struct created: `CanonicalExtent(MinX, MinY, MaxX, MaxY)`
- [ ] Properties: Width, Height, Area (CanonicalArea)
- [ ] UnitSquare constant: (0,0) to (1,1)
- [ ] Centered(radius) static method: (-R,-R) to (R,R)
- [ ] Contains(x, y) method checks if point is inside
- [ ] ToString() returns "[({MinX}, {MinY}) to ({MaxX}, {MaxY})]"
- [ ] Unit tests verify properties and methods

**Files to Create**:

- `project/contracts/SimWorld.Abstractions/Space/CanonicalExtent.cs`
- `project/tests/SimWorld.Tests.Unit/Space/CanonicalExtentTests.cs`

**Testing**:

- [ ] Test UnitSquare: Width=1, Height=1
- [ ] Test Centered(10): (-10,-10) to (10,10)
- [ ] Test Contains: (5,5) in extent (0,0,10,10) = true
- Run `dotnet build && dotnet test`

---

### Task 9: Create CanonicalScale Model

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 6, 8
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Create the `CanonicalScale` record for per-world scale mapping configuration.

**Acceptance Criteria**:

- [ ] Record created: `CanonicalScale`
- [ ] Field: `double LengthInMeters` (required)
- [ ] Field: `CanonicalLength WorldRadius` (required)
- [ ] Field: `double? GravityInMetersPerSecondSquared` (optional)
- [ ] Field: `CanonicalArea? SurfaceArea` (optional)
- [ ] Field: `CanonicalExtent WorldExtent` (required)
- [ ] All required fields use `required` keyword
- [ ] Unit tests verify model construction

**Files to Create**:

- `project/contracts/SimWorld.Abstractions/Space/CanonicalScale.cs`
- `project/tests/SimWorld.Tests.Unit/Space/CanonicalScaleTests.cs`

**Testing**:

- Test Earth-scale configuration: lengthInMeters=1000.0, worldRadius=6371.0
- Run `dotnet build && dotnet test`

---

### Task 10: Create CanonicalScaleExtensions Utilities

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 9
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Create extension methods for converting between canonical units and real-world measurements.

**Acceptance Criteria**:

- [ ] Extension method: `ToMeters(this CanonicalLength, CanonicalScale)`
- [ ] Extension method: `FromMeters(double meters, CanonicalScale)`
- [ ] Extension method: `ToKilometers(this CanonicalLength, CanonicalScale)`
- [ ] Extension method: `ToSquareMeters(this CanonicalArea, CanonicalScale)`
- [ ] Extension method: `ToSquareKilometers(this CanonicalArea, CanonicalScale)`
- [ ] All methods are static and properly documented
- [ ] Unit tests verify round-trip accuracy

**Files to Create**:

- `project/contracts/SimWorld.Abstractions/Space/CanonicalScaleExtensions.cs`
- `project/tests/SimWorld.Tests.Unit/Space/CanonicalScaleExtensionsTests.cs`

**Testing**:

- [ ] Test round-trip: 10.0 CLU → 10,000 m → 10.0 CLU
- [ ] Test area: 100.0 CLU² → 100,000,000 m² → 100 km²
- [ ] Test precision: no rounding errors
- Run `dotnet build && dotnet test`

---

### Task 11: Create Canonical Space JSON Schemas

**Priority**: Medium
**Complexity**: Simple
**Dependencies**: Task 9
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Create JSON schema for CanonicalScale configuration.

**Acceptance Criteria**:

- [ ] Schema created: `project/schemas/space/canonical-scale.schema.json`
- [ ] Schema ID: `https://sim-world.local/schemas/canonical-scale.v1.schema.json`
- [ ] Fields: lengthInMeters, worldRadius, gravityInMetersPerSecondSquared, surfaceArea, worldExtent
- [ ] lengthInMeters: number, exclusiveMinimum: 0
- [ ] worldRadius: number, exclusiveMinimum: 0
- [ ] Schema validates successfully

**Files to Create**:

- `project/schemas/space/canonical-scale.schema.json`

**Testing**:

- Run `task validate-schemas`
- Create sample scale JSON and validate

---

## Phase 3: Primordial Language Foundation (Tasks 12-16)

### Task 12: Create PrimordialPhonology Static Class

**Priority**: High
**Complexity**: Medium
**Dependencies**: None
**Estimated Effort**: Medium (3-4 hours)
**Status**: ⏳ Pending

**Description**:
Define the Primordial Language phonology (consonants, vowels, diphthongs) as a consistent, typologically plausible system.

**Acceptance Criteria**:

- [ ] Static class created: `PrimordialPhonology`
- [ ] Consonants array: 24 IPA symbols (p, b, t, d, k, g, ʔ, f, v, s, z, ʃ, h, m, n, ŋ, l, r, w, j, θ, x, ɾ)
- [ ] Vowels array: 10 symbols (a, e, i, o, u, ā, ē, ī, ō, ū)
- [ ] Diphthongs array: 6 symbols (ai, au, ei, eu, oi, ou)
- [ ] Method: `DeriveSubset(float complexity, Random rng)` returns PhonemeInventory
- [ ] Higher complexity → more phonemes retained
- [ ] Unit tests verify subset derivation

**Files to Create**:

- `project/contracts/SimWorld.Abstractions/Primordial/PrimordialPhonology.cs`
- `project/tests/SimWorld.Tests.Unit/Primordial/PrimordialPhonologyTests.cs`

**Testing**:

- [ ] Test consonants count = 24
- [ ] Test vowels count = 10
- [ ] Test DeriveSubset(0.5) returns ~50% of phonemes
- [ ] Test DeriveSubset(1.0) returns all phonemes
- Run `dotnet build && dotnet test`

---

### Task 13: Create PrimordialLexeme Model

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 1, 12
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Create the `PrimordialLexeme` record for storing Primordial vocabulary.

**Acceptance Criteria**:

- [ ] Record created: `PrimordialLexeme`
- [ ] Fields: id, trueForm, meaning, field (SemanticField), createdTick, compoundOf
- [ ] trueForm uses Primordial phonology (IPA with diacritics)
- [ ] createdTick is CanonicalTick (usually 0 for core vocabulary)
- [ ] compoundOf is nullable List<string> (for compound roots)
- [ ] All required fields use `required` keyword
- [ ] Unit tests verify model construction

**Files to Create**:

- `project/contracts/SimWorld.Abstractions/Primordial/PrimordialLexeme.cs`
- `project/tests/SimWorld.Tests.Unit/Primordial/PrimordialLexemeTests.cs`

**Testing**:

- Test simple lexeme: trueForm="lîn", meaning="river"
- Test compound lexeme: compoundOf=["prim_high_001", "prim_water_001"]
- Run `dotnet build && dotnet test`

---

### Task 14: Create IPrimordialNameGenerator Interface

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 13
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Define the `IPrimordialNameGenerator` interface for generating true names from Primordial roots.

**Acceptance Criteria**:

- [ ] Interface created in `SimWorld.Abstractions/Primordial/`
- [ ] Method: `GenerateTrueName(SemanticField field, params string[] modifiers)`
- [ ] Method: `GenerateTerrainName(TerrainFeature feature)`
- [ ] Method: `GenerateSpeciesName(Species species)`
- [ ] XML documentation complete with examples
- [ ] Interface compiles without errors

**Files to Create**:

- `project/contracts/SimWorld.Abstractions/Primordial/IPrimordialNameGenerator.cs`

**Testing**:

- Run `dotnet build`
- Verify interface contract is correct

---

### Task 15: Implement PrimordialNameGenerator

**Priority**: High
**Complexity**: Complex
**Dependencies**: Task 14
**Estimated Effort**: Large (6-8 hours)
**Status**: ⏳ Pending

**Description**:
Implement deterministic Primordial name generation based on semantic fields and entity properties.

**Acceptance Criteria**:

- [ ] Class created: `PrimordialNameGenerator : IPrimordialNameGenerator`
- [ ] Maintains dictionary of root lexemes by SemanticField
- [ ] GenerateTrueName selects roots based on semantic field
- [ ] GenerateTerrainName composes from entity properties:
  - [ ] High elevation → "kâr" (high)
  - [ ] Has river → "lîn" (water)
  - [ ] Volcanic → "ûr" (fire)
  - [ ] Composition: "Kâr-lîn" (High River)
- [ ] GenerateSpeciesName composes from species traits
- [ ] Name generation is deterministic (same seed → same names)
- [ ] Unit tests verify determinism and composition

**Files to Create**:

- `project/plugins/SimWorld.Primordial/PrimordialNameGenerator.cs`
- `project/tests/SimWorld.Tests.Unit/Primordial/PrimordialNameGeneratorTests.cs`

**Testing**:

- [ ] Test terrain with high elevation receives "kâr-" prefix
- [ ] Test determinism: same input → same output
- [ ] Test compound names: multiple properties → multiple roots
- Run `dotnet build && dotnet test`

---

### Task 16: Create Primordial Lexeme JSON Schema

**Priority**: Medium
**Complexity**: Simple
**Dependencies**: Task 13
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Create JSON schema for PrimordialLexeme storage.

**Acceptance Criteria**:

- [ ] Schema created: `project/schemas/primordial/primordial-lexeme.schema.json`
- [ ] Schema ID: `https://sim-world.local/schemas/primordial-lexeme.v1.schema.json`
- [ ] Fields: id, trueForm, meaning, semanticField, createdTick, compoundOf
- [ ] trueForm is string (IPA with diacritics)
- [ ] createdTick is integer (long)
- [ ] compoundOf is array of strings (nullable)
- [ ] Schema validates successfully

**Files to Create**:

- `project/schemas/primordial/primordial-lexeme.schema.json`

**Testing**:

- Run `task validate-schemas`
- Create sample primordial lexeme JSON and validate

---

## Phase 4: Calendar System Implementation (Tasks 17-20)

### Task 17: Implement CalendarInterpreter Service

**Priority**: High
**Complexity**: Complex
**Dependencies**: Task 3, 5
**Estimated Effort**: Large (6-8 hours)
**Status**: ⏳ Pending

**Description**:
Implement service to load CalendarDefinition from JSON and provide ICalendar implementation based on definition.

**Acceptance Criteria**:

- [ ] Class created: `CalendarInterpreter`
- [ ] Method: `CreateCalendar(CalendarDefinition definition)` returns ICalendar
- [ ] Handles era transitions (reset year count vs continuous)
- [ ] Handles leap year calculations (apply leap rules)
- [ ] Handles cyclical periods (Mayan cycles, etc.)
- [ ] FormatDate generates correct era-based dates
- [ ] ParseDate reverses FormatDate
- [ ] Unit tests verify complex calendar scenarios

**Files to Create**:

- `project/plugins/SimWorld.Time/CalendarInterpreter.cs`
- `project/tests/SimWorld.Tests.Unit/Time/CalendarInterpreterTests.cs`

**Testing**:

- [ ] Test simple era calendar
- [ ] Test leap year calendar
- [ ] Test cyclical calendar (Mayan-style)
- [ ] Test era overflow behaviors
- Run `dotnet build && dotnet test`

---

### Task 18: Create ArangoDB Calendar Storage

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 17
**Estimated Effort**: Medium (4-5 hours)
**Status**: ⏳ Pending

**Description**:
Implement ArangoDB storage for calendar definitions.

**Acceptance Criteria**:

- [ ] AQL script created: `project/scripts/time/init-calendars.aql`
- [ ] Document collection: `calendars`
- [ ] Indexes: \_key, cultureId, originTick
- [ ] Class created: `ArangoCalendarRepository`
- [ ] Methods: CreateAsync, GetAsync, GetByCultureAsync, GetActiveAtAsync(tick)
- [ ] Store calendar definitions as JSON documents
- [ ] Integration tests verify CRUD operations

**Files to Create**:

- `project/scripts/time/init-calendars.aql`
- `project/plugins/SimWorld.Storage.ArangoDB/Repositories/ArangoCalendarRepository.cs`
- `project/tests/SimWorld.Tests.Integration/Time/CalendarRepositoryTests.cs`

**Testing**:

- [ ] Test calendar create and retrieve
- [ ] Test get calendars by culture
- [ ] Test get active calendars at tick
- Run `dotnet build && dotnet test`

---

### Task 19: Implement CalendarService

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 18
**Estimated Effort**: Medium (4-5 hours)
**Status**: ⏳ Pending

**Description**:
Create high-level service for calendar operations with caching.

**Acceptance Criteria**:

- [ ] Class created: `CalendarService`
- [ ] Method: `GetCalendar(string calendarId)` - loads from repository
- [ ] Method: `FormatTickForCulture(CanonicalTick tick, string cultureId)` - uses culture's calendar
- [ ] Method: `GetActiveCalendarsAt(CanonicalTick tick)` - returns all active calendars
- [ ] Implements LRU cache for recent conversions
- [ ] Cache key: (calendarId, tick)
- [ ] Unit tests verify caching behavior

**Files to Create**:

- `project/plugins/SimWorld.Time/CalendarService.cs`
- `project/tests/SimWorld.Tests.Unit/Time/CalendarServiceTests.cs`

**Testing**:

- [ ] Test calendar retrieval
- [ ] Test caching: second call for same tick faster
- [ ] Test multi-calendar formatting
- Run `dotnet build && dotnet test`

---

### Task 20: Create Additional Calendar Examples

**Priority**: Low
**Complexity**: Medium
**Dependencies**: Task 4
**Estimated Effort**: Medium (3-4 hours)
**Status**: ⏳ Pending

**Description**:
Implement additional calendar examples (Dwarven, Human) to demonstrate variety.

**Acceptance Criteria**:

- [ ] Class created: `DwarvenCalendar : ICalendar`
- [ ] Class created: `HumanCalendar : ICalendar`
- [ ] Each calendar has unique formatting style
- [ ] Each calendar has different originTick
- [ ] Unit tests verify each calendar's formatting
- [ ] Integration test: same tick formatted in all 3 calendars

**Files to Create**:

- `project/plugins/SimWorld.Time/Calendars/DwarvenCalendar.cs`
- `project/plugins/SimWorld.Time/Calendars/HumanCalendar.cs`
- `project/tests/SimWorld.Tests.Unit/Time/DwarvenCalendarTests.cs`
- `project/tests/SimWorld.Tests.Unit/Time/HumanCalendarTests.cs`

**Testing**:

- Test same tick in Elvish, Dwarven, Human calendars
- Verify different date strings
- Run `dotnet build && dotnet test`

---

## Phase 5: Spatial Integration (Tasks 21-25)

### Task 21: Update WorldMetadata Schema with CanonicalScale

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 11
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Update WorldMetadata JSON schema to include canonicalScale field.

**Acceptance Criteria**:

- [ ] Schema updated: `project/schemas/world-metadata.schema.json`
- [ ] Add canonicalScale field (required, references canonical-scale.schema.json)
- [ ] Add worldExtent field (required, embedded CanonicalExtent)
- [ ] Existing fields: id, name, seed, createdTick, currentTick remain
- [ ] Schema validates successfully
- [ ] Generate updated WorldMetadataDto

**Files to Modify**:

- `project/schemas/world-metadata.schema.json`

**Files to Regenerate**:

- `project/contracts/SimWorld.Abstractions/Generated/WorldMetadataDto.cs` (via QuickType)

**Testing**:

- Run `task validate-schemas`
- Run `task generate-dtos`
- Run `dotnet build`

---

### Task 22: Create WorldScaleService

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 21
**Estimated Effort**: Medium (3-4 hours)
**Status**: ⏳ Pending

**Description**:
Create service for retrieving world scale and performing conversions.

**Acceptance Criteria**:

- [ ] Class created: `WorldScaleService`
- [ ] Method: `GetScale(string worldId)` - retrieves from WorldMetadata
- [ ] Method: `FormatDistance(CanonicalLength length, string worldId, string unit)` - display formatting
- [ ] Method: `FormatArea(CanonicalArea area, string worldId, string unit)` - display formatting
- [ ] Supports units: meters, kilometers, miles, leagues
- [ ] Unit tests verify formatting

**Files to Create**:

- `project/plugins/SimWorld.Core/Services/WorldScaleService.cs`
- `project/tests/SimWorld.Tests.Unit/Space/WorldScaleServiceTests.cs`

**Testing**:

- [ ] Test FormatDistance: 10.0 CLU → "10 km" (Earth scale)
- [ ] Test FormatArea: 100.0 CLU² → "100 km²" (Earth scale)
- Run `dotnet build && dotnet test`

---

### Task 23: Create RealWorldImporter Utility

**Priority**: Medium
**Complexity**: Simple
**Dependencies**: Task 10
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Create utility class for importing real-world spatial data into canonical units.

**Acceptance Criteria**:

- [ ] Class created: `RealWorldImporter`
- [ ] Constructor takes `CanonicalScale`
- [ ] Method: `ImportElevation(double metersAboveSeaLevel)` returns CanonicalLength
- [ ] Method: `ImportDistanceKm(double kilometers)` returns CanonicalLength
- [ ] Method: `ImportAreaKm2(double squareKilometers)` returns CanonicalArea
- [ ] Unit tests verify conversions

**Files to Create**:

- `project/plugins/SimWorld.Core/Import/RealWorldImporter.cs`
- `project/tests/SimWorld.Tests.Unit/Space/RealWorldImporterTests.cs`

**Testing**:

- [ ] Test Mt. Everest: 8848 m → correct CLU
- [ ] Test area: 100 km² → correct CLU²
- Run `dotnet build && dotnet test`

---

### Task 24: Create BuildWorldBridge

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 6, 7
**Estimated Effort**: Medium (3-4 hours)
**Status**: ⏳ Pending

**Description**:
Create bridge code to convert build-world spatial values to canonical types.

**Acceptance Criteria**:

- [ ] Static class created: `BuildWorldBridge`
- [ ] Method: `ToCanonicalLength(double buildWorldValue)`
- [ ] Method: `ToCanonicalArea(double buildWorldArea)`
- [ ] Method: `ToRegionGeometry(HierarchicalVoronoiCell cell, string worldId)`
- [ ] RegionGeometry uses canonical types for position, area
- [ ] Unit tests verify conversion

**Files to Create**:

- `project/plugins/SimWorld.Core/BuildWorldBridge.cs`
- `project/tests/SimWorld.Tests.Unit/Space/BuildWorldBridgeTests.cs`

**Testing**:

- [ ] Test double → CanonicalLength conversion
- [ ] Test Voronoi cell → RegionGeometry conversion
- [ ] Verify canonical units preserved
- Run `dotnet build && dotnet test`

---

### Task 25: Update Domain Rules to Use Canonical Units

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 6
**Estimated Effort**: Medium (4-5 hours)
**Status**: ⏳ Pending

**Description**:
Update settlement, geology, and other domain rules to use canonical units instead of raw doubles.

**Acceptance Criteria**:

- [ ] SettlementRules.MinTownSpacing → CanonicalLength
- [ ] SettlementRules.DefaultRegionRadius → CanonicalLength
- [ ] SettlementRules.DefaultGridCellSize → CanonicalLength
- [ ] GeologyRules.ErosionCellSize → CanonicalLength
- [ ] GeologyRules.MaxMountainHeight → CanonicalLength
- [ ] All rules documented with Earth-scale examples
- [ ] Unit tests verify rule values

**Files to Modify**:

- `project/contracts/SimWorld.Abstractions/Settlement/SettlementRules.cs`
- `project/contracts/SimWorld.Abstractions/Geology/GeologyRules.cs`

**Files to Update**:

- `project/tests/SimWorld.Tests.Unit/Settlement/SettlementRulesTests.cs`
- `project/tests/SimWorld.Tests.Unit/Geology/GeologyRulesTests.cs`

**Testing**:

- Test rules use canonical types
- Verify documentation examples
- Run `dotnet build && dotnet test`

---

## Phase 6: Primordial Storage & Etymology (Tasks 26-29)

### Task 26: Create ArangoDB Primordial Lexemes Collection

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 16
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Create ArangoDB collection for storing Primordial vocabulary.

**Acceptance Criteria**:

- [ ] AQL script created: `project/scripts/primordial/init-primordial.aql`
- [ ] Document collection: `primordial_lexemes`
- [ ] Indexes: \_key, semanticField, createdTick
- [ ] Script is idempotent (can run multiple times)
- [ ] Script tested against local ArangoDB

**Files to Create**:

- `project/scripts/primordial/init-primordial.aql`

**Testing**:

- Run script against local ArangoDB
- Verify collection created
- Verify indexes exist

---

### Task 27: Create PrimordialLexemeRepository

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 26
**Estimated Effort**: Medium (3-4 hours)
**Status**: ⏳ Pending

**Description**:
Implement ArangoDB repository for Primordial lexeme CRUD operations.

**Acceptance Criteria**:

- [ ] Class created: `ArangoPrimordialLexemeRepository`
- [ ] Methods: CreateAsync, GetAsync, GetBySemanticFieldAsync, GetAllAsync
- [ ] Handle ArangoDB exceptions gracefully
- [ ] Integration tests verify CRUD operations

**Files to Create**:

- `project/plugins/SimWorld.Storage.ArangoDB/Repositories/ArangoPrimordialLexemeRepository.cs`
- `project/tests/SimWorld.Tests.Integration/Primordial/PrimordialLexemeRepositoryTests.cs`

**Testing**:

- [ ] Test create primordial lexeme
- [ ] Test get by semantic field
- [ ] Test get all (500 lexemes)
- Run `dotnet build && dotnet test`

---

### Task 28: Implement PrimordialVocabularyGenerator

**Priority**: High
**Complexity**: Complex
**Dependencies**: Task 27
**Estimated Effort**: Large (6-8 hours)
**Status**: ⏳ Pending

**Description**:
Implement service to generate complete Primordial vocabulary at world genesis.

**Acceptance Criteria**:

- [ ] Class created: `PrimordialVocabularyGenerator`
- [ ] Method: `GenerateVocabulary(long seed, int size)` returns List<PrimordialLexeme>
- [ ] Generates lexemes covering all semantic fields
- [ ] Uses Primordial phonology for trueForm generation
- [ ] Generation is deterministic (same seed → same vocabulary)
- [ ] Creates simple roots (80%) and compounds (20%)
- [ ] All lexemes have createdTick = 0
- [ ] Unit tests verify coverage and determinism

**Files to Create**:

- `project/plugins/SimWorld.Primordial/PrimordialVocabularyGenerator.cs`
- `project/tests/SimWorld.Tests.Unit/Primordial/PrimordialVocabularyGeneratorTests.cs`

**Testing**:

- [ ] Test vocabulary size: 500 lexemes generated
- [ ] Test semantic field coverage: all fields represented
- [ ] Test determinism: same seed → same vocabulary
- Run `dotnet build && dotnet test`

---

### Task 29: Update EtymologyService for Primordial Roots

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 27, RFC-003 (language system)
**Estimated Effort**: Medium (4-5 hours)
**Status**: ⏳ Pending

**Description**:
Extend EtymologyService to traverse to Primordial roots and flag terminal nodes.

**Acceptance Criteria**:

- [ ] EtymologyService.GetEtymologyChain supports Primordial traversal
- [ ] `lexeme_derives_from` edges can point to `primordial_lexemes` collection
- [ ] EtymologyNode has `isPrimordial` flag
- [ ] AQL query traverses cultural → proto → primordial
- [ ] Method: `FindCognatesViaPrimordial(string primordialLexemeId)` - finds all descendants
- [ ] Integration tests verify traversal

**Files to Modify**:

- `project/plugins/SimWorld.Storage.ArangoDB/Repositories/ArangoEtymologyService.cs`

**Files to Update**:

- `project/tests/SimWorld.Tests.Integration/Language/EtymologyServiceTests.cs`

**Testing**:

- [ ] Test etymology chain ends at Primordial
- [ ] Test isPrimordial flag set correctly
- [ ] Test cognate discovery via shared Primordial root
- Run `dotnet build && dotnet test`

---

## Phase 7: Entity True Names (Tasks 30-33)

### Task 30: Update TerrainFeature Model with True Names

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 13
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Add primordialName and culturalNames fields to TerrainFeature model.

**Acceptance Criteria**:

- [ ] Add field: `string PrimordialName` (required)
- [ ] Add field: `Dictionary<string, string> CulturalNames` (default empty)
- [ ] Update TerrainFeature schema
- [ ] Regenerate TerrainFeatureDto
- [ ] Update existing TerrainFeature tests

**Files to Modify**:

- `project/contracts/SimWorld.Abstractions/Geology/TerrainFeature.cs`
- `project/schemas/geology/terrain-feature.schema.json`

**Files to Regenerate**:

- `project/contracts/SimWorld.Abstractions/Generated/TerrainFeatureDto.cs`

**Testing**:

- Run `task validate-schemas`
- Run `task generate-dtos`
- Run `dotnet build && dotnet test`

---

### Task 31: Update Species Model with True Names

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 13
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Add primordialName and culturalNames fields to Species model.

**Acceptance Criteria**:

- [ ] Add field: `string PrimordialName` (required)
- [ ] Add field: `Dictionary<string, string> CulturalNames` (default empty)
- [ ] Update Species schema
- [ ] Regenerate SpeciesDto
- [ ] Update existing Species tests

**Files to Modify**:

- `project/contracts/SimWorld.Abstractions/Species/Species.cs`
- `project/schemas/species/species.schema.json`

**Files to Regenerate**:

- `project/contracts/SimWorld.Abstractions/Generated/SpeciesDto.cs`

**Testing**:

- Run `task validate-schemas`
- Run `task generate-dtos`
- Run `dotnet build && dotnet test`

---

### Task 32: Implement Entity Name Generation

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 15, 30, 31
**Estimated Effort**: Medium (4-5 hours)
**Status**: ⏳ Pending

**Description**:
Extend PrimordialNameGenerator with terrain and species name generation implementations.

**Acceptance Criteria**:

- [ ] GenerateTerrainName implementation:
  - [ ] Compose from entity properties (elevation, type, features)
  - [ ] Example: high + volcanic → "Kâr-ûr" (High Fire)
- [ ] GenerateSpeciesName implementation:
  - [ ] Compose from species traits (habitat, abilities)
  - [ ] Example: forest + intelligent → "Tal-Eldar" (Tree People)
- [ ] Unit tests verify composition logic

**Files to Modify**:

- `project/plugins/SimWorld.Primordial/PrimordialNameGenerator.cs`

**Files to Update**:

- `project/tests/SimWorld.Tests.Unit/Primordial/PrimordialNameGeneratorTests.cs`

**Testing**:

- [ ] Test terrain name includes elevation prefix
- [ ] Test species name includes trait roots
- Run `dotnet build && dotnet test`

---

### Task 33: Create FeatureNamingSystem

**Priority**: Medium
**Complexity**: Medium
**Dependencies**: Task 32
**Estimated Effort**: Medium (4-5 hours)
**Status**: ⏳ Pending

**Description**:
Create ECS system for cultural naming of entities (terrain features, species).

**Acceptance Criteria**:

- [ ] Class created: `FeatureNamingSystem` (ECS system)
- [ ] Method: `NameFeatureAsync(string entityId, string cultureId, string culturalName, int tick)`
- [ ] Updates entity's culturalNames dictionary
- [ ] Emits `FeatureNamed` event with derivation info
- [ ] Event includes: cultureId, culturalName, derivedFrom, localMeaning
- [ ] Unit tests verify naming and event emission

**Files to Create**:

- `project/plugins/SimWorld.Culture/Systems/FeatureNamingSystem.cs`
- `project/tests/SimWorld.Tests.Unit/Culture/FeatureNamingSystemTests.cs`

**Testing**:

- [ ] Test cultural naming updates dictionary
- [ ] Test event emission
- [ ] Test multiple cultures naming same feature
- Run `dotnet build && dotnet test`

---

## Phase 8: Event Schema Updates (Tasks 34-36)

### Task 34: Update WorldEvent Schema for Canonical Time

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 1
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Update WorldEvent schema to document canonical time usage and add optional calendarReferences.

**Acceptance Criteria**:

- [ ] Ensure tick field documented as canonical time (long)
- [ ] Add calendarReferences field (optional object, additionalProperties: string)
- [ ] Update examples with canonical time + calendar references
- [ ] Schema validates successfully
- [ ] Regenerate WorldEventDto

**Files to Modify**:

- `project/schemas/events/world-event.schema.json`

**Files to Regenerate**:

- `project/contracts/SimWorld.Abstractions/Generated/WorldEventDto.cs`

**Testing**:

- Run `task validate-schemas`
- Run `task generate-dtos`
- Run `dotnet build`

---

### Task 35: Create Event Payload Schemas

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 13, 21
**Estimated Effort**: Medium (3-4 hours)
**Status**: ⏳ Pending

**Description**:
Create JSON schemas for new event payloads (Genesis, TerrainFormed, FeatureNamed, CalendarCreated).

**Acceptance Criteria**:

- [ ] Schema: `genesis-event.schema.json` (primordialVocabularySize, canonicalScale, parameters)
- [ ] Schema: `terrain-formed-event.schema.json` (primordialName, meaning, elevation, position)
- [ ] Schema: `feature-named-event.schema.json` (cultureId, culturalName, derivedFrom, localMeaning)
- [ ] Schema: `calendar-created-event.schema.json` (calendarId, name, cultureId, originTick, eras)
- [ ] All schemas validate successfully
- [ ] Generate event payload DTOs

**Files to Create**:

- `project/schemas/events/genesis-event.schema.json`
- `project/schemas/events/terrain-formed-event.schema.json`
- `project/schemas/events/feature-named-event.schema.json`
- `project/schemas/events/calendar-created-event.schema.json`

**Testing**:

- Run `task validate-schemas`
- Run `task generate-dtos`
- Create sample event JSONs and validate

---

### Task 36: Implement Event Emitters

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 35
**Estimated Effort**: Medium (4-5 hours)
**Status**: ⏳ Pending

**Description**:
Update systems to emit new event types with canonical substrate fields.

**Acceptance Criteria**:

- [ ] WorldGenerator emits Genesis event with canonicalScale
- [ ] TerrainFormationSystem emits TerrainFormed with primordialName
- [ ] FeatureNamingSystem emits FeatureNamed event
- [ ] CalendarCreationSystem emits CalendarCreated event
- [ ] All events include tick (CanonicalTick.Value)
- [ ] All events maintain hash chain integrity
- [ ] Integration tests verify event emission

**Files to Modify**:

- `project/plugins/SimWorld.Core/WorldGenerator.cs`
- `project/plugins/SimWorld.Geology/TerrainFormationSystem.cs`
- `project/plugins/SimWorld.Culture/CalendarCreationSystem.cs`

**Files to Create**:

- `project/tests/SimWorld.Tests.Integration/Events/SubstrateEventTests.cs`

**Testing**:

- [ ] Test Genesis event includes canonicalScale
- [ ] Test TerrainFormed includes primordialName
- [ ] Test events maintain hash chain
- Run `dotnet build && dotnet test`

---

## Phase 9: Tile Schema Integration (Tasks 37)

### Task 37: Create WorldTileSchema for BruTile

**Priority**: Medium
**Complexity**: Medium
**Dependencies**: Task 8
**Estimated Effort**: Medium (4-5 hours)
**Status**: ⏳ Pending

**Description**:
Implement custom BruTile tile schema for sim-world using CanonicalExtent.

**Acceptance Criteria**:

- [ ] Class created: `WorldTileSchema : ITileSchema`
- [ ] Constructor takes CanonicalExtent, tileSize (default 256), maxZoom (default 10)
- [ ] Maps canonical extent to BruTile Extent
- [ ] Custom SRS: "SIMWORLD:1"
- [ ] Format: "png"
- [ ] Implements resolution and tile calculation methods
- [ ] Unit tests verify tile mapping

**Files to Create**:

- `project/plugins/SimWorld.Rendering/Tiles/WorldTileSchema.cs`
- `project/tests/SimWorld.Tests.Unit/Rendering/WorldTileSchemaTests.cs`

**Testing**:

- [ ] Test extent mapping
- [ ] Test resolution calculation
- [ ] Test tile XYZ calculation at various zooms
- Run `dotnet build && dotnet test`

---

## Phase 10: Testing & Documentation (Task 38)

### Task 38: Create Oracle Tests and Documentation

**Priority**: High
**Complexity**: Medium
**Dependencies**: All previous tasks
**Estimated Effort**: Large (6-8 hours)
**Status**: ⏳ Pending

**Description**:
Create comprehensive oracle tests and documentation for all substrate systems.

**Acceptance Criteria**:

- [ ] Oracle test: Calendar conversions (canonical test data)
- [ ] Oracle test: Etymology chains to Primordial
- [ ] Oracle test: Spatial conversions (scale accuracy)
- [ ] Performance benchmarks (BenchmarkDotNet)
- [ ] XML documentation complete for all public APIs
- [ ] Integration guide for domain systems
- [ ] Usage examples for each substrate system
- [ ] E2E test: Complete substrate workflow

**Files to Create**:

- `project/tests/SimWorld.Tests.Oracle/Time/CalendarOracleTests.cs`
- `project/tests/SimWorld.Tests.Oracle/Primordial/EtymologyOracleTests.cs`
- `project/tests/SimWorld.Tests.Oracle/Space/SpatialConversionOracleTests.cs`
- `project/tests/SimWorld.Tests.Benchmarks/CanonicalTimeBenchmarks.cs`
- `project/tests/SimWorld.Tests.Benchmarks/CanonicalSpaceBenchmarks.cs`
- `project/tests/SimWorld.Tests.Integration/SubstrateWorkflowTests.cs`

**Testing**:

- [ ] All oracle tests pass with 100% accuracy
- [ ] Benchmarks meet performance targets
- [ ] E2E test completes successfully
- Run `dotnet test --filter "Category=Oracle"`
- Run `dotnet run --project tests/SimWorld.Tests.Benchmarks`

---

## Summary

### Phase Progress

| Phase                        | Tasks | Status         | Dependencies     |
| ---------------------------- | ----- | -------------- | ---------------- |
| Phase 1: Canonical Time      | 1-5   | ⏳ Not Started | None             |
| Phase 2: Canonical Space     | 6-11  | ⏳ Not Started | None             |
| Phase 3: Primordial Language | 12-16 | ⏳ Not Started | Phase 1          |
| Phase 4: Calendar System     | 17-20 | ⏳ Not Started | Phases 1, 3      |
| Phase 5: Spatial Integration | 21-25 | ⏳ Not Started | Phase 2          |
| Phase 6: Primordial Storage  | 26-29 | ⏳ Not Started | Phase 3, RFC-003 |
| Phase 7: Entity True Names   | 30-33 | ⏳ Not Started | Phases 3, 6      |
| Phase 8: Event Schemas       | 34-36 | ⏳ Not Started | Phases 1, 3, 5   |
| Phase 9: Tile Integration    | 37    | ⏳ Not Started | Phase 5          |
| Phase 10: Testing & Docs     | 38    | ⏳ Not Started | All phases       |

### Critical Path

1. **Week 1**: Phases 1-2 (Canonical Time & Space) - Foundation types
2. **Week 2**: Phase 3 (Primordial Language) - Phonology and lexemes
3. **Week 3**: Phases 4-5 (Calendars & Spatial Integration) - Services and world metadata
4. **Week 4-5**: Phases 6-7 (Primordial Storage & Entity Names) - ArangoDB integration
5. **Week 6**: Phases 8-9 (Event Schemas & Tile Integration) - Event sourcing and rendering
6. **Week 7**: Phase 10 (Testing & Documentation) - Oracle tests and benchmarks

### Next Steps

1. Begin with **Task 1**: Create CanonicalTick Value Type
2. Work sequentially through Phase 1 (Canonical Time Foundation)
3. Run `dotnet build && dotnet test` after each task
4. Update task status in this file as tasks complete
5. Mark tasks ✅ Done when all acceptance criteria met

---

**Task List Status**: Ready for implementation
**Total Estimated Effort**: 5-7 weeks (1 developer)
