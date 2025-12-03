# Testing Conventions

**Rules for AI agents when creating and maintaining test files**

## Test Naming Conventions (CRITICAL)

**AGENTS MUST FOLLOW THESE NAMING RULES**

### The RFC-Free Naming Rule

When creating test files and test methods, agents MUST:

1. ✅ **NEVER** include RFC index numbers in test file names
2. ✅ **NEVER** include RFC index numbers in test method names
3. ✅ **ALLOW** RFC references as comments inside test files
4. ✅ **USE** descriptive domain names based on what is being tested

### Why This Rule Exists

- **Maintainability**: RFC numbers are implementation details; test names should describe behavior
- **Refactoring-Friendly**: If RFC numbering changes, test names don't need to be updated
- **Clarity**: Descriptive names are more meaningful than RFC indices
- **Domain-Focused**: Tests should reflect the domain concept, not the specification document
- **Comments Preserve Context**: RFC references in comments provide traceability without coupling to file structure

### Correct Naming Examples

#### ✅ CORRECT: Test File Names

```
# Good - Describes what is being tested
EventStoreTests.cs
HashChainVerifierTests.cs
SpeciesEvolutionHandlerTests.cs
CanonicalTimeTests.cs
LanguageEvolutionTests.cs
SpatialRegionTopologyTests.cs
```

#### ✅ CORRECT: Test Method Names

```csharp
// Good - Describes the behavior being tested
[Fact]
public void AppendEvent_WithValidEvent_MaintainsHashChain()

[Fact]
public void VerifyChain_WithBrokenLink_ThrowsVerificationException()

[Fact]
public void CreateWorld_WithGenesisEvent_InitializesCanonicalTime()

[Fact]
public void EvolveLexeme_FromProtoLanguage_CreatesPhonologicalShift()
```

#### ✅ CORRECT: RFC References as Comments

```csharp
// Per RFC-002 (Event Sourcing & Hash Chain Implementation):
// The hash chain must maintain integrity across all event appends
[Fact]
public void AppendEvent_ConcurrentAppends_MaintainsChainIntegrity()
{
    // RFC-002: Section 3.2 - Hash chain verification
    // Each event's hash must be based on previousHash + eventData
    // ...test implementation...
}

/// <summary>
/// Tests canonical time implementation as specified in RFC-004.
/// See: docs/rfcs/004-canonical-time-primordial-language.md
/// </summary>
public class CanonicalTimeTests
{
    // RFC-004: Tick-based time progression
    [Fact]
    public void AdvanceTick_FromGenesis_IncrementsCanonicalTime()
    {
        // ...
    }
}
```

### Incorrect Naming Examples

#### ❌ INCORRECT: RFC Numbers in File Names

```
# Bad - RFC numbers in file names
RFC002EventStoreTests.cs
EventStore_RFC002_Tests.cs
Rfc002HashChainTests.cs
002-EventSourcingTests.cs
```

**Why wrong**: File names should describe the domain concept (EventStore, HashChain), not the RFC number.

#### ❌ INCORRECT: RFC Numbers in Method Names

```csharp
// Bad - RFC numbers in method names
[Fact]
public void RFC002_AppendEvent_MaintainsHashChain()

[Fact]
public void TestRfc004CanonicalTimeTick()

[Fact]
public void VerifyRFC_002_HashChainIntegrity()

[Fact]
public void Test_003_LanguageEvolution()
```

**Why wrong**: Method names should describe the behavior, not reference the RFC that specified it.

## Migration from Existing Tests

If you encounter existing tests with RFC numbers in names:

### ✅ CORRECT: Refactor on Touch

```
When modifying existing tests:
1. Rename file if it contains RFC numbers
2. Rename methods if they contain RFC numbers
3. Add RFC reference as a comment if context is valuable
4. Update any references in other files
5. Run build and tests to verify
```

### Example Refactoring

**Before**:

```csharp
// File: RFC002EventStoreTests.cs
public class RFC002EventStoreTests
{
    [Fact]
    public void RFC002_AppendEvent_Test()
    {
        // ...
    }
}
```

**After**:

```csharp
// File: EventStoreTests.cs
/// <summary>
/// Tests for EventStore implementation.
/// Implements requirements from RFC-002 (Event Sourcing & Hash Chain).
/// </summary>
public class EventStoreTests
{
    // RFC-002: Section 3.1 - Event appending with hash chain
    [Fact]
    public void AppendEvent_WithValidEvent_MaintainsHashChain()
    {
        // ...
    }
}
```

## Test File Organization

### Standard Structure

```
project/tests/
├── SimWorld.Tests.Unit/
│   ├── EventSourcing/
│   │   ├── EventStoreTests.cs              # Not: RFC002EventStoreTests.cs
│   │   ├── HashChainVerifierTests.cs       # Not: Rfc002HashChainTests.cs
│   │   └── EventSourcedAggregateTests.cs
│   ├── Ecs/
│   │   ├── EntityManagerTests.cs           # Not: RFC012EntityTests.cs
│   │   └── ComponentSystemTests.cs
│   └── Hashing/
│       └── HashComputerTests.cs
├── SimWorld.Tests.Integration/
│   └── Storage/
│       └── ArangoDbIntegrationTests.cs     # Not: RFC011ArangoTests.cs
└── SimWorld.Tests.Oracle/
    └── ReplayEngineTests.cs                # Not: RFC002ReplayTests.cs
```

### Naming Pattern

**Test files**: `{ConceptUnderTest}Tests.cs`

- ✅ `EventStoreTests.cs`
- ✅ `HashChainVerifierTests.cs`
- ✅ `CanonicalTimeTests.cs`
- ❌ `RFC002Tests.cs`
- ❌ `Rfc004TimeTests.cs`

**Test classes**: `{ConceptUnderTest}Tests`

- ✅ `public class EventStoreTests`
- ✅ `public class HashChainVerifierTests`
- ❌ `public class RFC002EventStoreTests`

**Test methods**: `{MethodUnderTest}_{Scenario}_{ExpectedOutcome}`

- ✅ `AppendEvent_WithValidEvent_MaintainsHashChain`
- ✅ `VerifyChain_WithBrokenLink_ThrowsException`
- ❌ `RFC002_AppendEvent_Test`

## Documentation References

### When to Reference RFCs in Comments

✅ **Good uses of RFC references**:

- Class-level documentation linking to RFC for context
- Method comments explaining which RFC section is being tested
- Complex test scenarios that implement specific RFC requirements
- Acceptance criteria from RFC user stories

### Example: Comprehensive RFC Documentation

```csharp
using Xunit;

namespace SimWorld.Tests.Unit.EventSourcing;

/// <summary>
/// Tests for the EventStore implementation.
///
/// Verifies requirements from RFC-002: Event Sourcing & Hash Chain Implementation
/// See: docs/rfcs/002-event-sourcing-hash-chain.md
///
/// Key requirements tested:
/// - Hash chain integrity (RFC-002 Section 3.2)
/// - Concurrent append safety (RFC-002 Section 4.1)
/// - Event ordering guarantees (RFC-002 Section 3.3)
/// </summary>
public class EventStoreTests
{
    /// <summary>
    /// RFC-002 Section 3.2: Hash Chain Integrity
    /// Each event's hash must be computed from previousHash + eventData
    /// </summary>
    [Fact]
    public void AppendEvent_WithValidEvent_MaintainsHashChain()
    {
        // Arrange
        var store = new EventStore();

        // Act & Assert
        // RFC-002: Genesis event has null previousHash
        var event1 = store.AppendEvent(worldId, data1);
        Assert.Null(event1.PreviousHash);

        // RFC-002: Subsequent events chain from previous
        var event2 = store.AppendEvent(worldId, data2);
        Assert.Equal(event1.Hash, event2.PreviousHash);
    }

    /// <summary>
    /// RFC-002 Section 4.1: Concurrent Append Safety
    /// The EventStore must handle concurrent appends without breaking the chain
    /// </summary>
    [Fact]
    public void AppendEvent_ConcurrentAppends_MaintainsChainIntegrity()
    {
        // Test implementation from RFC-002 User Story 3
        // "As a simulation, I want concurrent events to maintain chain integrity"
    }
}
```

## Quick Checklist for Agents

When creating or modifying test files:

- [ ] Does the file name describe WHAT is being tested (not which RFC)?
- [ ] Do method names describe the BEHAVIOR being tested?
- [ ] Are RFC references present as comments (not in names)?
- [ ] Does the test file follow the `{Concept}Tests.cs` pattern?
- [ ] Do test methods follow the `{Method}_{Scenario}_{Outcome}` pattern?
- [ ] If refactoring, did I update all references to renamed tests?
- [ ] Did I run `dotnet build && dotnet test` after renaming?

## Integration with Build Automation

### After Creating/Renaming Tests

Per [agent-automation.md](agent-automation.md), agents MUST:

```bash
# 1. Create or rename test file (following naming conventions)
# 2. Agent MUST verify build and tests automatically
cd project
dotnet build SimWorld.sln
dotnet test

# 3. If build/tests fail, agent fixes immediately
# 4. Only after success, proceed to commit
```

## Common Scenarios

### Scenario 1: Implementing Tests for a New RFC

**User Request**: "Implement tests for RFC-012 (ECS Architecture)"

**Agent Should**:

```
✅ CORRECT Process:

1. Read RFC-012 to understand requirements
2. Create test file: "project/tests/SimWorld.Tests.Unit/Ecs/EntityManagerTests.cs"
   (NOT: RFC012EntityTests.cs)
3. Create test class: "public class EntityManagerTests"
4. Add tests with behavior-focused names:
   - CreateEntity_WithComponents_ReturnsValidEntity()
   - AddComponent_ToExistingEntity_UpdatesComponentList()
5. Add RFC reference in class documentation:
   /// <summary>
   /// Tests for EntityManager implementation.
   /// Implements RFC-012: ECS Architecture for Multi-World Simulation
   /// See: docs/rfcs/012-ecs-architecture-multi-world.md
   /// </summary>
6. Run dotnet build && dotnet test
7. Commit changes
```

### Scenario 2: Refactoring Existing Test with RFC Number

**Existing Code**: `RFC002EventStoreTests.cs`

**Agent Should**:

```bash
# 1. Rename file
mv project/tests/SimWorld.Tests.Unit/EventSourcing/RFC002EventStoreTests.cs \
   project/tests/SimWorld.Tests.Unit/EventSourcing/EventStoreTests.cs

# 2. Update class name and add RFC reference as comment
# 3. Update method names to remove RFC numbers
# 4. Search for any references to the old file/class name
# 5. Run dotnet build && dotnet test
# 6. Commit with message:
#    "refactor(tests): rename RFC002EventStoreTests to EventStoreTests"
```

## Related Documents

- **[agent-automation.md](agent-automation.md)** - Build and test automation rules
- **[DEVELOPMENT_WORKFLOW.md](../DEVELOPMENT_WORKFLOW.md)** - Complete development workflow
- **[docs/TESTING.md](../../docs/TESTING.md)** - Testing infrastructure and coverage

---

**Remember**:

- Test names describe BEHAVIOR, not specification documents
- RFC references belong in COMMENTS, not NAMES
- Domain clarity > Document traceability
