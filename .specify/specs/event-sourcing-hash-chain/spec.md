# Specification: Event Sourcing and Hash Chain

**Status**: Draft
**Author**: Spec-Kit Workflow
**Created**: 2025-12-02
**Last Updated**: 2025-12-02
**Based On**: RFC-002: Event Sourcing and Hash Chain Implementation

---

## 1. Feature Overview

### What is Being Built?

A **complete event sourcing and hash chain infrastructure** that provides blockchain-style traceability for all world changes without the cost and complexity of actual blockchain technology.

This system ensures that:

- Every change to the world is recorded as an immutable event
- Events are cryptographically chained to prevent tampering
- Complete world history can be verified and replayed
- Any past state can be reconstructed from the event stream

### Why is it Needed?

**Core Problems Solved**:

1. **Traceability Crisis**: Without event sourcing, we lose the history of how the world evolved

   - Can't answer "how did this species emerge?"
   - Can't trace language evolution from proto-form to modern dialects
   - Can't debug unexpected simulation outcomes

2. **State Corruption**: Without hash chains, data can be corrupted without detection

   - No way to verify world integrity
   - No protection against accidental or malicious tampering
   - Can't trust replayed simulations

3. **Debugging Nightmare**: Without event logs, debugging is nearly impossible

   - Can't reproduce issues
   - Can't identify when/why state diverged
   - Can't validate determinism

4. **Analytics Limited**: Without history, we can't analyze patterns
   - Can't study evolutionary trends
   - Can't identify causal relationships
   - Can't generate narrative histories

**Business Value**:

- Users can trust that their world simulations are authentic and verifiable
- Developers can debug and optimize with complete visibility
- Researchers can analyze long-term patterns and emergent behaviors
- The system can detect and prevent data corruption automatically

### Who Will Use It?

**Direct Users** (Developers):

- Domain system developers (geology, language, species, etc.)
- ECS system implementers
- Testing engineers (oracle tests, replay tests)
- Database administrators

**Indirect Users**:

- End users who benefit from world integrity
- AI agents that analyze world history
- Researchers studying emergent patterns
- Content creators who need verifiable worlds

---

## 2. Requirements

### 2.1 Functional Requirements

#### Must Have

**Event Recording**

- [ ] Every significant world change must be recorded as a `WorldEvent`
- [ ] Events must contain: id, worldId, tick, eventType, domainLayer, entityType, entityId, payload
- [ ] Events must support schema versioning for future migrations
- [ ] Events must include causal relationships (what triggered this event)
- [ ] Events must be append-only (no updates or deletes)

**Hash Chain Integrity**

- [ ] Each event must compute a cryptographic hash (SHA256)
- [ ] Each event must reference the previous event's hash
- [ ] Genesis events (first event) must have `previousHash = null`
- [ ] Hash computation must be deterministic (same input → same hash)
- [ ] Any tampering with events must break the hash chain

**Event Storage**

- [ ] Events must be stored persistently (ArangoDB)
- [ ] Events must be queryable by: worldId, tick range, domain, entity type, entity id
- [ ] Events must be retrievable in chronological order
- [ ] Event appends must be atomic and consistent
- [ ] Storage must support high write throughput (1000+ events/sec)

**Chain Verification**

- [ ] System must verify hash chain integrity on demand
- [ ] System must identify the first invalid event in a corrupted chain
- [ ] System must verify individual events against their predecessors
- [ ] System must compute Merkle roots for multi-chain architectures

**Event Replay**

- [ ] System must reconstruct any past world state from event stream
- [ ] Replay must be deterministic (same events → same state)
- [ ] Replay must be verifiable (reconstructed state matches original)

#### Should Have

**Performance Optimization**

- [ ] Support snapshots to avoid replaying from genesis
- [ ] Support multi-chain architecture (separate chains per domain)
- [ ] Support batch event queries
- [ ] Support event archival/compression for old events

**Causality Tracking**

- [ ] Track immediate causal relationships (event A caused event B)
- [ ] Track causal chains (event A → B → C → D cascade)
- [ ] Query events by causal chain

**Event Significance**

- [ ] Support event significance scoring (1-10)
- [ ] Support event filtering by significance
- [ ] Support significance-based logging policies

#### Could Have (Future)

**External Anchoring**

- [ ] Publish world hash to external blockchain (Ethereum, Solana)
- [ ] Verify local world against external anchor
- [ ] Generate Merkle proofs for specific events

**Advanced Features**

- [ ] Event encryption for sensitive simulations
- [ ] Multi-world event synchronization
- [ ] Event-based time travel UI
- [ ] Automatic anomaly detection in event streams

### 2.2 Non-Functional Requirements

**Performance**

- Event append: < 10ms (P95)
- Event query (1000 events): < 50ms
- Chain verification (10,000 events): < 1 second
- Snapshot creation: < 5 seconds for 100MB world
- Snapshot load + replay: < 2 seconds to any tick

**Reliability**

- 99.99% uptime for event store
- Zero data loss (events are permanent)
- Automatic recovery from database failures
- Graceful degradation if verification is slow

**Scalability**

- Support 1M+ events per world
- Support 100+ concurrent worlds
- Support 10+ domain chains per world
- Support event payload up to 1MB

**Security**

- Hash algorithm must be cryptographically secure (SHA256 minimum)
- Event storage must prevent unauthorized modifications
- Hash chain verification must detect all tampering attempts
- Event queries must not leak information across worlds

**Maintainability**

- Schema versioning must support backward compatibility
- Event migrations must be automated
- System must self-verify on startup
- Comprehensive error messages for verification failures

### 2.3 Constraints and Limitations

**Technical Constraints**

- Must use ArangoDB for storage (project requirement)
- Must use Arch ECS for runtime state (project requirement)
- Must use .NET 9+ (project requirement)
- Hash algorithm is SHA256 (cannot change without breaking chains)

**Design Constraints**

- Events are immutable (no updates allowed)
- Hash computation must be deterministic
- Event ordering must match tick ordering
- Cannot delete events (only archive/hide)

**Performance Constraints**

- Event payloads should be < 100KB (soft limit)
- Verification should not block simulation
- Replay should complete in reasonable time (< 1 min for 100K events)

---

## 3. User Stories

### Story 1: Record World Change

**As a** domain system developer
**I want** to emit an event whenever my system changes world state
**So that** the change is permanently recorded and traceable

**Acceptance Criteria**:

- [ ] I can call `eventStore.AppendAsync()` with event details
- [ ] System automatically computes hash and chains to previous event
- [ ] Event is persisted atomically
- [ ] I receive confirmation with event ID
- [ ] Event appears in queries immediately

### Story 2: Verify World Integrity

**As a** world administrator
**I want** to verify that a world's event chain has not been tampered with
**So that** I can trust the simulation results

**Acceptance Criteria**:

- [ ] I can call `verificationService.VerifyWorldAsync(worldId)`
- [ ] System checks every event's hash and chain reference
- [ ] System reports overall status (valid/invalid)
- [ ] If invalid, system identifies the first corrupted event
- [ ] Verification completes in < 1 second for typical worlds

### Story 3: Replay World History

**As a** simulation developer
**I want** to reconstruct a world's state at any past tick
**So that** I can debug issues or analyze historical patterns

**Acceptance Criteria**:

- [ ] I can specify a target tick
- [ ] System loads nearest snapshot (if available)
- [ ] System replays events from snapshot to target tick
- [ ] Reconstructed state matches original state exactly
- [ ] Replay completes in reasonable time

### Story 4: Query Event History

**As a** historian or analyst
**I want** to query events by type, domain, entity, or time range
**So that** I can analyze patterns and generate narratives

**Acceptance Criteria**:

- [ ] I can query by worldId (required)
- [ ] I can filter by tick range
- [ ] I can filter by domain layer
- [ ] I can filter by entity type/id
- [ ] Results are ordered chronologically
- [ ] Query completes in < 50ms for typical queries

### Story 5: Track Causality

**As a** simulation analyst
**I want** to understand what caused a specific event
**So that** I can trace the chain of cause and effect

**Acceptance Criteria**:

- [ ] Events include `causalEventId` (immediate cause)
- [ ] Events include `causalChainId` (grouped cascade)
- [ ] I can query all events in a causal chain
- [ ] I can build a causal graph from events
- [ ] Causal relationships are preserved in replay

### Story 6: Create Snapshots

**As a** performance-conscious developer
**I want** to create periodic snapshots of world state
**So that** I don't have to replay from genesis every time

**Acceptance Criteria**:

- [ ] I can call `snapshotStore.SaveSnapshotAsync()`
- [ ] Snapshot includes full world state + chain hash
- [ ] Snapshot includes tick number
- [ ] System can load snapshot and resume from there
- [ ] Snapshots don't interfere with ongoing simulation

### Story 7: Verify Determinism

**As a** quality assurance engineer
**I want** to verify that replaying events produces identical results
**So that** I can trust the simulation is deterministic

**Acceptance Criteria**:

- [ ] I can replay the same event stream multiple times
- [ ] Each replay produces identical state
- [ ] Each replay produces identical hashes
- [ ] Any non-determinism is immediately detected
- [ ] Test completes automatically (oracle test)

---

## 4. Success Criteria

### How Will We Know It's Done?

**Functional Completeness**:

- [ ] All "Must Have" requirements implemented
- [ ] All user stories have passing tests
- [ ] Event store handles all CRUD operations
- [ ] Hash chain verification works correctly
- [ ] Replay reconstructs state accurately

**Performance Targets Met**:

- [ ] Event append < 10ms (P95)
- [ ] Event query < 50ms for 1000 events
- [ ] Chain verification < 1s for 10K events
- [ ] Snapshot load + replay < 2s

**Quality Assurance**:

- [ ] 80%+ code coverage
- [ ] All unit tests pass
- [ ] All integration tests pass
- [ ] All oracle tests pass (determinism verified)
- [ ] Zero hash chain verification failures on test data

**Documentation Complete**:

- [ ] XML comments on all public APIs
- [ ] Architecture docs updated
- [ ] Event emission patterns documented
- [ ] Migration guide for adding new event types

**Production Ready**:

- [ ] ArangoDB collections created
- [ ] Indexes optimized
- [ ] Error handling comprehensive
- [ ] Logging configured
- [ ] Monitoring hooks in place

### What Does "Working" Look Like?

**For Developers**:

1. I can emit events from any domain system
2. Events are automatically chained and hashed
3. I can query event history easily
4. Hash chain verification always passes for valid data
5. Replay produces identical results

**For End Users**:

1. World simulations are verifiable
2. World history is complete and traceable
3. Corrupted worlds are detected automatically
4. Simulation results are reproducible

**For the System**:

1. Events flow from domain systems → event store → database
2. Hash chains maintain integrity automatically
3. Verification runs on demand without performance impact
4. Snapshots enable fast state reconstruction

### What Metrics Define Success?

**Technical Metrics**:

- Hash chain verification success rate: 100% for uncorrupted data
- Event append throughput: 1000+ events/sec
- Replay accuracy: 100% (bit-identical state)
- Storage efficiency: < 1KB per event average

**Developer Metrics**:

- Time to add new event type: < 30 minutes
- Time to query event history: < 1 minute
- Time to verify world: < 10 seconds
- Code coverage: 80%+

**Quality Metrics**:

- Zero hash computation errors
- Zero chain verification false positives
- Zero data loss incidents
- 99.99% uptime

---

## 5. Out of Scope

### Explicitly NOT Part of This Feature

**External Blockchain Integration**:

- Publishing hashes to Ethereum/Solana/etc.
- External anchor verification
- NFT-style world ownership
- ⚠️ **Reason**: Nice-to-have for future, not core requirement

**Multi-Player Synchronization**:

- Syncing events across multiple clients
- Conflict resolution for concurrent edits
- Real-time event streaming
- ⚠️ **Reason**: Sim-World is single-player focused initially

**Event Encryption**:

- Encrypting event payloads
- Access control per event
- Key management
- ⚠️ **Reason**: Not needed for initial release

**Advanced Analytics UI**:

- Timeline visualization
- Causal graph rendering
- Event search UI
- ⚠️ **Reason**: Backend infrastructure first, UI later

**Event Schema Evolution UI**:

- Visual schema migration tool
- Automatic event upgrades
- Schema compatibility checker
- ⚠️ **Reason**: Manual migration acceptable for now

**Event Compression**:

- Compressing old events
- Archiving to cold storage
- Automatic cleanup policies
- ⚠️ **Reason**: Optimize later when scale demands it

### Future Enhancements to Consider Later

**Phase 2** (After Initial Release):

- Snapshot scheduling (automatic periodic snapshots)
- Event significance policies (auto-filter low-importance events)
- Multi-chain Merkle tree optimization
- Event query performance tuning

**Phase 3** (Long-Term):

- External blockchain anchoring (optional)
- Event-based time travel UI
- Anomaly detection in event streams
- Event compression and archival

**Phase 4** (Research):

- Multi-world event synchronization
- Distributed event store
- Event stream processing (real-time analytics)
- AI-powered event pattern recognition

---

## 6. Dependencies

### Depends On

- **RFC-001**: Core architecture (event types, domain layers)
- **ArangoDB**: Database infrastructure
- **Arch ECS**: Runtime component storage
- **.NET 9**: Platform and libraries

### Depended On By

- **All Domain Systems**: Geology, Climate, Species, Language, Culture, etc.
- **Replay Engine**: Deterministic world reconstruction
- **Testing Infrastructure**: Oracle tests, integration tests
- **Analytics Systems**: Historical analysis, pattern detection

---

## 7. Open Questions

### To Be Resolved Before Implementation

1. **Snapshot Frequency**: How often should snapshots be created?

   - Every 1000 ticks? Every hour? On-demand only?
   - **Impact**: Storage cost vs replay performance

2. **Event Significance Policy**: Who decides which events are "significant"?

   - Domain systems? Centralized policy? Configurable?
   - **Impact**: Event volume and query performance

3. **Multi-Chain Strategy**: Should each domain layer have its own chain?

   - Single global chain? Per-domain chains? Hybrid?
   - **Impact**: Verification complexity and parallelization

4. **Event Payload Size Limit**: What's the hard limit for event payloads?

   - 100KB? 1MB? Unlimited?
   - **Impact**: Database performance and storage cost

5. **Schema Migration Strategy**: How do we handle event schema changes?
   - Versioning only? Automatic upgrades? Both?
   - **Impact**: Backward compatibility and replay correctness

### To Be Clarified

- Error handling: Fail fast or best-effort on hash mismatches?
- Concurrent world support: Isolate chains or allow cross-world queries?
- Event deletion: Soft delete only or hard delete allowed?
- Hash algorithm: SHA256 forever or plan for migration to SHA3?

---

## 8. References

- **RFC-002**: Event Sourcing and Hash Chain Implementation (technical details)
- **RFC-001**: Sim-World Architecture (event types, domain layers)
- **.agent/rules/event-sourcing.md**: Event-first design rules
- **.agent/rules/schema-management.md**: JSON Schema guidelines
- **Martin Fowler - Event Sourcing**: https://martinfowler.com/eaaDev/EventSourcing.html
