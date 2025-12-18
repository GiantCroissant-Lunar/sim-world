# RFC-025 Implementation & Adjustment Plan (Storage)

_Date: 2025-12-17_

_Status: Living plan_
_Audience: anyone touching storage code_

This document is intentionally verbose.
It is meant to be a “compass” for storage-related refactors.

### How to use this plan

- If you want direction: read `## 2. Goals (Direction)` and `## 5. Phased Roadmap`.
- If you want next actions: read `## 6. “Next Work” TODO List (Concrete)` and `## 18. Work Item Backlog`.
- If you want to implement a provider: read `## 9. Contracts (Interfaces + Semantics)` and `## 10. Provider Implementation Notes`.
- If you want to wire a host: read `## 11. Host Wiring (Config-first)` and Appendix A.
- If you want to test changes: read `## 13. Testing Strategy` and Appendix F.

### Table of contents (expanded)

- 1. Scope
- 2. Goals (Direction)
- 3. Non-goals (For Now)
- 4. Target Architecture (North Star)
- 5. Phased Roadmap
- 6. “Next Work” TODO List (Concrete)
- 7. Open Questions / Risks
- 8. Architecture Diagrams
- 9. Contracts (Interfaces + Semantics)
- 10. Provider Implementation Notes
- 11. Host Wiring (Config-first)
- 12. Migration Plan
- 13. Testing Strategy
- 14. Observability
- 15. Security & Safety
- 16. Operations
- 17. Decision Records
- 18. Work Item Backlog
- Appendix A. Configuration Examples
- Appendix B. Provider Capability Matrix
- Appendix C. Query Translation Subset
- Appendix D. Specification Patterns
- Appendix E. Graph Modeling Guidance
- Appendix F. Integration Test Harness (Opt-in)
- Appendix G. Performance Guardrails
- Appendix H. Glossary

This document is the **implementation roadmap** for the storage adjustments described in:

- `docs/rfcs/025-provider-agnostic-storage-abstraction.md`

It exists so future changes are clearly “going somewhere” (and not just opportunistic edits).

---

## 1. Scope

This plan covers **provider-agnostic storage** and its provider implementations:

- **Documents**: materialized read models (`IDocumentStore`)
- **Graphs**: relationship traversal (`IGraphStore`)
- **Events**: append-only hash-chained log (`IEventStore`)
- **Snapshots / Time-series**: explicitly out-of-scope for initial refactors, but included as “next surfaces” once docs/graphs/events are stable

---

## 2. Goals (Direction)

1. **Provider-agnostic contracts**
   - No AQL/BSON/SQL concepts in `SimWorld.Abstractions.Storage` public interfaces.
2. **Type-safe queries**
   - Tier 1: `Expression<Func<T, bool>>`
   - Tier 2: `ISpecification<T>`
   - Tier 3: provider-specific “escape hatch” (`IProviderQuerySupport`)
3. **Provider-native performance**
   - Providers should use native query engines whenever possible (LiteDB BsonExpression, Arango AQL, etc.)
4. **Parity + predictability**
   - InMemory provider should match semantics closely enough for unit tests and local workflows.
5. **Host-friendly wiring**
   - Apps/hosts should be able to select providers via config (local dev vs production).

---

## 3. Non-goals (For Now)

- Rewriting every repository/service to use storage abstractions in one sweep.
- Solving all performance concerns (indexing, sharding, batching) before correctness/parity is established.
- Replacing event sourcing patterns (RFC-002) or materialization architecture (RFC-009).

---

## 4. Target Architecture (North Star)

### 4.1 Contracts (stable surface)

`project/contracts/SimWorld.Abstractions/Storage/*`

- `IDocumentStore` + query tiers (predicate/spec/spec escape hatch)
- `IGraphStore`
- `IEventStore` (already a dedicated abstraction)
- Shared query helper types (`QueryOptions`, compilers, specifications)

### 4.2 Providers (plugins)

`project/plugins/SimWorld.Storage.*`

- **InMemory**: correctness-first, unit-test friendly
- **LiteDB**: local embedded persistence (dev + small worlds)
- **ArangoDB**:
  - Events: authoritative append-only store
  - Graphs: authoritative relationship traversal
  - Documents: optional (either implement `IDocumentStore` or keep “repository-style” until migrated)

### 4.3 Wiring (hosts)

`project/hosts/*`

- Provider selection should be configuration-driven (and overridable via CLI/env vars).
- Defaults should favor “local dev works out of the box”.

---

## 5. Phased Roadmap

### Phase 1 — Lock the contracts (API shape)

Outcome: the storage interfaces stop “leaking” provider concepts and become stable integration points.

Checklist:

- Ensure `IDocumentStore` supports predicate/spec/options and is usable by readers/services.
- Keep an explicit escape hatch (`IProviderQuerySupport`) for provider-native queries.
- Keep query compilation provider-owned (`IQueryCompiler`).

### Phase 2 — Local provider parity (InMemory + LiteDB)

Outcome: local development and unit tests can run without ArangoDB.

Checklist:

- InMemory `IDocumentStore` (predicate + spec + options).
- InMemory `IGraphStore` (traversals + shortest path + edges).
- LiteDB `IDocumentStore` translates expressions/specs to native queries where possible (fallback allowed, but visible).

### Phase 3 — Arango graph completeness (relationship layer)

Outcome: graph traversals used by higher-level systems have a real backend.

Checklist:

- Arango `IGraphStore` supports traverse outbound/inbound/any, neighbors, shortest path, create/delete edges.
- Add optional integration tests behind an env flag (to avoid mandatory infra for every dev).

### Phase 4 — Host wiring (provider selection)

Outcome: hosts can select storage providers consistently.

Checklist:

- Provide a single “composition root” per host (or shared helper) that wires:
  - `IEventStore`
  - `IDocumentStore`
  - `IGraphStore`
- Add configuration schema + examples (e.g., `SimWorld:Storage:{Documents|Graphs|Events}:Provider = LiteDB|InMemory|ArangoDB`).

### Phase 5 — Arango documents decision (finalize read model storage)

Outcome: clarify the long-term direction for materialized documents.

Decision to make:

- **Option A**: implement an ArangoDB `IDocumentStore` provider (preferred if Arango is the intended “production” read model store).
- **Option B**: keep Arango “repository-style” documents, and only use `IDocumentStore` for embedded/local providers.

Whichever is chosen:

- Define a migration story for existing repository consumers (readers/services).

### Phase 6 — Hardening (tests, limits, perf)

Outcome: storage becomes robust under real-world loads.

Checklist:

- Add integration tests for Arango providers (opt-in).
- Add basic performance tests/benchmarks (optional) to catch accidental O(N) regressions in providers.
- Improve cancellation behavior and concurrency guarantees (documented).

---

## 6. “Next Work” TODO List (Concrete)

### 6.1 Provider selection wiring

- Add config-driven registration helpers for hosts (start with `SimWorld.Console.Cli` and/or `SimWorld.Api`).
- Add a small “how to wire providers” doc page for humans.

### 6.2 Arango `IDocumentStore` (if Option A)

- Define mapping rules:
  - How collection name maps to Arango collection.
  - How `id` maps (`_key` vs `_id`).
  - Enum serialization consistency (strings).
- Implement query translation for a safe subset of expressions.
- Keep a provider-query escape hatch for “real AQL”.

### 6.3 Integration tests (opt-in)

- Add `SIMWORLD_ENABLE_ARANGO_TESTS=1` gated tests for graph + documents (if implemented).

---

## 7. Open Questions / Risks

- **Contract duplication**: some domains have duplicated contracts across projects (e.g., primordial types). This should be resolved as part of broader RFC-022 alignment, but it can block storage provider composition if left unresolved.
- **Query translation scope**: expression → native query translators should start small; widen only with tests.
- **Index strategy**: provider-native indexing is critical for real worlds, but should follow once query semantics are stable.

---

## 8. Architecture Diagrams

These diagrams are meant to help reviewers answer:

- Does this change preserve the intended boundaries?
- Are we putting “provider-specific stuff” behind the right abstractions?

### 8.1 Write plane vs read plane

```mermaid
flowchart LR
  subgraph WritePlane[Write Plane (Authoritative)]
    ES[IEventStore]
  end

  subgraph Projection[Materialization / Projection]
    PR[Projector / Reconstructor]
    CK[Checkpoint / Snapshot Policy]
  end

  subgraph ReadPlane[Read Plane (Derived)]
    DS[IDocumentStore]
    GS[IGraphStore]
    SS[ISnapshotStore]
  end

  Domain[Domain Services / ECS] -->|Append events| ES
  ES -->|Replay events| PR
  PR -->|Upsert docs| DS
  PR -->|Create edges| GS
  PR -->|Write snapshots| SS
  CK -.controls.-> PR
```

Key idea:

- The write plane is the single source of truth (events).
- The read plane is derived and rebuildable (docs/graphs/snapshots).

### 8.2 Query tiers (the “why” behind RFC-025)

```text
Tier 1: Predicate expressions
  - Expression<Func<T, bool>>
  - type-safe
  - good for simple filters

Tier 2: Specifications
  - ISpecification<T>
  - domain-named and composable
  - can compile to provider-native queries

Tier 3: Provider-specific queries (escape hatch)
  - IProviderQuerySupport.QueryWithProviderAsync
  - AQL / BsonExpression / SQL / etc
  - used sparingly
```

### 8.3 Abstraction boundary (contracts vs providers)

```mermaid
flowchart TB
  subgraph Contracts[Contracts (SimWorld.Abstractions.Storage)]
    IDoc[IDocumentStore]
    IGraph[IGraphStore]
    IEvent[IEventStore]
    ISpec[ISpecification]
    IComp[IQueryCompiler]
    IProv[IProviderQuerySupport]
  end

  subgraph Providers[Providers (plugins/SimWorld.Storage.*)]
    Mem[InMemory]
    Lite[LiteDB]
    Ara[ArangoDB]
  end

  IDoc --> Mem
  IDoc --> Lite
  IDoc -.optional.-> Ara

  IGraph --> Mem
  IGraph --> Ara

  IEvent --> Mem
  IEvent --> Ara

  ISpec --> IComp
  IProv --> IDoc
```

### 8.4 Projection sequence (event → materialized doc + edge)

```mermaid
sequenceDiagram
  participant S as DomainService
  participant ES as IEventStore
  participant P as Projector
  participant DS as IDocumentStore
  participant GS as IGraphStore

  S->>ES: AppendAsync(worldId, eventType, payload, tick)
  Note over ES: Event is hash-chained
  P->>ES: GetEventsAsync(worldId, fromTick, toTick)
  ES-->>P: events[]
  P->>DS: UpsertAsync(collection, id, document)
  P->>GS: CreateEdgeAsync(edgeCollection, fromVertex, toVertex, edgeData?)
```

### 8.5 Reader query sequence (predicate/spec + options)

```mermaid
sequenceDiagram
  participant R as Reader
  participant DS as IDocumentStore
  participant P as Provider

  R->>DS: QueryAsync(collection, predicate/spec, options)
  DS->>P: Translate predicate/spec (optional)
  alt translation supported
    P-->>DS: providerQuery
    DS->>P: Execute native query
  else not supported
    Note over DS: Local providers may fallback\n(should be bounded)
    DS->>P: Scan + filter in-memory
  end
  DS-->>R: IAsyncEnumerable<T>
```

### 8.6 Graph identifier shape

Graph vertices are referenced by `"collection/id"`.

```text
vertexId := collectionName "/" documentId

Examples:
  regions/region_001
  species/species_123
  languages/lang_42
```

Rules:

- Graph store methods accept vertex IDs, not raw document IDs.
- Document store methods accept document IDs, not vertex IDs.

---

## 9. Contracts (Interfaces + Semantics)

This section is the “semantic spec” for storage contracts.
Method signatures alone are not enough.

When a provider cannot match a semantic requirement, it must:

- document the deviation, and
- add tests that capture the intended behavior.

### 9.1 Cross-cutting rules

#### 9.1.1 Cancellation

All methods accept a `CancellationToken` or support cancellation via enumeration.

Rules:

- Providers must call `ct.ThrowIfCancellationRequested()`:
  - before starting significant work, and
  - while enumerating results for `IAsyncEnumerable`.
- Providers should avoid “fake async”:
  - don’t wrap sync work in `Task.FromResult` when it can be async,
  - but for embedded providers (LiteDB) some sync wrappers may be acceptable (document it).

#### 9.1.2 Exceptions and argument validation

Rules:

- Throw `ArgumentNullException` for null required parameters.
- Throw `ArgumentException` for invalid formats (e.g., malformed vertex ids).
- Return empty enumerables / false / null for “not found” results:
  - `GetAsync` returns null when missing.
  - `DeleteAsync` returns false when missing.

#### 9.1.3 Ordering guarantees

Rules:

- `IDocumentStore.QueryAsync` has no ordering guarantee unless `QueryOptions.SortBy` is provided.
- `IEventStore.GetEventsAsync` must be ordered:
  - by tick ascending,
  - then recorded timestamp ascending (per interface doc).
- `IGraphStore.Traverse*` has no ordering guarantee unless specified (not currently specified).

If ordering is important:

- require `QueryOptions.SortBy`,
- or specify ordering behavior in a future extension.

#### 9.1.4 Serialization consistency

Key consistency rule:

- Enums should be stored as strings (not integers) across providers.

Rationale:

- enum integer values can change over time,
- string values are more stable across schema evolution,
- LiteDB and Arango can both support string enum storage.

### 9.2 `IDocumentStore` semantics

Reference: `project/contracts/SimWorld.Abstractions/Storage/IDocumentStore.cs`.

#### 9.2.1 `GetAsync<T>(collection, id)`

Normative behavior:

- return the document instance if found,
- return `null` if not found.

Non-normative suggestions:

- Providers may keep a per-collection cache (future).

#### 9.2.2 `UpsertAsync<T>(collection, id, document)`

Normative behavior:

- if a document with `id` exists, replace it with the new value,
- otherwise insert a new document with `id`.

Notes:

- “merge semantics” are not part of the contract.
- Callers should upsert full documents, not partial patches.

#### 9.2.3 `DeleteAsync(collection, id)`

Normative behavior:

- return true if a document was deleted,
- return false if the document did not exist.

#### 9.2.4 `ExistsAsync(collection, id)`

Normative behavior:

- return true if a document with id exists,
- return false otherwise.

Providers may implement `ExistsAsync` more efficiently than `GetAsync`.

#### 9.2.5 `BulkInsertAsync<T>(collection, documents)`

Normative behavior (recommended):

- insert each `KeyValuePair<string, T>` where key is the id.

Open question:

- Should BulkInsert fail on duplicates or overwrite?

Guidance:

- For now, allow “overwrite” semantics (equivalent to repeated upserts),
  unless a provider documents otherwise.

#### 9.2.6 `QueryAsync<T>(collection, predicate, options)`

Normative behavior:

- if predicate is null: return all docs,
- apply predicate filter,
- apply `QueryOptions` sorting and pagination.

Providers should treat `predicate` as a pure filter.
Providers must not mutate documents as part of filtering.

Translation behavior:

- Provider attempts to translate `predicate` to a native query.
- If translation succeeds:
  - provider uses native query engine.
- If translation fails:
  - local providers may fallback to in-memory evaluation,
  - production providers should either:
    - throw a clear “not supported” exception, or
    - require the caller to use Tier 3 provider query escape hatch.

Bounding guidance for fallback:

- Provide a max-scan limit (`MaxDocumentsToScan`) in provider options (future).
- If the result set is larger than limit:
  - throw with guidance to use provider query escape hatch,
  - or require pagination to be specified.

#### 9.2.7 `QueryAsync<T>(collection, specification, options)`

Normative behavior:

- provider attempts to compile specification via `specification.ToProviderQuery(compiler)`.
- if compilation succeeds: execute native query.
- else: evaluate `specification.IsSatisfiedBy` in-memory (local providers) or fail fast (production providers).

Specification composition semantics:

- `specA & specB` means logical AND.
- `specA | specB` means logical OR.
- `!specA` means logical NOT.

Providers should not assume specifications are always compilable.

#### 9.2.8 `CountAsync<T>(collection, predicate/spec)`

Normative behavior:

- count of documents matching the filter.

Provider guidance:

- When native count exists, use it.
- If fallback:
  - avoid fully materializing documents if possible.

### 9.3 Query options semantics (`QueryOptions`)

Reference: `project/contracts/SimWorld.Abstractions/Storage/QueryOptions.cs`.

Sorting:

- Sort expressions should be applied in order.
- Each sort expression includes:
  - a property path (string),
  - direction (ascending/descending).

Pagination:

- Offset is applied after sorting.
- Limit is applied after offset.

Edge cases:

- Negative offset/limit should throw.
- Null options means no pagination.

### 9.4 Specifications (`ISpecification<T>` and `Specification<T>`)

Reference:

- `project/contracts/SimWorld.Abstractions/Storage/ISpecification.cs`
- `project/contracts/SimWorld.Abstractions/Storage/Specification.cs`

Rules:

- `IsSatisfiedBy` must be deterministic and side-effect-free.
- Specifications should be small and domain-named.
- `ToProviderQuery` may return:
  - provider query object,
  - or null if compilation is not supported.

Guidance:

- Specifications should prefer compiling by delegating to `compiler.CompileExpression`.
- Specifications should not embed raw AQL/BSON unless explicitly “provider-specific spec”.

### 9.5 Provider query support (`IProviderQuerySupport`)

Reference: `project/contracts/SimWorld.Abstractions/Storage/IProviderQuerySupport.cs`.

Rules:

- `ProviderId` must be stable (e.g., `LiteDB`, `ArangoDB`, `InMemory`).
- `QueryWithProviderAsync` must:
  - validate the provider query object type,
  - throw `ArgumentException` when unsupported.

Guidance:

- Callers should check `ProviderId` before casting to provider-specific behavior.
- Provider query results should still respect `QueryOptions` when feasible.

### 9.6 Graph store semantics (`IGraphStore`)

Reference: `project/contracts/SimWorld.Abstractions/Storage/IGraphStore.cs`.

#### 9.6.1 Depth semantics

- `minDepth` is inclusive.
- `maxDepth` is inclusive.
- `minDepth=1,maxDepth=1` means immediate neighbors.

Providers must validate:

- `minDepth >= 0`,
- `maxDepth >= minDepth`.

#### 9.6.2 Cycle safety

Traversals must avoid infinite loops.
Recommended algorithm:

- BFS with a visited set keyed by vertex id.

#### 9.6.3 Dedupe semantics

Within a single traversal call:

- providers should not emit the same vertex more than once.

#### 9.6.4 Shortest path semantics

Return:

- ordered vertices including endpoints, if a path exists,
- empty list if no path exists.

GraphDirection:

- Outbound: follow edges from `_from` to `_to`.
- Inbound: reverse.
- Any: treat edges as undirected.

Performance guidance:

- Production providers should bound BFS (max visited vertices).

#### 9.6.5 Edge creation and deletion

CreateEdge:

- should be idempotent for the same from/to pair.
- may overwrite edge data if present.

DeleteEdge:

- returns true only when an edge existed and was deleted.

### 9.7 Event store semantics (`IEventStore`)

Reference: `project/contracts/SimWorld.Abstractions/Storage/IEventStore.cs`.

#### 9.7.1 Append semantics

Append must:

- compute event hash,
- include previous hash,
- persist in append-only form.

Idempotency:

- the interface does not currently specify idempotency keys.
- if we need idempotency, we should add an explicit idempotency mechanism (future RFC).

Concurrency:

- appends must preserve chain order per world and domain layer.

#### 9.7.2 Query semantics

`GetEventsAsync` must return:

- ordered by tick, then recorded timestamp.

`GetLatestEventAsync` must return:

- the latest event for a world (and optionally per domain layer).

#### 9.7.3 Verification semantics

`VerifyChainAsync` must:

- validate that previous hashes match,
- validate computed hashes,
- return false on mismatch.

---

## 10. Provider Implementation Notes

This section describes “how to implement” each provider.
It is intentionally pragmatic and code-oriented.

### 10.1 InMemory provider (reference semantics)

Primary role:

- semantic baseline for unit tests,
- dev-mode provider with zero infrastructure.

Implementation guidance:

- prioritize correctness and determinism,
- keep algorithms simple and readable,
- avoid clever caching unless tests prove value.

#### 10.1.1 InMemory `IDocumentStore`

Recommended data structure:

- `ConcurrentDictionary<string, ConcurrentDictionary<string, object>>`
  - outer key: collection name
  - inner key: document id
  - value: boxed document instance

Behavior:

- `GetAsync<T>` returns the stored instance if it is of type `T`.
- `QueryAsync<T>` enumerates `OfType<T>()` from the collection values.
- Predicate is compiled with `predicate?.Compile()`.
- Specifications call `specification.IsSatisfiedBy` directly.

Sorting/pagination:

- apply `QueryOptions.SortBy` via reflection or compiled accessors.
- apply `Offset` then `Limit`.

Testing expectations:

- should be “obviously correct” more than “fast”.

#### 10.1.2 InMemory `IGraphStore`

Recommended data structure:

- per edge-collection adjacency maps:
  - outbound adjacency: `fromVertex -> (toVertex -> edgeData)`
  - inbound adjacency: `toVertex -> (fromVertex -> edgeData)`

Traversal algorithm:

- BFS with:
  - queue of `(vertexId, depth)`
  - visited set of vertexIds

Vertex resolution:

- split `vertexId` by `/` into `(collection, id)`
- resolve vertex document via injected `IDocumentStore.GetAsync<T>(collection, id)`

Notes:

- This makes InMemory graph store a “relationship layer” over a document store.
- It matches the conceptual contract: vertex ids are document ids + collection.

Shortest path algorithm:

- BFS from `fromVertex` until `toVertex` found.
- store predecessor map: `child -> parent`.

Safety:

- validate vertex ids,
- bound traversal depth (per inputs).

### 10.2 LiteDB provider (embedded persistence)

Primary role:

- persistence without infra,
- fast local dev loops,
- small-to-medium worlds.

Key decisions:

- store enums as strings (`EnumAsInteger = false`).
- support Tier 1 and Tier 2 query paths.
- allow fallback, but prefer native LiteDB queries whenever possible.

#### 10.2.1 Serialization & mapping

LiteDB uses `BsonMapper`.

Rules:

- enums stored as strings to align with Arango serialization.
- document id should be stable string `id` (not object ids unless explicitly chosen).

#### 10.2.2 Concurrency

LiteDB can be used with `Connection=shared`.

Current pattern (acceptable for now):

- a coarse lock around database operations.

Planned improvements:

- reduce lock scope,
- avoid copying full result sets when native query is available,
- avoid holding locks while enumerating results.

#### 10.2.3 Expression / specification compilation

LiteDB should attempt to compile predicates/specs to `BsonExpression`.

Expected translation subset (initial):

- `==`, `!=` for primitives/enums/strings
- comparisons for numeric types
- boolean property checks
- `&&`, `||`
- basic null checks

If compilation succeeds:

- use `col.Find(bsonExpr)` to get matching docs.

If compilation fails:

- fallback to in-memory evaluation:
  - `FindAll()`,
  - map to objects,
  - apply compiled predicate/spec,
  - then apply `QueryOptions`.

Bounding recommendation (future):

- add `LiteDbDocumentStoreOptions.MaxScanDocuments` defaulting to a safe value.
- require explicit opt-in when fallback would exceed that cap.

#### 10.2.4 Sorting and pagination

Current behavior may apply sorting/paging in-memory.

Planned improvements:

- translate sort expressions to LiteDB `Query` ordering where possible,
- push pagination (`Skip`, `Limit`) into LiteDB query pipeline.

#### 10.2.5 Indexes (LiteDB)

Index strategy should be documented per collection.

Recommended baseline:

- primary id index (automatic if `_id` is used),
- indexes on high-cardinality fields used by readers (e.g., worldId, status).

Open question:

- should the store auto-create indexes at startup,
- or should index creation be explicitly managed by migrations?

Recommendation:

- for dev: auto-create minimal indexes (safe and helpful),
- for production-like scenarios: make it explicit.

### 10.3 ArangoDB provider (production-grade)

Arango is intended to be:

- authoritative for events,
- authoritative for graphs,
- possibly authoritative for documents (decision pending).

#### 10.3.1 Shared Arango context configuration

Serialization rule:

- enums should be stored as strings.

Operational rules:

- validate that the database exists (or create it if configured to do so).
- credentials and endpoints must come from config, not hard-coded.

Known cleanup opportunity:

- avoid duplicated Arango context types across assemblies (future cleanup task).

### 10.4 Arango `IGraphStore` implementation guidance

Graph store uses AQL and bind variables.

Key patterns:

- traverse:
  - `FOR v IN min..max OUTBOUND @startVertex edgeCollection RETURN v`
- neighbors:
  - `FOR v IN 1..1 ANY @vertex edgeCollection RETURN v._id`
- edge insert:
  - `INSERT @edge INTO edgeCollection RETURN NEW`
- edge delete:
  - `FOR e IN edgeCollection FILTER e._from==@from AND e._to==@to REMOVE e IN edgeCollection`

Safety rules:

- validate collection names:
  - allow only letters, digits, `_`, `-`.
- always use bind variables for:
  - vertex ids,
  - edge docs,
  - filter values.

Shortest path:

- initial implementation may use BFS calling neighbor query repeatedly.
- production improvement option:
  - use Arango built-in shortest path AQL constructs.

Bounding rule:

- shortest path must have a max visited vertices cap.

### 10.5 Arango `IDocumentStore` decision (Option A vs Option B)

This is the biggest directional decision remaining.

#### 10.5.1 Option A: implement Arango `IDocumentStore`

When to choose:

- Arango is the intended production read-model store.

Mapping rules (proposed):

- `collection` maps to Arango collection name.
- `id` maps to Arango `_key`.
- Arango `_id` becomes `${collection}/${_key}` and is derived.

Upsert strategy (AQL sketch):

```aql
UPSERT { _key: @key }
INSERT MERGE(@doc, { _key: @key })
UPDATE MERGE(@doc, { _key: @key })
IN @@collection
RETURN NEW
```

Query strategy (initial subset):

- translate supported predicate/spec into `FILTER` clauses.
- support `SORT` from `QueryOptions.SortBy` when possible.
- support pagination via `LIMIT @offset, @limit`.

Escape hatch:

- support `IProviderQuerySupport` with raw AQL queries returning documents.

Constraints:

- do not attempt full LINQ translation.
- start with a safe subset and grow with tests.

#### 10.5.2 Option B: keep Arango “repository-style” documents

When to choose:

- documents are managed via generated repositories and AQL templates,
- `IDocumentStore` is primarily for embedded/local providers.

Implications:

- readers/services that use `IDocumentStore` in local mode might need a different path in production.
- this can create divergence between local and prod behavior.

Mitigations if Option B is chosen:

- define a small set of “production readers” that use repositories directly,
- keep unit tests on `IDocumentStore` for local correctness,
- document which systems depend on which storage surface.

Recommendation:

- Prefer Option A if the project wants a single abstraction for read models.
- Prefer Option B only if repository generation is the explicit long-term strategy.

---

## 11. Host Wiring (Config-first)

This section defines the expected wiring approach for hosts.

### 11.1 Wiring goals

- Selecting providers must be configuration-driven.
- Provider selection must be visible (logged).
- Defaults must make local dev work without extra setup.
- Each surface can choose a different provider:
  - events vs documents vs graphs are separate concerns.

### 11.2 Proposed configuration keys

Top-level:

- `SimWorld:Storage`

Per-surface provider selection:

- `SimWorld:Storage:Events:Provider`
- `SimWorld:Storage:Documents:Provider`
- `SimWorld:Storage:Graphs:Provider`

Provider-specific options:

- `SimWorld:Storage:Events:ArangoDB:*`
- `SimWorld:Storage:Documents:LiteDB:*`
- `SimWorld:Storage:Graphs:ArangoDB:*`

Provider ids (suggested canonical strings):

- `InMemory`
- `LiteDB`
- `ArangoDB`

### 11.3 Recommended DI entrypoint

Recommendation:

- Create a single host-facing extension method:
  - `services.AddSimWorldStorage(configuration)`

It should:

- bind options from config,
- register providers for each surface,
- validate config,
- log the selected providers.

Pseudo-code sketch:

```csharp
public static class SimWorldStorageHostingExtensions
{
    public static IServiceCollection AddSimWorldStorage(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var section = configuration.GetSection("SimWorld:Storage");
        var options = section.Get<SimWorldStorageOptions>() ?? new SimWorldStorageOptions();

        // Events
        switch (options.Events.Provider)
        {
            case "InMemory":
                services.AddInMemoryEventStore();
                break;
            case "ArangoDB":
                services.AddArangoDbEventStore(options.Events.ArangoDB);
                break;
            default:
                throw new InvalidOperationException($"Unknown Events provider '{options.Events.Provider}'.");
        }

        // Documents
        switch (options.Documents.Provider)
        {
            case "InMemory":
                services.AddInMemoryDocumentStore();
                break;
            case "LiteDB":
                services.AddLiteDbDocumentStore(o => o.ConnectionString = options.Documents.LiteDB.ConnectionString);
                break;
            case "ArangoDB":
                services.AddArangoDbDocumentStore(options.Documents.ArangoDB); // only if Option A chosen
                break;
            default:
                throw new InvalidOperationException($"Unknown Documents provider '{options.Documents.Provider}'.");
        }

        // Graphs
        switch (options.Graphs.Provider)
        {
            case "InMemory":
                services.AddInMemoryGraphStore();
                break;
            case "ArangoDB":
                services.AddArangoDbGraphStore(options.Graphs.ArangoDB);
                break;
            default:
                throw new InvalidOperationException($"Unknown Graphs provider '{options.Graphs.Provider}'.");
        }

        return services;
    }
}
```

Notes:

- The above shows the desired shape, not necessarily existing code.
- The `Add*` methods already exist for:
  - InMemory doc store and graph store,
  - LiteDB doc store,
  - Arango graph store,
  - event store providers (existing plugin).

### 11.4 Recommended default wiring

If a host provides no config, use defaults that “just work”:

- Events:
  - `InMemory` (unless the host’s purpose requires persistence)
- Documents:
  - `LiteDB` with a default file path
- Graphs:
  - `InMemory`

Rationale:

- local dev should not require ArangoDB to get started,
- LiteDB provides persistence for materialized state even when events are in-memory,
- graph queries can be tested locally using in-memory edges.

### 11.5 Validation rules

At startup:

- provider id must be known (case-insensitive match allowed),
- required provider options must be present:
  - Arango requires URL + database + credentials (or configured auth method),
  - LiteDB requires a connection string or default file path.

Validation should fail fast:

- throw an exception at startup for invalid configs,
- do not silently choose a different provider.

### 11.6 Startup diagnostics

Hosts should log:

- selected provider per surface,
- key options (sanitized):
  - Arango URL, database name,
  - LiteDB file name/path.

Hosts should not log:

- passwords,
- full connection strings with credentials.

---

## 12. Migration Plan

This plan is meant to be executed incrementally.
The migration strategy is designed to keep:

- builds green,
- tests passing,
- and behavior stable for existing worlds.

### 12.1 Migration principles

- Prefer additive work over destructive refactors.
- Do one surface at a time (docs first, graphs second, etc.).
- Ship small steps that can be reviewed and tested.
- Preserve the ability to run without ArangoDB in local dev.

### 12.2 Suggested migration order

1. Contracts and semantics (Phase 1).
2. Local providers parity (Phase 2).
3. Graph store implementation (Phase 3).
4. Host wiring (Phase 4).
5. Arango document store decision and implementation (Phase 5).
6. Hardening and integration tests (Phase 6).

### 12.3 Migration steps (concrete)

#### Step 0: Inventory existing storage call sites

- Find uses of:
  - old string-filter document queries,
  - direct provider queries,
  - repositories that should eventually be backed by `IDocumentStore`.

Output:

- a list of call sites grouped by domain (regions, settlements, language, etc.),
- plus the query patterns they need (e.g., “Status in {Active,Rebuilding}”).

#### Step 1: Convert “obvious” filters to predicates

Pattern:

- before: `QueryAsync(collection, "doc.Status == 'Active'")`
- after: `QueryAsync(collection, x => x.Status == Status.Active)`

Notes:

- Prefer predicate conversion first (Tier 1).
- Use specifications (Tier 2) when:
  - the query repeats,
  - the query has a domain name,
  - provider compilation is needed.

#### Step 2: Add parity tests for converted call sites

For each converted query pattern:

- seed the same dataset into:
  - InMemory document store,
  - LiteDB document store.
- assert the result ids match.

If Arango tests are enabled:

- also seed and compare Arango results (where supported).

#### Step 3: Remove old filter compiler code (after conversion)

Only after:

- all known call sites are migrated,
- parity tests exist for key patterns,
- no hosts still depend on the old string filter API.

#### Step 4: Consolidate wiring so call sites don’t care about provider

Once call sites use `IDocumentStore`/`IGraphStore`:

- switch host wiring to choose the provider per environment.

#### Step 5: Decide and implement Arango `IDocumentStore` (if needed)

If Option A is chosen:

- implement Arango document store for the supported subset,
- add env-gated integration tests,
- document limitations and escape hatch patterns.

If Option B is chosen:

- document the production path clearly,
- avoid “surprise divergence” by ensuring local/prod readers are explicit.

### 12.4 Backward compatibility strategy

We should avoid shipping breaking changes without a migration window.

Options:

- Keep compatibility overloads for one release cycle (not preferred long-term).
- Provide adapters that translate old calls into new ones (only temporarily).

Rule:

- Any compatibility path must be clearly marked as deprecated.

### 12.5 Rollback strategy

Rollback must be cheap:

- If a query translation fails:
  - local providers can fallback,
  - production can use provider escape hatch temporarily.

We should not require:

- schema migrations,
- deleting worlds,
- manual DB repairs for simple query translation mistakes.

---

## 13. Testing Strategy

The most common storage failures are:

- wrong results (semantic mismatch),
- slow results (accidental full scans),
- inconsistent results across providers.

Testing should target those failures directly.

### 13.1 Unit tests (always on)

Unit tests should cover:

- InMemory document store semantics,
- InMemory graph store semantics,
- LiteDB query compiler translation subset,
- specification composition behavior,
- query options behavior (sorting/pagination).

### 13.2 Integration tests (opt-in)

Integration tests should cover:

- Arango event store operations,
- Arango graph store operations,
- Arango document store operations (if Option A).

Integration tests must be:

- gated by environment variable,
- skipped (not failed) when not enabled.

### 13.3 Parity test matrix (recommended)

Define a small canonical dataset per domain:

- settlements:
  - statuses, populations, world ids
- regions:
  - types, elevations, adjacency ids
- languages:
  - culture ids, script types

Then test query patterns:

- equality on enum
- equality on string
- numeric comparisons
- boolean checks
- AND / OR combinations
- null handling
- sorting and pagination

### 13.4 Suggested test cases (document store)

These are intentionally explicit and verbose.
They become the “semantic contract suite”.

- `GetAsync` returns null when missing.
- `GetAsync` returns correct document when present.
- `UpsertAsync` inserts when missing.
- `UpsertAsync` overwrites when present.
- `DeleteAsync` returns false when missing.
- `DeleteAsync` returns true when present.
- `ExistsAsync` returns false when missing.
- `ExistsAsync` returns true when present.
- `CountAsync` returns 0 for empty collection.
- `CountAsync` returns correct count for unfiltered collection.
- `QueryAsync(predicate:null)` returns all documents.
- `QueryAsync(predicate)` filters correctly on:
  - `==` for enums stored as strings,
  - `==` for strings,
  - `==` for ints/longs,
  - boolean properties.
- `QueryAsync(predicate)` supports `&&` and `||` in the supported subset.
- `QueryAsync(spec)` filters correctly via `IsSatisfiedBy`.
- `QueryAsync` applies `SortBy` in correct order.
- `QueryAsync` applies `Offset` after sorting.
- `QueryAsync` applies `Limit` after offset.
- `QueryAsync` cancellation stops enumeration promptly.

### 13.5 Suggested test cases (graph store)

- `CreateEdgeAsync` then `GetNeighborsAsync` returns neighbor.
- `DeleteEdgeAsync` returns true when edge existed.
- `DeleteEdgeAsync` returns false when edge missing.
- `TraverseOutboundAsync` respects minDepth/maxDepth.
- `TraverseInboundAsync` respects direction reversal.
- `TraverseAnyAsync` includes inbound and outbound neighbors.
- Traversals do not loop infinitely on cycles.
- Traversals do not return duplicates within a single traversal.
- `ShortestPathAsync` returns empty when no path exists.
- `ShortestPathAsync` returns ordered path when path exists.
- `ShortestPathAsync` includes endpoints in returned path.

### 13.6 Suggested test cases (provider query escape hatch)

- Provider id mismatch is handled:
  - call sites check `ProviderId`.
- Unsupported provider query object type throws clear `ArgumentException`.
- Provider-specific query still respects cancellation.

---

## 14. Observability

Storage changes are hard to debug without visibility.
This section defines minimum observability requirements.

### 14.1 Logging (minimum)

Providers should log (at debug or info depending on host):

- provider id (`LiteDB`, `InMemory`, `ArangoDB`),
- operation name (`Get`, `Query`, `Upsert`, `Traverse`, etc.),
- collection / edge collection name,
- whether query used:
  - native translation, or
  - fallback evaluation,
- duration (ms),
- result count (when cheap).

Providers must not log:

- credentials,
- full connection strings with secrets,
- full payloads in production logs by default.

### 14.2 Metrics (future, optional)

Suggested metrics:

- query duration histogram per provider and collection,
- translation success rate (native vs fallback),
- event append rate,
- projection lag (events behind head),
- graph traversal depth distribution.

---

## 15. Security & Safety

Even local tools benefit from safe defaults.

### 15.1 Query injection safety

Arango:

- validate collection names,
- always use bind variables for values.

LiteDB:

- treat raw string queries as unsafe unless controlled by trusted code,
- prefer compiled `BsonExpression` objects from known sources.

### 15.2 Denial-of-service safety

Avoid accidental unbounded work:

- document store fallback scans must be bounded (future option),
- graph traversals must validate depth,
- shortest path must cap visited vertices in production providers.

---

## 16. Operations

### 16.1 Backups

Events:

- backup regularly (authoritative history).

Documents and graphs:

- backup is useful, but rebuildable from events (in principle).

### 16.2 Schema and migrations

Documents:

- version documents or version projections (preferred).

Snapshots:

- always version snapshots,
- always provide migration or invalidation strategy.

---

## 17. Decision Records

Large choices should be recorded as small ADRs (architecture decision records).

### 17.1 ADR template (storage decisions)

- Title:
- Date:
- Context:
- Decision:
- Consequences:
- Alternatives considered:
- Migration plan:
- Testing plan:

### 17.2 Pending ADR: Arango `IDocumentStore` (Option A vs Option B)

This is the highest-impact pending decision in RFC-025.

---

## 18. Work Item Backlog

This backlog complements `## 6. “Next Work” TODO List (Concrete)`.

### 18.1 Host wiring

- Add `AddSimWorldStorage(configuration)` helper (host-facing).
- Add config binding objects (`SimWorldStorageOptions`).
- Add startup diagnostics (“active providers”).

### 18.2 Parity suite

- Add shared “semantic contract suite” for document store.
- Add shared “semantic contract suite” for graph store.
- Run parity suite against InMemory + LiteDB in CI.

### 18.3 Arango documents (if Option A)

- Implement minimal `ArangoDocumentStore`.
- Add env-gated integration tests.
- Expand translation subset iteratively (with tests).

---

# Appendices

## Appendix A. Configuration Examples

### A.1 Minimal local dev (no external infra)

```json
{
  "SimWorld": {
    "Storage": {
      "Events": { "Provider": "InMemory" },
      "Documents": {
        "Provider": "LiteDB",
        "LiteDB": {
          "ConnectionString": "Filename=simworld-documents.db;Connection=shared"
        }
      },
      "Graphs": { "Provider": "InMemory" }
    }
  }
}
```

### A.2 Hybrid dev (Arango events/graphs, LiteDB docs)

```json
{
  "SimWorld": {
    "Storage": {
      "Events": {
        "Provider": "ArangoDB",
        "ArangoDB": {
          "Url": "http://localhost:8529",
          "Database": "simworld",
          "Username": "root",
          "Password": "${SIMWORLD_ARANGO_PASSWORD}"
        }
      },
      "Graphs": {
        "Provider": "ArangoDB",
        "ArangoDB": {
          "Url": "http://localhost:8529",
          "Database": "simworld",
          "Username": "root",
          "Password": "${SIMWORLD_ARANGO_PASSWORD}"
        }
      },
      "Documents": {
        "Provider": "LiteDB",
        "LiteDB": {
          "ConnectionString": "Filename=simworld-documents.db;Connection=shared"
        }
      }
    }
  }
}
```

## Appendix B. Provider Capability Matrix

Legend:

- ✅ native
- 🟨 fallback/partial
- ❌ not supported

| Capability                  | InMemory | LiteDB | ArangoDB   |
| --------------------------- | -------- | ------ | ---------- |
| Predicate queries           | ✅       | ✅/🟨  | (Option A) |
| Specification queries       | ✅       | ✅/🟨  | (Option A) |
| Provider query escape hatch | ❌       | ✅     | ✅         |
| Graph traversals            | ✅       | ❌     | ✅         |
| Shortest path               | ✅       | ❌     | ⚠️         |

## Appendix C. Query Translation Subset

This list is the “minimum translation subset” target.

- Equality: `==`, `!=`
- Comparisons: `>`, `>=`, `<`, `<=`
- Boolean: `x => x.Flag`, `x => !x.Flag`
- Composition: `&&`, `||`
- Null: `== null`, `!= null`
- (Optional) Strings: `Contains`, `StartsWith`, `EndsWith` (provider-dependent)

## Appendix D. Specification Patterns

Recommended patterns:

- “named query” specs:
  - `ActiveSettlementsSpec`
  - `RegionsByWorldSpec`
- “parameterized filter” specs:
  - `MinPopulationSpec(int min)`
  - `ByWorldIdSpec(string worldId)`
- composable specs:
  - `specA & specB`
  - `specA | specB`

## Appendix E. Graph Modeling Guidance

Recommended conventions:

- edge collections are plural nouns:
  - `region_adjacency_edges`
  - `species_ancestry_edges`
  - `lexeme_etymology_edges`
- vertices use `"collection/id"` format.
- prefer explicit edge collections over “one giant edges collection”.

## Appendix F. Integration Test Harness (Opt-in)

Suggested env vars:

- `SIMWORLD_ENABLE_ARANGO_TESTS=1`
- `SIMWORLD_ARANGO_URL=http://localhost:8529`
- `SIMWORLD_ARANGO_DATABASE=simworld`
- `SIMWORLD_ARANGO_USERNAME=root`
- `SIMWORLD_ARANGO_PASSWORD=openSesame`

Expected behavior:

- if not enabled: tests are skipped,
- if enabled but misconfigured: tests fail fast with clear messages.

## Appendix G. Performance Guardrails

- Avoid unbounded fallback scans in production code paths.
- Prefer native query translation when supported.
- Validate graph depth inputs.
- Cap shortest path exploration in production providers.

## Appendix H. Glossary

- Surface: events, documents, graphs, snapshots, time-series.
- Provider: InMemory, LiteDB, ArangoDB.
- Materialization: projection of events into read models.
- Spec: `ISpecification<T>` (Tier 2 query).
- Escape hatch: provider-specific query via `IProviderQuerySupport`.
