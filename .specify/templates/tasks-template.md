# Task List: [Feature Name]

**Based on Plan**: [Link to plan.md]
**Created**: [Date]
**Last Updated**: [Date]

---

## Overview

**Total Tasks**: [Count]
**Estimated Effort**: Small | Medium | Large
**Current Phase**: [Phase name]

---

## Task 1: Create JSON Schemas

**Priority**: High
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Small
**Status**: ❌ Not Started | 🔄 In Progress | ✅ Complete

### Description

Create JSON schema definitions for all events and entities in this feature.

### Acceptance Criteria

- [ ] Event schema created in `project/schemas/[feature]/event-schema.json`
- [ ] Entity schema created in `project/schemas/[feature]/entity-schema.json`
- [ ] Schemas validate successfully
- [ ] DTOs can be generated from schemas

### Files to Create

- `project/schemas/[feature]/event-schema.json`
- `project/schemas/[feature]/entity-schema.json`

### Testing

- Validate schemas with JSON Schema validator
- Generate DTOs with QuickType

---

## Task 2: Define Contract Interfaces

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 1
**Estimated Effort**: Small
**Status**: ❌ Not Started

### Description

Create contract interfaces in the appropriate domain contract project.

### Acceptance Criteria

- [ ] Interfaces defined in `project/contracts/SimWorld.[Domain]/`
- [ ] No behavior, no external dependencies
- [ ] XML documentation complete
- [ ] Follows naming conventions

### Files to Create

- `project/contracts/SimWorld.[Domain]/I[Service].cs`
- `project/contracts/SimWorld.[Domain]/[Entity].cs`
- `project/contracts/SimWorld.[Domain]/Models/[Model].cs`

### Testing

- Compiles without warnings
- ReSharper/Rider code inspection clean

---

## Task 3: Implement Domain Service

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 2
**Estimated Effort**: Medium
**Status**: ❌ Not Started

### Description

Implement the domain service that orchestrates business logic and emits events.

### Acceptance Criteria

- [ ] Service implemented in `project/plugins/SimWorld.[Domain].Evolution/`
- [ ] Validation logic included
- [ ] Events emitted for state changes
- [ ] Hash computation correct
- [ ] Follows ECS architecture rules

### Files to Create

- `project/plugins/SimWorld.[Domain].Evolution/[Service].cs`
- `project/plugins/SimWorld.[Domain].Evolution/[Service]Tests.cs`

### Testing

- Unit tests for validation logic
- Unit tests for event emission
- Mock event store

---

## Task 4: Create ECS System

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 3
**Estimated Effort**: Medium
**Status**: ❌ Not Started

### Description

Create the ECS system that queries components and calls domain services.

### Acceptance Criteria

- [ ] System implemented with Arch ECS
- [ ] Query description defined
- [ ] No direct database access
- [ ] Calls domain service for mutations
- [ ] Parallelizable where possible

### Files to Create

- `project/plugins/SimWorld.[Domain].Evolution/Systems/[System].cs`
- `project/plugins/SimWorld.[Domain].Evolution/Systems/[System]Tests.cs`

### Testing

- Unit tests with mock world
- Query pattern correctness
- Event emission verified

---

## Task 5: Add Event Significance Policy

**Priority**: Medium
**Complexity**: Simple
**Dependencies**: Task 3
**Estimated Effort**: Small
**Status**: ❌ Not Started

### Description

Define when events should be emitted based on significance rules.

### Acceptance Criteria

- [ ] Policy class created
- [ ] JSON configuration file created
- [ ] Minimum interval defined
- [ ] Significance threshold clear

### Files to Create

- `project/plugins/SimWorld.[Domain].Evolution/Policies/[Policy].cs`
- `project/plugins/SimWorld.[Domain].Evolution/Policies/[policy-config].json`

### Testing

- Test edge cases (at/near threshold)
- Test interval enforcement

---

## Task 6: Create ArangoDB Collections

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 2
**Estimated Effort**: Small
**Status**: ❌ Not Started

### Description

Define collections and edge relationships in ArangoDB.

### Acceptance Criteria

- [ ] Document collection created
- [ ] Edge collection(s) created
- [ ] Indexes defined
- [ ] Schema validation rules set

### Files to Create

- `project/scripts/arangodb/create-[feature]-collections.aql`
- Migration script if needed

### Testing

- Run script on test database
- Verify collections exist
- Test index performance

---

## Task 7: Implement Repository

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 6
**Estimated Effort**: Medium
**Status**: ❌ Not Started

### Description

Create repository for persisting entities and events to ArangoDB.

### Acceptance Criteria

- [ ] Repository implements contract
- [ ] CRUD operations defined
- [ ] Graph traversal queries included
- [ ] Connection handling correct
- [ ] Error handling robust

### Files to Create

- `project/plugins/SimWorld.Storage.ArangoDB/Repositories/[Repository].cs`
- `project/plugins/SimWorld.Storage.ArangoDB/Repositories/[Repository]Tests.cs`

### Testing

- Integration tests with real ArangoDB
- Test all CRUD operations
- Test graph queries
- Test error conditions

---

## Task 8: Create State Projector

**Priority**: Medium
**Complexity**: Medium
**Dependencies**: Task 7
**Estimated Effort**: Medium
**Status**: ❌ Not Started

### Description

Implement projector that rebuilds state from event stream.

### Acceptance Criteria

- [ ] Projector handles all event types
- [ ] State correctly derived from events
- [ ] Idempotent (replay safe)
- [ ] Performance acceptable

### Files to Create

- `project/plugins/SimWorld.[Domain].Evolution/Projectors/[Projector].cs`
- `project/plugins/SimWorld.[Domain].Evolution/Projectors/[Projector]Tests.cs`

### Testing

- Oracle test: Events → State reconstruction
- Test event replay
- Test idempotency

---

## Task 9: Write Unit Tests

**Priority**: High
**Complexity**: Medium
**Dependencies**: Tasks 3, 4, 5
**Estimated Effort**: Medium
**Status**: ❌ Not Started

### Description

Comprehensive unit test coverage for all components.

### Acceptance Criteria

- [ ] 80%+ code coverage
- [ ] Domain service logic tested
- [ ] ECS system logic tested
- [ ] Policy logic tested
- [ ] Edge cases covered

### Files to Create/Modify

- Various `*Tests.cs` files

### Testing

- Run `dotnet test`
- Check coverage report
- All tests pass

---

## Task 10: Write Integration Tests

**Priority**: High
**Complexity**: Medium
**Dependencies**: Tasks 7, 8
**Estimated Effort**: Medium
**Status**: ❌ Not Started

### Description

End-to-end integration tests with real dependencies.

### Acceptance Criteria

- [ ] Event flow tested end-to-end
- [ ] ArangoDB operations tested
- [ ] Event chain integrity verified
- [ ] Graph queries tested

### Files to Create

- `project/tests/SimWorld.Tests.Integration/[Feature]IntegrationTests.cs`

### Testing

- Run with Docker Compose (ArangoDB)
- All assertions pass
- Cleanup after tests

---

## Task 11: Write Oracle Tests

**Priority**: High
**Complexity**: Complex
**Dependencies**: Task 8
**Estimated Effort**: Large
**Status**: ❌ Not Started

### Description

Determinism and replay verification tests.

### Acceptance Criteria

- [ ] Same seed → same events (determinism)
- [ ] Event replay → correct state
- [ ] Hash chain verification passes
- [ ] No external dependencies in replay

### Files to Create

- `project/tests/SimWorld.Tests.Oracle/[Feature]OracleTests.cs`

### Testing

- Run multiple times with same seed
- Verify bit-identical results
- Test hash chain integrity

---

## Task 12: Update Documentation

**Priority**: Medium
**Complexity**: Simple
**Dependencies**: All previous tasks
**Estimated Effort**: Small
**Status**: ❌ Not Started

### Description

Document the feature in README, RFCs, or other appropriate locations.

### Acceptance Criteria

- [ ] XML comments on all public APIs
- [ ] README updated (if needed)
- [ ] RFC updated (if needed)
- [ ] Examples provided

### Files to Create/Modify

- README.md sections
- RFC appendices
- Code examples

### Testing

- Documentation renders correctly
- Examples compile and run

---

## Summary

### Completed

- [ ] Task 1
- [ ] Task 2
- [ ] Task 3
- [ ] Task 4
- [ ] Task 5
- [ ] Task 6
- [ ] Task 7
- [ ] Task 8
- [ ] Task 9
- [ ] Task 10
- [ ] Task 11
- [ ] Task 12

### Blocked

- None

### Next Steps

1. Start with Task 1 (Create JSON Schemas)
2. Proceed sequentially respecting dependencies
3. Mark tasks complete as you finish them

---

## Notes

[Any additional notes, decisions, or context]
