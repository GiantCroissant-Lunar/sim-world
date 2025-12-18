# RFC-026: Embedded Storage Profile via UnifyStorage (RocksDB Graphs + Events)

## Status: In Progress (Phases 0-5 Complete)

## Author: (Architecture Review)

## Created: 2025-12-18

## Depends On: RFC-001, RFC-002, RFC-009, RFC-011, RFC-022, RFC-025

---

## 1. Overview

This RFC proposes an **embedded storage profile** for sim-world that:

1. Enables “clone → build → run” **without Docker** (no ArangoDB required for local dev).
2. Introduces a **RocksDB-backed graph provider** using the shared `unify-storage` graph traversal stack (Satsuma + key schema).
3. Introduces a **RocksDB-backed event store provider** suitable for the hash-chained event log (RFC-002).
4. Preserves the **provider-agnostic contracts** formalized in RFC-025 and the capability-based project organization of RFC-022.

The intent is not to delete ArangoDB immediately. The intent is to:

- Make embedded providers first-class (especially for local dev and CI),
- Make ArangoDB optional (and later removable), and
- Align sim-world’s storage evolution with the shared plate-projects effort (`unify-storage`).

---

## 2. Why This RFC Exists (Problem Statement)

sim-world currently has a storage “wall” for new contributors and local workflows:

- **ArangoDB dependency** introduces Docker + orchestration overhead.
- **Storage plugin sprawl** increases maintenance cost (separate projects per provider per surface).
- **Graph traversal** is central to domain logic (ancestry, etymology, region adjacency), but the primary graph provider is a remote DB.
- **Event store** is foundational (RFC-002) and currently tied to remote DB infrastructure.

In parallel, `unify-storage` is now functional for:

- Provider-agnostic interfaces (`UnifyStorage.Abstractions`)
- Graph traversal stack (KV + key schema + Satsuma graph algorithms)
- LiteDB document store runtime (and a RocksDB document store runtime over a KV abstraction)

This RFC defines how sim-world can **adopt** the shared work without forcing a “big bang” rewrite.

---

## 3. Goals

### 3.1 Primary Goals

1. **Local dev works out-of-the-box**
   - A default storage configuration that requires no external services.
2. **Embedded graph traversal**
   - Provide an embedded `IGraphStore` provider suitable for domain traversal workloads.
3. **Embedded event store**
   - Provide a `IEventStore` provider that supports hash-chained append and deterministic ordering.
4. **Provider-agnostic contracts remain stable**
   - No Arango/LiteDB/RocksDB concepts leak into `SimWorld.Abstractions.Storage`.
5. **Deterministic persisted keys**
   - No reliance on `.NET string.GetHashCode()` or other non-deterministic values in persisted key material.

### 3.2 Secondary Goals

1. **Cross-project reuse**
   - Reuse `unify-storage` abstractions and traversal algorithms where appropriate.
2. **Incremental migration**
   - Introduce embedded providers behind config switches, not via breaking rewrites.
3. **Production flexibility**
   - Keep ArangoDB provider available during transition.

---

## 4. Non-goals (For This RFC)

1. **Deleting ArangoDB immediately**
   - This RFC enables a transition path; it does not require the deletion to land in the same PR.
2. **Rewriting every repository/service**
   - We focus on provider surfaces and wiring, not wholesale domain rewrites.
3. **Solving high-scale indexing**
   - RocksDB indexing strategies and secondary indexes will evolve; correctness and determinism come first.
4. **Unifying all storage into a single DB**
   - Documents may remain in LiteDB while graphs/events move to RocksDB.

---

## 5. Current State (Facts, Not Aspirations)

### 5.1 sim-world Storage Surfaces

sim-world has provider-agnostic interfaces:

- `SimWorld.Abstractions.Storage.IDocumentStore`
- `SimWorld.Abstractions.Storage.IGraphStore`
- `SimWorld.Storage.IEventStore` (note: namespace differs from folder location)

and provider implementations:

- Documents: LiteDB, ArangoDB (partial / legacy)
- Graphs: ArangoDB, InMemory
- Events: ArangoDB

### 5.2 unify-storage Status (as of 2025-12-18)

From `unify-storage/docs/SESSION-HANDOVER-2025-12-18.md`:

- Graph traversal stack is implemented and tested (48/48 tests passing in unify-storage).
- The traversal stack assumes a KV store and an `N:/O:/I:` key schema.

Important technical realities to account for:

1. `UnifyStorage.Abstractions` currently defines:
   - `IDocumentStore`, `IGraphStore`, `IKeyValueStore`, `ISpecification`, `IQueryCompiler`, `QueryOptions`, `GraphKeySchema`
2. `UnifyStorage.Abstractions` **does not currently include `IEventStore`**
   - The `.csproj` description mentions it, but no interface exists.
3. `UnifyStorage.Runtime.RocksDb` is a runtime over `IKeyValueStore`
   - It does **not** currently ship a real RocksDB-backed `IKeyValueStore` implementation.

### 5.3 Compatibility Gaps Identified

Interface similarity is not enough: semantics matter.

#### 5.3.1 Document store mismatch

`SimWorld.Abstractions.Storage.IDocumentStore` has an overload:

- `CountAsync<T>(string collection, ISpecification<T> specification, CancellationToken ct = default)`

`UnifyStorage.Abstractions.IDocumentStore` does **not** currently include that overload.

Additionally:

- `SimWorld.Abstractions.Storage.QueryOptions` supports `Offset` and multi-column `SortBy` (list of `SortExpression`).
- `UnifyStorage.Abstractions.QueryOptions` supports `Skip` and single-column `SortBy` + `SortDescending`.

#### 5.3.2 Graph store semantic mismatch

sim-world `IGraphStore` commonly uses **Arango-style handles**:

- `"{collection}/{id}"` (e.g., `"regions/abc123"`)

`UnifyStorage.Runtime.RocksDb.RocksDbGraphStore` currently parses vertex IDs as `long` via `long.Parse(vertexId)`,
and uses `edgeCollection.GetHashCode()` to compute an edge type identifier.

Consequences:

1. **`collection/id` handles are not accepted** by the current runtime implementation.
2. **`string.GetHashCode()` is non-deterministic across processes** in modern .NET, and must not be used for persisted identifiers.
3. The runtime `GraphKeySchema` does not include a world dimension (multi-world isolation must be explicit).

This RFC therefore specifies _required adjustments_ to make “RocksDB graphs” a viable sim-world provider.

---

## 6. Proposed Change (High-Level)

Introduce a first-class “Embedded Storage Profile” with:

- **Documents**: LiteDB provider (existing) as the default embedded document store.
- **Graphs**: RocksDB provider (new) for `IGraphStore`.
- **Events**: RocksDB provider (new) for `IEventStore`.

At the code/project level:

1. Add new provider plugin(s) under `project/plugins/`:
   - `SimWorld.Storage.Provider.RocksDb` (recommended consolidation)
   - or split into:
     - `SimWorld.Storage.Graphs.RocksDb`
     - `SimWorld.Storage.Events.RocksDb`
2. Add configuration-driven selection for:
   - Documents provider
   - Graphs provider
   - Events provider
3. Define a deterministic key schema for:
   - Graph edges
   - Node identity mapping (if needed)
   - Event log indexing
4. Adopt `unify-storage` traversal algorithms (Satsuma) where they fit, but **not** the non-deterministic pieces (notably `GetHashCode`).

---

## 7. Design Principles (Storage-Specific)

1. **Determinism**
   - Given the same inputs, persisted keys and hash-chains must be stable across runs/machines/framework versions.
2. **Isolation**
   - A single dev machine may host multiple worlds; world data must not collide by default.
3. **Atomicity**
   - Event append and graph edge writes must be atomic at the logical operation level (use RocksDB batches / transactions).
4. **Recoverability**
   - Backups and corruption detection must be possible (RocksDB checkpoint/backup where available).
5. **Parity**
   - InMemory provider remains the semantic reference for unit tests; embedded providers aim for parity where practical.

---

## 8. Storage Profiles

Define named profiles to simplify host wiring:

### 8.1 `Embedded` Profile (Default for local dev)

- Documents: LiteDB
- Graphs: RocksDB
- Events: RocksDB
- TimeSeries: unchanged (out of scope for this RFC)

### 8.2 `LegacyArango` Profile (Current default, transitional)

- Documents: LiteDB or ArangoDB (depending on host)
- Graphs: ArangoDB
- Events: ArangoDB

### 8.3 `Hybrid` Profile (Optional)

- Documents: LiteDB
- Graphs: RocksDB (for traversal acceleration)
- Events: ArangoDB (until embedded event store is proven)

The `Hybrid` profile is particularly valuable for migration: it reduces traversal pain first while keeping the authoritative event log unchanged.

---

## 9. Graphs: RocksDB Provider Design

### 9.1 What sim-world `IGraphStore` Must Support

`SimWorld.Abstractions.Storage.IGraphStore` requires:

- BFS-style traversal (outbound/inbound/any) with depth bounds
- Neighbor enumeration
- Shortest path (unweighted, currently BFS semantics)
- Edge creation and deletion

It also assumes:

- Vertex identifiers are **strings**
- Returned vertices are materialized objects (`T`), not IDs

### 9.2 Key Architectural Question: Where Do Vertex Records Live?

There are two viable models:

#### Model A (Edge-only graph store + external vertex resolution) — Recommended

- Graph provider stores and traverses **edges** only.
- Vertex materialization (`T`) is resolved from the document store via IDs.

Pros:

- No duplicate vertex storage.
- Documents remain in LiteDB, preserving query semantics.
- Graph provider is purely an index + traversal engine.

Cons:

- Traversal must map node IDs back to document IDs.
- Extra lookups on traversal results (may be mitigated by batching and caching).

#### Model B (Graph store as vertex store)

- Graph provider stores node records (`N:`) and returns vertices by deserializing them.
- Document store becomes optional for those vertex types.

Pros:

- Traversal can return `T` without external reads.
- Works well for traversal-focused domains (e.g., etymology).

Cons:

- Duplication (or replacement) of document storage.
- Requires defining how node records are written/updated (sim-world currently writes documents, not graph nodes).

This RFC adopts **Model A** as the default for sim-world.
Model B remains an optimization path for specific domains.

### 9.3 Deterministic Vertex Identity Strategy

To store edges efficiently, RocksDB keys should be compact and sortable.
`unify-storage` currently models node IDs as `long`.

For Model A we need a bidirectional mapping:

- `vertexHandle` (sim-world): `"collection/id"` string
- `nodeId` (graph internal): `long` (or `ulong`)

#### 9.3.1 Option 1: Allocate sequential IDs (recommended for collision-free mapping)

Maintain a mapping table in RocksDB:

- `V:{worldId}:{vertexHandle}` → `nodeId`
- `R:{worldId}:{nodeId}` → `vertexHandle`
- `C:{worldId}:nextNodeId` → counter (atomic increment)

Advantages:

- No collision risk.
- `nodeId` is compact and sortable.
- Reverse lookup is guaranteed.

Disadvantages:

- Requires lookup (and sometimes allocation) on edge writes.
- Requires persistent counter management.

#### 9.3.2 Option 2: Hash the handle to 64-bit (acceptable only with collision handling)

Compute:

```
nodeId = StableHash64(worldId + "\0" + vertexHandle)
```

and persist a collision-set:

- `R:{worldId}:{nodeId}` → list of vertexHandles OR a small structure that can represent collisions.

This is not recommended as the default because collision handling becomes a permanent complexity tax.

### 9.4 Deterministic Edge Type Identifier

The persisted edge type identifier must be deterministic.

**Constraint**: `.NET string.GetHashCode()` is randomized per process and must not be used.

Define a stable `EdgeTypeId`:

- `EdgeTypeId = StableHash32(edgeCollectionName)` (e.g., FNV-1a 32-bit over UTF-8)
- Alternatively, store edgeCollectionName in key material directly (larger keys, but simpler).

This RFC recommends **StableHash32** and mandates that any persisted “type id” be derived from a deterministic algorithm.

### 9.5 World Isolation for Graph Keys

Graph keys must be isolated per world.

Two supported approaches:

1. **Separate DB per world**: each world has its own RocksDB directory.
2. **Keyspace prefixing**: include `worldId` (or a world numeric id) in every key prefix.

This RFC recommends: **separate DB per world** by default.
Keyspace prefixing remains an option for hosts that want a single DB directory.

### 9.6 Proposed Graph Key Schema (Model A, per-world DB)

Per world database (directory): `data/worlds/{worldId}/graphs/`

Keys (byte strings, UTF-8 for readability; binary encoding is allowed as an optimization):

```
# Vertex mapping
V:{vertexHandle}                 -> {nodeId} (8 bytes LE)
R:{nodeId}                       -> {vertexHandle} (UTF-8)
C:nextNodeId                     -> {nodeId} (8 bytes LE)

# Edges
O:{fromNodeId}:{edgeTypeId}:{toNodeId} -> edgePayload (optional)
I:{toNodeId}:{edgeTypeId}:{fromNodeId} -> edgePayload (optional)
```

Notes:

- `edgePayload` is optional; in sim-world we generally need only existence and adjacency.
- If edge payload is required later (weights, metadata), it must have a versioned encoding.

### 9.7 Graph Traversal Implementation Strategy

We adopt `unify-storage`’s traversal algorithm approach:

- Use Satsuma algorithms over a RocksDB-backed `IGraph` adapter (outbound/inbound scans).

However, we implement a sim-world-specific adapter that:

- Uses **deterministic `EdgeTypeId`**.
- Uses the **mapping layer** for `vertexHandle` ⇄ `nodeId`.
- Returns vertices by resolving handles through `IDocumentStore`.

In other words: sim-world uses `unify-storage` as a **reference stack** and optionally as a library dependency,
but does not adopt non-deterministic or incomplete semantics.

### 9.8 `IGraphStore` Behavior Notes (Parity Requirements)

The RocksDB graph provider must match sim-world’s expected behaviors:

1. **Depth semantics**
   - `minDepth` and `maxDepth` are inclusive, and `minDepth` may be 1 for “neighbors”.
2. **Cycle handling**
   - Traversals must not loop infinitely; visited sets are required.
3. **Stability**
   - Traversal order is not required to match ArangoDB exactly, but must be deterministic given stable iteration order.
4. **Shortest path**
   - The current interface returns vertices; implementation may do BFS (unweighted) like current providers.

---

## 10. Events: RocksDB Provider Design

### 10.1 Event Store Requirements

From `SimWorld.Storage.IEventStore`:

- Append events with hash chaining (implementation computes hashes)
- Query events by:
  - worldId
  - tick range
  - optional domainLayer/entityType/entityId filters
- Retrieve latest event (optionally per domainLayer)
- Verify chain integrity (per domainLayer or all)
- Provide chain heads (latest hashes)
- Provide domain heads at a canonical tick
- Compute world hash (Merkle-style root over domain heads)
- Create genesis event (enforce uniqueness)

### 10.2 Key Principles for Event Store on RocksDB

1. **Append-only semantics**
   - Events are immutable once written.
2. **Deterministic ordering**
   - Ordering is primarily `(tick asc, recordedAt asc)` as contract states.
   - In RocksDB we need a stable “sequence” key to preserve order for events at the same tick.
3. **Efficient prefix scans**
   - RocksDB excels at ordered scans when keys are designed for prefix ranges.
4. **Atomic append**
   - Append must write:
     - event record
     - per-domain chain head update
     - any needed secondary index entries
       in a single atomic write batch.

### 10.3 Event Key Schema (per-world DB)

Per world database (directory): `data/worlds/{worldId}/events/`

Keys (suggested):

```
# Canonical event record
E:{domainLayer}:{tick}:{seq}           -> EventRecord (MessagePack or JSON)

# Optional secondary indexes (for filtered queries)
X:entity:{entityType}:{entityId}:{tick}:{seq} -> pointer to E-key (or duplicate minimal record)
X:type:{eventType}:{tick}:{seq}              -> pointer

# Chain heads
H:{domainLayer}                        -> latest EventHead (tick, seq, eventId, hash)

# Genesis marker
G:genesis                              -> eventId (or E-key)

# World hash cache (optional, can be computed on demand)
W:hash                                 -> lastComputedWorldHash (and input heads snapshot)
```

Where:

- `tick` is encoded as fixed-width decimal or big-endian binary so ordering matches numeric order.
- `seq` is a monotonically increasing integer per `(domainLayer, tick)` or per `domainLayer`.

Encoding choice:

- For lexicographic ordering, prefer **big-endian binary** encoding for numeric components.
- If using string keys for readability, use fixed-width (e.g., `tick` padded to 20 digits).

This RFC recommends:

- **Binary encoding for numeric components** in keys (performance + correctness),
  but allows an initial string-key implementation for simplicity if it is proven correct and deterministic.

### 10.4 Event Record Encoding

Event records contain:

- worldId
- eventId
- eventType / domainLayer / entityType / entityId
- tick
- recordedAt
- payload (JsonDocument)
- previous hash + hash
- causal metadata (causalEventId, causalChainId)

Encoding requirements:

1. **Versioned format**
   - Add a `schemaVersion` to the record for migrations (RFC-011).
2. **Deterministic hashing input**
   - Hash computation must use a canonical serialization of the event fields.
3. **Payload canonicalization**
   - `JsonDocument` must be serialized deterministically for hashing (property order, whitespace).
   - If payload is already “schema-first” (RFC-021), a canonical JSON writer can be standardized.

### 10.5 Query Strategy

To implement `GetEventsAsync(...)`:

1. Determine the scan range:
   - If `domainLayer` is specified, scan only `E:{domainLayer}:...`
   - Else scan all `E:*` and merge (or maintain a world-level index, see below)
2. Apply `fromTick`/`toTick` bounds:
   - Efficient when tick is part of the key
3. Apply entity filters:
   - If entity filters are common, use secondary index `X:entity:...`
   - Otherwise, filter in-memory after scan (acceptable for dev scale)

This RFC recommends:

- Start with **domain-layer primary index + in-memory filtering**
- Add secondary indexes only when real workload demands it.

### 10.6 Chain Verification

`VerifyChainAsync(worldId, domainLayer?)` can be implemented by:

1. Scan events for the chain(s) in order.
2. Recompute hash chain:
   - Verify that each event’s `PreviousHash` matches the prior event’s `Hash`
   - Verify that `Hash` matches recomputed hash of canonical serialized event
3. If verifying all domain layers:
   - Repeat per domain prefix

This operation is O(n) in event count and is expected to be used for:

- Integration tests
- Diagnostics
- Occasional integrity validation, not per-request.

### 10.7 World Hash Computation

`ComputeWorldHashAsync(worldId)`:

1. Load all `H:{domainLayer}` entries.
2. Sort by domainLayer.
3. Combine into a deterministic Merkle-style root.

Store results optionally:

- Cache in `W:hash` with the heads snapshot used to compute it.

---

## 11. Documents: Provider Alignment and Relationship to unify-storage

### 11.1 Near-Term Decision

Keep **sim-world’s existing LiteDB document store** as the default embedded document provider.

Reasons:

- It already matches sim-world’s `QueryOptions` semantics (`Offset` + multi-sort).
- It already supports `CountAsync` with `ISpecification<T>`.
- It already exists and is integrated.

### 11.2 Medium-Term Alignment

Two alignment tracks are possible:

#### Track A: Bring unify-storage `IDocumentStore` up to sim-world semantics

- Add `CountAsync(..., ISpecification<T> ...)`
- Upgrade `QueryOptions` to support:
  - offset/skip (choose one name, keep compat aliases)
  - multi-sort

Then sim-world can eventually swap to `UnifyStorage.Runtime.LiteDb` directly.

#### Track B: Simplify sim-world `IDocumentStore` toward unify-storage semantics

- Deprecate multi-sort if unused
- Replace `Offset` with `Skip`
- Keep a thin compatibility layer in sim-world

This RFC does not decide between Track A and Track B, but it requires that sim-world remain provider-agnostic and deterministic.

---

## 12. Project Structure and Naming (RFC-022 Compatibility)

### 12.1 Recommended New Plugin(s)

Prefer a single provider plugin that can register all embedded components:

```
project/plugins/SimWorld.Storage.Provider.RocksDb/
  SimWorld.Storage.Provider.RocksDb.csproj
  Graph/
    RocksDbGraphStore.cs
    RocksDbGraphIdMapper.cs
    RocksDbGraphTraversal.cs
  Events/
    RocksDbEventStore.cs
    EventKeySchema.cs
  Infrastructure/
    RocksDbOptions.cs
    ServiceCollectionExtensions.cs
```

If splitting is preferred (mirroring current layout):

- `SimWorld.Storage.Graphs.RocksDb`
- `SimWorld.Storage.Events.RocksDb`

### 12.2 Dependency Direction

To preserve the domain-sliced architecture:

- Contracts should not depend on provider packages.
- Providers may depend on:
  - `SimWorld.Abstractions`
  - `SimWorld.Storage` (for `IEventStore` contract)
  - `unify-storage` packages (optional)
  - RocksDB binding (modern-rocksdb) or LMDB binding if chosen

---

## 13. Host Wiring (Config-first)

### 13.1 Configuration Shape

Extend (or confirm) configuration under:

```json
{
  "SimWorld": {
    "Storage": {
      "Profile": "Embedded",
      "Documents": {
        "Provider": "LiteDB",
        "Path": "data/worlds/{worldId}/documents.litedb"
      },
      "Graphs": {
        "Provider": "RocksDb",
        "Path": "data/worlds/{worldId}/graphs"
      },
      "Events": {
        "Provider": "RocksDb",
        "Path": "data/worlds/{worldId}/events"
      }
    }
  }
}
```

Notes:

- `Path` supports `{worldId}` substitution.
- Providers may accept additional options (cache sizes, write-ahead-log settings).

### 13.2 Provider Selection Rules

1. If `Profile` is specified, it supplies defaults.
2. Explicit provider selections override profile defaults.
3. Hosts must fail fast with a clear error if a provider is requested but not registered.

---

## 14. Migration Plan (Incremental)

This RFC proposes an incremental migration aligned with `docs/architecture/RFC-025-IMPLEMENTATION-PLAN.md`.

### Phase 0: Determinism fixes in shared libraries (blocking)

Before persisting real data, ensure:

1. No persisted keys use `.NET string.GetHashCode()`.
2. Graph edge type identifiers are derived from a stable function.
3. Vertex ID parsing does not assume numeric strings unless the mapping layer enforces it.

Deliverable:

- A shared deterministic hashing utility (either in sim-world provider or upstream in unify-storage).

### Phase 1: Provide a real `IKeyValueStore` backend (blocking for RocksDB)

Options:

1. Implement `UnifyStorage.Runtime.ModernRocksDb`:
   - Wrap `modern-rocksdb` into `IKeyValueStore`
2. Implement the KV wrapper inside sim-world:
   - Keep the interface local to sim-world provider

Recommendation:

- Prefer implementing it in `unify-storage` so other plate-projects can reuse it.

### Phase 2: Add RocksDB graph provider behind configuration

1. Add `SimWorld.Storage.Provider.RocksDb` plugin.
2. Implement `IGraphStore` using the edge schema + mapping layer + traversal algorithms.
3. Provide a small contract test suite that runs against:
   - InMemory provider
   - Arango provider (when available)
   - RocksDB provider

### Phase 3: Migrate one high-value graph consumer

Start with a traversal-heavy area (likely etymology or region adjacency).

Success criteria:

- Functional parity in returned results
- Better local dev experience (no Docker)
- Measurable traversal speed improvement for representative workloads

### Phase 4: Implement RocksDB event store (embedded)

1. Implement `IEventStore` in RocksDB.
2. Run existing event-sourcing tests (RFC-002 invariants) against both:
   - Arango event store
   - RocksDB event store
3. Add a migration tool if needed to import/export event logs.

### Phase 5: Deprecate ArangoDB for local workflows

1. Make `Embedded` profile the default for local hosts.
2. Keep `LegacyArango` and `Hybrid` profiles supported.

### Phase 6: Optional removal of ArangoDB providers

Once parity and migration confidence is high:

- Remove Arango-specific storage providers and generator code as per the “Arango Removal Strategy” planning docs.

---

## 15. Testing Strategy

### 15.1 Contract Tests (Provider Parity)

Add a test suite that runs the same semantic expectations across providers:

- `IDocumentStore` parity tests
- `IGraphStore` parity tests
- `IEventStore` invariants (hash chain, ordering, genesis uniqueness)

Providers under test:

- InMemory (baseline)
- LiteDB documents
- RocksDB graphs/events
- ArangoDB (optional, only when infra is available)

### 15.2 Determinism Tests (Critical)

Include tests that verify:

1. Edge type id is stable across processes (no `GetHashCode`).
2. Key encoding preserves ordering for tick/sequence.
3. Event hash chain is stable across runs.

---

## 16. Operational Concerns

### 16.1 Data Layout

Recommended on-disk layout (per world):

```
data/
  worlds/
    {worldId}/
      documents.litedb
      graphs/   # RocksDB directory
      events/   # RocksDB directory
```

### 16.2 Backup and Restore

RocksDB providers should support:

- Checkpoints / backup APIs when available in the chosen binding
- At minimum: safe copy while DB is closed (dev workflows)

### 16.3 Corruption and Repair

Provide operational guidance:

- How to detect corruption
- How to recreate indexes (graphs) from documents/events when possible

---

## 17. Risks and Mitigations

1. **Persisted key instability**
   - Mitigation: ban `GetHashCode` usage for persisted ids; enforce via tests.
2. **Graph/provider semantics drift**
   - Mitigation: contract tests and explicit parity expectations.
3. **Event store complexity**
   - Mitigation: incremental rollout (Hybrid profile) and heavy invariant tests.
4. **Cross-project dependency fragility**
   - Mitigation: isolate shared dependencies behind provider plugins; avoid leaking namespaces into contracts.
5. **Performance regressions**
   - Mitigation: start with correctness; add benchmarks later.

---

## 18. Alternatives Considered

### 18.1 “Just keep ArangoDB”

Rejected because:

- It blocks local dev convenience.
- It increases operational burden for small, iterative workflows.

### 18.2 Use LiteDB for graphs too

Rejected because:

- LiteDB is a document DB; graph traversal requires non-trivial adjacency indexing and traversal algorithms.
- RocksDB (KV) is a more natural fit for adjacency indexes.

### 18.3 Use LMDB (Lightning.NET) for graphs/events

Possible alternative.

Pros:

- Excellent embedded performance characteristics.

Cons:

- Different operational tradeoffs and binding availability.
- Would require a separate runtime implementation.

This RFC is compatible with LMDB as long as the provider implements the same contracts and determinism constraints.

---

## 19. Open Questions

1. Should `IEventStore` move under `SimWorld.Abstractions.Storage` namespace for consistency?
2. Should sim-world standardize on `Skip` vs `Offset` naming in `QueryOptions`?
3. How many secondary indexes does the event store need in practice?
4. Should graphs be per-world DB directories (default) or keyspace-prefixed within a shared DB?
5. Do we want Model B (graph as vertex store) for etymology specifically?

---

## 20. Decision Record (Current)

1. Adopt an `Embedded` profile defaulting to LiteDB documents + RocksDB graphs/events.
2. Graph provider uses **edge-only model** by default (vertex materialization via document store).
3. Persisted identifiers must be deterministic; no `.NET GetHashCode()` in key material.
4. Implement incrementally behind configuration, with provider contract tests.

---

## 21. Implementation Progress (Updated 2025-12-18)

### Completed Phases

#### Phase 0: Determinism Fixes ✅

- `StableHash` utility with FNV-1a 32-bit for edge type IDs
- Big-endian encoding for numeric key components
- No `.NET GetHashCode()` in persisted key material

#### Phase 1: IKeyValueStore Backend ✅

- `IKeyValueStore` interface with iterator, batch write support
- `InMemoryKeyValueStore` for testing (semantically correct LMDB stand-in)
- `LmdbKeyValueStore` (future real LMDB binding)

#### Phase 2: LMDB Graph Provider ✅

- `LmdbGraphStore` implementing `IGraphStore`
- `GraphIdMapper` for vertex handle ⇄ node ID mapping
- `GraphKeySchema` for outbound/inbound edge key encoding
- Contract tests: `GraphStoreContractTests`, `LmdbGraphStoreContractTests`

#### Phase 3: First Graph Consumer Migration ✅

- `GraphBackedEtymologyService` using `IGraphStore` + `IDocumentStore`
- Provider-agnostic implementation for etymology chains and cognates
- `EtymologyServiceContractTests` for behavioral parity testing
- DI extension: `AddGraphBackedEtymologyService()`

#### Phase 4: LMDB Event Store ✅

- `LmdbEventStore` implementing `IEventStore`
- Merkle-tree world hash computation (parity with InMemory/ArangoDB)
- Genesis uniqueness enforcement with atomic batch writes
- Tick monotonicity per domain layer
- Hash chain verification
- Comprehensive parity tests: `LmdbEventStoreTests`

#### Phase 5: Storage Profile Configuration ✅

- `StorageProfileOptions` configuration class with profile defaults
- `StorageProfiles` constants: Embedded, LegacyArango, Hybrid, InMemory
- `StorageProviders` constants: LiteDB, RocksDb, ArangoDB, InMemory
- Extension methods:
  - `AddSimWorldStorage(IConfiguration)` - config-driven registration
  - `AddEmbeddedStorageProfile()` - convenience for local dev
  - `AddInMemoryStorageProfile()` - convenience for testing
- Factory interfaces for per-world store creation:
  - `IDocumentStoreFactory`
  - `IGraphStoreFactory`
  - `IEventStoreFactory`
- `StorageProfileTests` verifying profile selection and factory registration

### Pending

#### Phase 6: Optional ArangoDB Removal

- Once embedded parity is proven
- Keep ArangoDB for production scenarios initially
