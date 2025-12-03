# Specification: Versioning & Migration Strategy

**Feature Name**: Versioning & Migration Strategy
**RFC**: RFC-011
**Status**: Draft
**Created**: 2025-12-02

---

## 1. Feature Overview

### What is being built?

A comprehensive versioning and migration system that allows Sim-World to evolve event schemas, entity structures, and game rules over time while maintaining compatibility with worlds created in older versions.

### Why is it needed?

As Sim-World develops, we need to:

- Add new fields to events and entities
- Restructure data models for better performance or clarity
- Fix design mistakes without breaking existing save files
- Support long-running worlds across multiple software versions
- Maintain the immutability guarantee of the hash chain (RFC-002)

Without versioning and migration, every schema change would break all existing worlds, making the game unusable for players with save files.

### Who will use it?

- **Players**: Load old save files in new versions seamlessly
- **Developers**: Evolve schemas confidently without fear of breaking saves
- **QA/Testers**: Verify compatibility across versions
- **System**: Automatically migrate data at read-time

---

## 2. Requirements

### 2.1 Functional Requirements

**FR-1**: Every event must carry its schema version number

- Event structure includes `SchemaVersion` field (integer)
- Schema version is set at write-time and never modified

**FR-2**: Every entity must track its schema version

- Materialized entities include `SchemaVersion` field
- Entity schema version reflects the structure used in snapshots

**FR-3**: System must maintain a registry of all schema versions

- Registry maps event types to their version history
- Registry includes semantic version (e.g., "2.1.0"), release date, and severity
- Registry distinguishes between non-breaking, migration-recommended, and migration-required changes

**FR-4**: System must support event payload migration

- Migrators transform old event payloads to latest schema at read-time
- Migration chain allows multi-version jumps (v1 → v2 → v3)
- Migrators are composable and testable

**FR-5**: Projectors must handle all event schema versions

- Projectors receive events of any version
- Projectors migrate payloads to latest before processing
- Projectors never fail on old schema versions

**FR-6**: World metadata must track schema versions used

- World metadata includes creation version (Sim-World version)
- World metadata maps event types to schema versions used
- World metadata maps entity collections to schema versions used
- World metadata includes migration history

**FR-7**: System must check world compatibility on load

- Compatibility check determines: FullyCompatible, MigrationRequired, Incompatible
- System loads directly if fully compatible
- System migrates at read-time if migration required
- System rejects load if incompatible (with clear error message)

**FR-8**: Snapshot migration must support two strategies

- In-place migration: Migrate snapshot collections directly
- Rebuild from events: Ignore snapshot, replay from genesis
- System falls back to rebuild if in-place migration fails

**FR-9**: Breaking changes must have documented upgrade paths

- Deprecation attributes mark old schema elements
- Documentation includes migration notes and replacement suggestions
- Each breaking change has a corresponding migrator implementation

**FR-10**: CLI commands must support migration operations

- Check compatibility of a world
- Preview migration (dry run)
- Execute migration
- Validate migrated world
- List schema versions
- Generate migrator stubs

### 2.2 Non-Functional Requirements

**NFR-1**: Performance

- Migration overhead should be < 5% for on-the-fly read-time migration
- Batch migration should process 10,000+ events per second
- Snapshot migration should complete in < 30 seconds for typical worlds

**NFR-2**: Reliability

- Hash chain must NEVER be modified during migration
- Events remain immutable - migration is read-only
- Migration failures must not corrupt world state
- Fallback to rebuild-from-events always available

**NFR-3**: Testability

- Every migrator must have unit tests
- Roundtrip tests: old events → load → verify correctness
- Compatibility test suite covering all version combinations

**NFR-4**: Maintainability

- Migrators are discoverable via reflection
- New migrators register automatically at startup
- Schema registry is centralized and version-controlled

**NFR-5**: User Experience

- Migration is transparent (users don't see it)
- Clear error messages for incompatible versions
- Migration progress reporting for long operations
- No data loss during migration

### 2.3 Constraints and Limitations

**C-1**: Events are immutable (RFC-002 constraint)

- Migration happens at read-time, never at write-time
- Hash chain is never modified

**C-2**: Migration is forward-only

- Can migrate v1 → v2, but not v2 → v1
- Old versions cannot read new schema versions

**C-3**: World rebase is a last resort

- Rebase creates a NEW world, retires old WorldId
- Rebase recomputes all hashes from genesis
- Used only for extreme schema overhauls (e.g., major 3.0.0 release)

---

## 3. User Stories

### US-1: Evolve Event Schema Without Breaking Worlds

**As a** developer
**I want to** add new fields to event payloads
**So that** I can enhance functionality without breaking existing save files

**Acceptance Criteria:**

- [ ] Can add optional fields to event schema (minor version bump)
- [ ] Old events without new fields load successfully
- [ ] Projectors handle both old and new schema versions
- [ ] No migration code needed for additive changes

---

### US-2: Migrate Old Events to New Schema

**As a** system
**I want to** upgrade old event payloads to the latest schema at read-time
**So that** projectors always work with the current data structure

**Acceptance Criteria:**

- [ ] Migrator transforms v1 payload to v2 payload
- [ ] Migration is transparent to projectors
- [ ] Original event in hash chain remains unchanged
- [ ] Migration is deterministic and repeatable

---

### US-3: Load Old Save Files in New Versions

**As a** player
**I want to** load my save file created in Sim-World 1.x
**So that** I can continue playing in Sim-World 2.x without losing progress

**Acceptance Criteria:**

- [ ] World metadata indicates creation version
- [ ] Compatibility check runs on load
- [ ] Migration happens automatically and transparently
- [ ] World state is correct after migration
- [ ] Can continue evolving the world (add new events)

---

### US-4: Handle Breaking Changes Gracefully

**As a** developer
**I want to** make breaking schema changes (remove fields, change types)
**So that** I can fix design mistakes while maintaining backward compatibility

**Acceptance Criteria:**

- [ ] Deprecated fields are marked with attributes
- [ ] Migrator maps old fields to new structure
- [ ] Documentation explains the breaking change
- [ ] Upgrade path is clear and tested

---

### US-5: Verify World Compatibility Before Loading

**As a** player
**I want to** know immediately if a save file is incompatible
**So that** I get a clear error message instead of data corruption

**Acceptance Criteria:**

- [ ] Compatibility check runs before full world load
- [ ] Returns FullyCompatible, MigrationRequired, or Incompatible
- [ ] Clear error message for incompatible worlds
- [ ] Error message includes required Sim-World version

---

### US-6: Migrate Snapshots Efficiently

**As a** system
**I want to** upgrade old snapshots to new entity schemas
**So that** world loading is fast even for large worlds

**Acceptance Criteria:**

- [ ] Can migrate snapshot collections in-place
- [ ] Falls back to rebuild-from-events if migration fails
- [ ] Snapshot version is tracked in metadata
- [ ] Migration preserves snapshot optimization benefits

---

### US-7: Test Migration Correctness

**As a** developer
**I want to** verify migrators work correctly
**So that** I can deploy schema changes confidently

**Acceptance Criteria:**

- [ ] Unit tests for each migrator
- [ ] Roundtrip tests: create v1 world → migrate → verify state
- [ ] Test framework for migration validation
- [ ] CI runs migration tests automatically

---

### US-8: Chain Migrations Across Multiple Versions

**As a** system
**I want to** migrate from v1 → v2 → v3 automatically
**So that** users can skip intermediate versions

**Acceptance Criteria:**

- [ ] Migration chain discovers all migrators
- [ ] Automatically applies migrators in sequence
- [ ] v1 → v3 works without manual v1 → v2 → v3 steps
- [ ] Chain validates completeness (no gaps)

---

### US-9: Manage Schema Registry

**As a** developer
**I want to** view all schema versions and their metadata
**So that** I understand the version history and plan migrations

**Acceptance Criteria:**

- [ ] CLI command lists all event schema versions
- [ ] CLI shows schema details (version, date, severity)
- [ ] CLI generates migrator stubs
- [ ] Registry is version-controlled (JSON file)

---

### US-10: Preview Migration Changes

**As a** developer
**I want to** run a dry-run migration
**So that** I can verify what will change before executing

**Acceptance Criteria:**

- [ ] `--dry-run` flag shows migration plan
- [ ] Reports which events/entities will be migrated
- [ ] Shows estimated time and resource usage
- [ ] No actual changes made during dry run

---

## 4. Success Criteria

### 4.1 Core Functionality

- [ ] **Backward Compatibility**: Worlds created in any 1.x or 2.x version load successfully in latest version
- [ ] **Hash Chain Immutability**: Events are never modified; migration is read-only
- [ ] **Transparent Migration**: Players don't see migration happening (< 1 second overhead)
- [ ] **Complete Coverage**: Every schema version has a migrator to the next version

### 4.2 Developer Experience

- [ ] **Easy Schema Evolution**: Adding optional fields requires no migration code
- [ ] **Clear Documentation**: Upgrade paths documented for all breaking changes
- [ ] **Fast Iteration**: Can add new schema version and test in < 5 minutes
- [ ] **Confidence**: 100% migration test coverage

### 4.3 Quality Metrics

- [ ] **Migration Success Rate**: > 99.9% of migrations succeed
- [ ] **Performance**: Migration overhead < 5% of load time
- [ ] **Test Coverage**: All migrators have unit tests
- [ ] **Error Clarity**: Incompatible versions provide actionable error messages

### 4.4 Production Readiness

- [ ] **Monitoring**: Migration events logged for observability
- [ ] **Fallback**: Rebuild-from-events always available
- [ ] **Validation**: `sim-world validate` confirms correctness after migration
- [ ] **Rollback**: Can detect and report migration failures without data loss

---

## 5. Out of Scope

### 5.1 Explicitly NOT Included

**Write-Time Migration**:

- We will NOT modify events in the hash chain
- Migration is read-time only (preserves RFC-002 immutability)

**Automatic Schema Inference**:

- We will NOT automatically detect schema changes
- Developers must explicitly version schemas and write migrators

**Cross-World Migration**:

- We will NOT support merging events from multiple worlds
- Each world migrates independently

**Downgrade Support**:

- We will NOT support v2 → v1 migration (forward-only)
- Old versions cannot read new schemas

**GUI Migration Tools**:

- CLI only for initial release
- GUI may be added in future

### 5.2 Future Enhancements

**Potential Later Additions**:

- Auto-generated migrators for simple transformations
- Migration performance profiling and optimization
- Distributed migration for multi-GB worlds
- Migration dry-run with detailed diff output
- Schema comparison tools (diff v1 vs v2)
- Migration analytics (which versions are still in use)

---

## 6. Dependencies

### 6.1 Depends On

- **RFC-001**: Base architecture, event and entity structure
- **RFC-002**: Hash chain immutability constraint
- **RFC-009**: Snapshot versioning and rebuild strategy

### 6.2 Impacts

- **All Event Handlers**: Must handle migrated payloads
- **All Projectors**: Must call migration chain before processing
- **World Loading**: Adds compatibility check step
- **Snapshot Creation**: Includes schema version metadata
- **CLI**: New `schema` and `migrate` commands

---

## 7. Risks and Mitigations

### Risk 1: Migrator Bugs Corrupt State

**Mitigation**:

- Comprehensive unit tests for all migrators
- Roundtrip integration tests
- Fallback to rebuild-from-events if migration fails
- Migration validation checks post-migration

### Risk 2: Performance Degradation

**Mitigation**:

- Cache migrated payloads during projection
- Batch migration CLI for pre-migration
- Snapshot migration reduces event replay overhead

### Risk 3: Complex Migration Chains Break

**Mitigation**:

- Chain validation at startup (no missing migrators)
- Test all version combinations in CI
- Migration chain reports gaps and issues

### Risk 4: Schema Registry Becomes Unwieldy

**Mitigation**:

- Automated schema registration via reflection
- Registry stored in version-controlled JSON
- Deprecation process removes old versions eventually

---

## 8. Open Questions

1. **How long do we support old versions?**

   - Proposal: Support N-2 major versions (e.g., 3.x supports 2.x and 1.x)

2. **Should migration be opt-in or automatic?**

   - Proposal: Automatic for minor/patch, user confirmation for major

3. **How do we handle incompatible worlds?**

   - Proposal: Clear error with required version, no silent failures

4. **What happens if a migrator is missing?**

   - Proposal: Fail fast with error, require complete chain

5. **Can users disable migration for performance?**
   - Proposal: No - migration is required for correctness

---

## 9. Acceptance Checklist

Before considering this feature complete:

- [ ] All functional requirements implemented
- [ ] All user stories have passing tests
- [ ] Performance benchmarks meet NFR targets
- [ ] Documentation complete (upgrade guides, API docs)
- [ ] CLI commands implemented and tested
- [ ] Migration test framework in place
- [ ] At least one real migration deployed (e.g., Species v1 → v2)
- [ ] Roundtrip test for full version upgrade (1.0 → 2.0)
- [ ] Code review completed
- [ ] QA testing on real save files

---

## 10. Notes

- Migration is a cross-cutting concern affecting all event types
- Start with simple migrators (field renames) before complex ones
- Document upgrade paths in `CHANGELOG.md` for each release
- Consider versioning the migration system itself (meta-versioning)
- Hash chain immutability is non-negotiable - migration is always read-only
