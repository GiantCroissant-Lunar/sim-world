# Storage Architecture Refinement: Document vs Graph Separation

**Date:** 2025-12-04
**Status:** Proposal
**Related:** RFC-022 §4.7 (Storage Layout)

---

## Executive Summary

This document refines RFC-022's storage separation strategy to enable **mix-and-match backends** (e.g., MongoDB for documents + Neo4j for graphs) while maintaining the existing excellent abstraction layer.

**Current State:**

- ✅ Strong storage abstractions exist (`IEventStore`, `IDocumentStore`, `IGraphStore`)
- ✅ Domain code has zero ArangoDB coupling
- ⚠️ All implementations bundled in single `SimWorld.Storage.ArangoDB` plugin
- ⚠️ Cannot mix document and graph backends independently

**Proposed State:**

- 🎯 Split into **3 capability layers**: Events, Documents, Graphs
- 🎯 Enable independent backend selection per capability
- 🎯 Support hybrid configurations (e.g., ArangoDB events + Mongo docs + Neo4j graphs)

---

## 1. Refined Storage Architecture

### 1.1 Three Storage Capabilities

Sim-World has **three distinct storage concerns**:

| Capability         | Purpose                   | Key Interface    | Current Backend |
| ------------------ | ------------------------- | ---------------- | --------------- |
| **Event Store**    | Immutable append-only log | `IEventStore`    | ArangoDB        |
| **Document Store** | Materialized entity CRUD  | `IDocumentStore` | ArangoDB        |
| **Graph Store**    | Relationship traversal    | `IGraphStore`    | ArangoDB        |

**Key Insight:** These are **orthogonal capabilities** - you could use:

- **ArangoDB for all three** (current state)
- **PostgreSQL for events + MongoDB for documents + Neo4j for graphs**
- **EventStoreDB for events + ArangoDB for both docs/graphs**
- Any other combination

### 1.2 Proposed Plugin Structure

```text
project/plugins/

  # Core storage abstractions (if not already in contracts)
  SimWorld.Storage/
    IEventStore.cs
    IDocumentStore.cs
    IGraphStore.cs
    ISnapshotStore.cs

  # Event store backends
  SimWorld.Storage.Events.ArangoDB/
  SimWorld.Storage.Events.PostgreSQL/
  SimWorld.Storage.Events.EventStoreDB/

  # Document store backends
  SimWorld.Storage.Documents.ArangoDB/
  SimWorld.Storage.Documents.MongoDB/
  SimWorld.Storage.Documents.PostgreSQL/

  # Graph store backends
  SimWorld.Storage.Graphs.ArangoDB/
  SimWorld.Storage.Graphs.Neo4j/
  SimWorld.Storage.Graphs.PostgreSQL/  # (via recursive CTEs)

  # Unified backends (for databases that do multiple capabilities)
  SimWorld.Storage.Unified.ArangoDB/
    - Implements IEventStore, IDocumentStore, IGraphStore
    - Single connection pool, optimized for all-ArangoDB scenarios
    - Registers all three interfaces in DI

  # Infrastructure (storage-agnostic)
  SimWorld.Infrastructure.Materialization/
    - Projectors, readers, checkpoint manager
    - Depends ONLY on IDocumentStore/IGraphStore abstractions
```

**Benefits:**

1. **Granular selection** - Choose best tool for each job
2. **Incremental migration** - Swap one capability at a time
3. **Testing flexibility** - Use in-memory stores for unit tests
4. **Performance tuning** - Optimize each backend independently

---

## 2. Domain Repository Strategy

### 2.1 Current Approach (Keep This)

Domain repositories exist and are **already storage-agnostic**:

```csharp
// In SimWorld.Abstractions (contracts)
public interface ICultureRepository
{
    Task<Culture?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Culture>> GetBySettlementAsync(Guid settlementId, CancellationToken ct);
    Task SaveAsync(Culture culture, CancellationToken ct);
}
```

### 2.2 Implementation Location

**Option A: Per-Backend Repository Implementations** (Current approach)

```text
SimWorld.Storage.Documents.ArangoDB/
  Repositories/
    ArangoCultureRepository.cs
    ArangoSettlementRepository.cs
    ...

SimWorld.Storage.Documents.MongoDB/
  Repositories/
    MongoCultureRepository.cs
    MongoSettlementRepository.cs
    ...
```

**Pros:**

- Backend-specific optimizations
- Clear ownership
- Easy to add new backends

**Cons:**

- Code duplication across backends
- 15+ repositories × N backends = lots of code

**Option B: Generic Repository with Backend Adapter**

```text
SimWorld.Infrastructure.Repositories/
  GenericDocumentRepository<T>.cs  # Uses IDocumentStore
  GenericGraphRepository<T>.cs     # Uses IGraphStore

# Backends only implement core store interfaces
SimWorld.Storage.Documents.MongoDB/
  MongoDocumentStore.cs  # Implements IDocumentStore
  # No repository implementations needed
```

**Pros:**

- Single repository implementation
- Backends only implement 1-3 interfaces total
- Easier to maintain consistency

**Cons:**

- Less flexibility for backend-specific optimizations
- Generic queries may not leverage DB-specific features

**Recommendation:** **Hybrid approach**

- **Default:** Use generic repositories backed by `IDocumentStore`/`IGraphStore`
- **Opt-in:** Backend-specific repository overrides for performance-critical paths
- Domain code always uses repository interfaces, never stores directly

---

## 3. Materialization Infrastructure Decoupling

### 3.1 Current Coupling Issues

```csharp
// Current: ArangoProjectionContext.cs
public class ArangoProjectionContext : IProjectionContext
{
    private readonly ArangoDbContext _context;  // ❌ Tight coupling

    public ArangoProjectionContext(ArangoDbContext context)
    {
        _context = context;
    }
}

// Current: CheckpointManager.cs
public class CheckpointManager
{
    private readonly ArangoDbContext _context;  // ❌ Tight coupling
}
```

### 3.2 Proposed Abstraction

```csharp
// New: IProjectionStore abstraction
public interface IProjectionStore
{
    Task SaveCheckpointAsync(ProjectorCheckpoint checkpoint, CancellationToken ct);
    Task<ProjectorCheckpoint?> GetCheckpointAsync(string projectorName, Guid worldId, CancellationToken ct);
    Task SaveProjectionAsync<T>(string collection, T document, CancellationToken ct);
}

// Refactored: Generic ProjectionContext
public class ProjectionContext : IProjectionContext
{
    private readonly IProjectionStore _store;  // ✅ Abstraction

    public ProjectionContext(IProjectionStore store)
    {
        _store = store;
    }
}

// Backend implementation
public class ArangoProjectionStore : IProjectionStore
{
    private readonly ArangoDbContext _context;
    // ... implement using ArangoDB
}
```

**Benefits:**

- Materialization infrastructure becomes storage-agnostic
- Easy to test with in-memory implementation
- Can swap projection storage independently from read storage

---

## 4. Reader Naming Convention

### 4.1 Current Issue

Readers have "Arango" prefix but actually use abstractions:

```csharp
// Misleading naming
public class ArangoCultureReader : ICultureReader
{
    // Actually uses IDocumentStore + IGraphStore, not ArangoDB directly!
    public ArangoCultureReader(IDocumentStore docs, IGraphStore graphs) { }
}
```

### 4.2 Recommended Naming

```csharp
// Better: Neutral naming reflects actual dependencies
public class WorldStateReader : IWorldStateReader
{
    public WorldStateReader(IDocumentStore docs, IGraphStore graphs) { }
}

public class CultureReader : ICultureReader
{
    public CultureReader(IDocumentStore docs, IGraphStore graphs) { }
}
```

**Rationale:**

- Current readers are **already storage-agnostic**
- "Arango" prefix misleads developers into thinking they're coupled
- Generic names + DI registration make backend choice transparent

**Migration Path:**

1. Keep existing `Arango*Reader` classes as-is (working code)
2. Add new neutral-named readers that do the same thing
3. Deprecate `Arango*` versions in next release
4. Remove after one deprecation cycle

---

## 5. Configuration & Dependency Injection

### 5.1 Host Configuration Example

```csharp
// In host startup (e.g., Avalonia desktop app)
services
    // Option 1: All-ArangoDB (current default)
    .AddArangoDbStorage(config)  // Registers IEventStore, IDocumentStore, IGraphStore

    // Option 2: Hybrid backends
    .AddArangoDbEventStore(config)
    .AddMongoDbDocumentStore(mongoConfig)
    .AddNeo4jGraphStore(neo4jConfig)

    // Option 3: Environment-specific
    .AddStorageBackends(Environment.GetEnvironmentVariable("STORAGE_PROFILE"))
    // "all-arango" | "hybrid-cloud" | "local-dev" | etc.

    // Repositories (backend-agnostic)
    .AddDomainRepositories()  // Registers 15 repository interfaces

    // Materialization
    .AddProjectionInfrastructure()  // Projectors, readers, checkpoint manager
    .AddWorldStateReaders();
```

### 5.2 Storage Profile Presets

```json
// appsettings.Storage.json
{
  "StorageProfiles": {
    "all-arango": {
      "events": "ArangoDB",
      "documents": "ArangoDB",
      "graphs": "ArangoDB"
    },
    "hybrid-cloud": {
      "events": "EventStoreDB",
      "documents": "MongoDB",
      "graphs": "Neo4j"
    },
    "local-dev": {
      "events": "InMemory",
      "documents": "InMemory",
      "graphs": "InMemory"
    },
    "testing": {
      "events": "InMemory",
      "documents": "SQLite",
      "graphs": "InMemory"
    }
  }
}
```

---

## 6. Migration Strategy

### 6.1 Phase 1: Interface Refinement (Low Risk)

**Goal:** Ensure all storage abstractions are complete and well-defined

**Tasks:**

1. ✅ Audit existing `IEventStore`, `IDocumentStore`, `IGraphStore` (already good)
2. Add `IProjectionStore` interface for checkpoint/materialization storage
3. Add `ISnapshotStore` refinements if needed
4. Document each interface with usage examples

**Impact:** None - only adds abstractions, doesn't change implementations

### 6.2 Phase 2: Split ArangoDB Plugin (Medium Risk)

**Goal:** Separate current monolithic ArangoDB plugin into capability-specific plugins

**Tasks:**

1. Create three new plugins:
   - `SimWorld.Storage.Events.ArangoDB/`
   - `SimWorld.Storage.Documents.ArangoDB/`
   - `SimWorld.Storage.Graphs.ArangoDB/`
2. Move implementations from `SimWorld.Storage.ArangoDB/` to new plugins
3. Keep legacy plugin as facade that references all three
4. Update DI registration to use new split structure
5. Update tests to reference new plugin structure

**Impact:** Moderate - changes plugin references but not domain code

**Rollback:** Keep old `SimWorld.Storage.ArangoDB` plugin functional as unified option

### 6.3 Phase 3: Decouple Materialization (Medium Risk)

**Goal:** Make projection infrastructure storage-agnostic

**Tasks:**

1. Extract `IProjectionStore` interface
2. Create `ArangoProjectionStore : IProjectionStore`
3. Refactor `ArangoProjectionContext` → `ProjectionContext` using `IProjectionStore`
4. Refactor `CheckpointManager` to use `IProjectionStore`
5. Rename `Arango*Reader` → neutral names (deprecate old names)

**Impact:** Moderate - changes infrastructure classes, not domain logic

### 6.4 Phase 4: Add Alternative Backend (High Value)

**Goal:** Prove architecture with a second backend implementation

**Recommended:** MongoDB for documents (good fit, easy to implement)

**Tasks:**

1. Create `SimWorld.Storage.Documents.MongoDB/` plugin
2. Implement `IDocumentStore` using MongoDB.Driver
3. Implement domain repositories (or use generic repository)
4. Add DI registration extension methods
5. Update configuration to support MongoDB selection
6. Add integration tests

**Impact:** Additive only - doesn't affect existing ArangoDB usage

**Success Criteria:**

- Can swap `services.AddArangoDbDocumentStore()` → `services.AddMongoDbDocumentStore()`
- Domain code requires zero changes
- All tests pass with MongoDB backend

### 6.5 Phase 5: Production Readiness (High Risk)

**Goal:** Enable production hybrid configurations

**Tasks:**

1. Performance benchmarking (ArangoDB vs MongoDB vs hybrid)
2. Migration tooling (ArangoDB → MongoDB data transfer)
3. Operational playbooks (monitoring, backup, restore)
4. Configuration validation (prevent invalid backend combinations)
5. Load testing with hybrid backends

**Impact:** High - production deployment changes

---

## 7. Testing Strategy

### 7.1 Storage Abstraction Tests

Create **contract tests** that verify any storage backend implementation:

```csharp
// SimWorld.Tests.Unit/Storage/DocumentStoreContractTests.cs
public abstract class DocumentStoreContractTests
{
    protected abstract IDocumentStore CreateStore();

    [Fact]
    public async Task Upsert_NewDocument_CanBeRetrieved()
    {
        var store = CreateStore();
        var doc = new Culture { Id = Guid.NewGuid(), Name = "Test" };

        await store.UpsertAsync("cultures", doc, doc.Id.ToString());
        var retrieved = await store.GetAsync<Culture>("cultures", doc.Id.ToString());

        Assert.Equal(doc.Id, retrieved.Id);
    }

    // ... more contract tests
}

// Implement for each backend
public class ArangoDocumentStoreTests : DocumentStoreContractTests
{
    protected override IDocumentStore CreateStore()
        => new ArangoDocumentStore(/* ... */);
}

public class MongoDocumentStoreTests : DocumentStoreContractTests
{
    protected override IDocumentStore CreateStore()
        => new MongoDocumentStore(/* ... */);
}
```

### 7.2 In-Memory Test Implementations

```csharp
// For fast unit tests
public class InMemoryDocumentStore : IDocumentStore
{
    private readonly Dictionary<string, Dictionary<string, object>> _collections = new();

    public Task<T?> GetAsync<T>(string collection, string id, CancellationToken ct)
    {
        if (_collections.TryGetValue(collection, out var docs) &&
            docs.TryGetValue(id, out var obj))
            return Task.FromResult((T?)obj);
        return Task.FromResult(default(T?));
    }

    // ... implement other methods with in-memory dictionary
}
```

**Benefits:**

- No database required for unit tests
- Fast feedback loop
- Easy to simulate error conditions

---

## 8. Open Questions & Decisions Needed

### 8.1 Repository Implementation Strategy

**Question:** Generic repositories vs backend-specific implementations?

**Options:**

- **A:** Generic `DocumentRepository<T>` for all entities
- **B:** Backend-specific implementations for each repository (current approach)
- **C:** Hybrid - generic default + backend-specific overrides for hot paths

**Recommendation:** Start with **Option C (hybrid)**

### 8.2 Connection Pooling for Hybrid Backends

**Question:** How to manage connections when using multiple backends?

**Considerations:**

- Each backend has its own connection pool
- Need careful lifetime management (singleton vs scoped)
- Potential resource exhaustion with too many backends
- Transaction coordination is NOT supported (by design - event sourcing)

**Recommendation:**

- Document maximum recommended backends (suggest 1-3 total)
- Use singleton registrations for connection pools
- Add health checks for each backend
- No distributed transactions - maintain event sourcing boundaries

### 8.3 Schema Evolution Across Backends

**Question:** How to handle schema migrations when documents are in different DBs?

**Considerations:**

- Event schemas evolve (RFC-011 migration system)
- Projection schemas may differ per backend (MongoDB BSON vs ArangoDB JSON)
- Need consistent versioning across all backends

**Recommendation:**

- Event schema evolution remains centralized (RFC-011 approach)
- Projection schemas are backend-specific (stored procedures, indexes, etc.)
- Each backend plugin provides its own migration tooling
- Version numbers track independently per backend

### 8.4 Graph Capabilities in Non-Graph Databases

**Question:** How to implement `IGraphStore` for databases without native graph support?

**Options:**

- **A:** Client-side traversal (recursive queries)
- **B:** Materialized edge tables + recursive CTEs (PostgreSQL)
- **C:** Denormalized adjacency lists
- **D:** Mark as "not supported" and fail fast

**Recommendation:**

- **PostgreSQL/MongoDB:** Implement basic traversal via recursive queries (Option B)
- **Performance:** Document performance characteristics for each backend
- **Guidance:** Recommend Neo4j/ArangoDB for graph-heavy workloads

---

## 9. Recommended Next Steps

### Immediate (This Sprint)

1. **Review and validate** this proposal with team
2. **Audit** RFC-022 §4.7 and update with refined structure
3. **Document** current storage interfaces comprehensively
4. **Create** `IProjectionStore` abstraction

### Short-term (Next 2-4 Weeks)

1. **Split** `SimWorld.Storage.ArangoDB` into three capability plugins
2. **Rename** `Arango*Reader` classes to neutral names
3. **Refactor** `ProjectionContext` and `CheckpointManager` to use abstractions
4. **Add** contract tests for storage interfaces

### Medium-term (1-2 Months)

1. **Implement** MongoDB document store as proof-of-concept
2. **Add** in-memory test implementations for all stores
3. **Create** storage profile configuration system
4. **Document** operational guidance for hybrid setups

### Long-term (3-6 Months)

1. **Evaluate** Neo4j for graph-heavy workloads
2. **Benchmark** performance across backends
3. **Build** migration tooling for backend transitions
4. **Production** hybrid deployment

---

## 10. Success Criteria

This architecture refinement is successful when:

1. ✅ **Domain code has zero storage dependencies**

   - No `using ArangoDB.Client` or similar in SimWorld.Core
   - All storage access via interfaces

2. ✅ **Backend selection is configuration-driven**

   - Change appsettings.json to swap backends
   - No code changes required

3. ✅ **Can run with 3 different backends simultaneously**

   - Example: EventStoreDB + MongoDB + Neo4j
   - All tests pass
   - Performance is acceptable

4. ✅ **New backend implementation is straightforward**

   - Implement 3 interfaces: IEventStore, IDocumentStore, IGraphStore
   - Add DI registration
   - Works with existing domain code

5. ✅ **Testing is fast and requires no external dependencies**
   - In-memory stores for unit tests
   - Integration tests use containerized backends
   - Contract tests ensure consistency

---

## Appendix A: Interface Reference

### IEventStore

```csharp
public interface IEventStore
{
    Task<WorldEvent> AppendAsync(WorldEvent evt, CancellationToken ct = default);
    Task<IAsyncEnumerable<WorldEvent>> GetEventsAsync(
        Guid worldId,
        CanonicalTick? fromTick = null,
        CanonicalTick? toTick = null,
        string? domainLayer = null,
        string? entityType = null,
        CancellationToken ct = default);
    Task<bool> VerifyChainAsync(Guid worldId, string domainLayer, CancellationToken ct = default);
    Task<Dictionary<string, string>> GetChainHeadsAsync(Guid worldId, CancellationToken ct = default);
    Task<string> ComputeWorldHashAsync(Guid worldId, CancellationToken ct = default);
    Task<WorldEvent> CreateGenesisAsync(WorldEvent genesisEvent, CancellationToken ct = default);
}
```

### IDocumentStore

```csharp
public interface IDocumentStore
{
    Task<T?> GetAsync<T>(string collection, string id, CancellationToken ct = default);
    Task<IReadOnlyList<T>> QueryAsync<T>(string collection, string? filter = null, CancellationToken ct = default);
    Task UpsertAsync<T>(string collection, T document, string id, CancellationToken ct = default);
    Task DeleteAsync(string collection, string id, CancellationToken ct = default);
    Task<long> CountAsync(string collection, string? filter = null, CancellationToken ct = default);
    Task<bool> ExistsAsync(string collection, string id, CancellationToken ct = default);
    Task BulkInsertAsync<T>(string collection, IEnumerable<T> documents, CancellationToken ct = default);
}
```

### IGraphStore

```csharp
public interface IGraphStore
{
    Task<IReadOnlyList<T>> TraverseOutboundAsync<T>(
        string startVertex,
        string edgeCollection,
        int minDepth = 1,
        int maxDepth = 1,
        CancellationToken ct = default);

    Task<IReadOnlyList<T>> TraverseInboundAsync<T>(
        string startVertex,
        string edgeCollection,
        int minDepth = 1,
        int maxDepth = 1,
        CancellationToken ct = default);

    Task<IReadOnlyList<T>> TraverseAnyAsync<T>(
        string startVertex,
        string edgeCollection,
        int minDepth = 1,
        int maxDepth = 1,
        CancellationToken ct = default);

    Task<IReadOnlyList<GraphPath<T>>> ShortestPathAsync<T>(
        string startVertex,
        string endVertex,
        string edgeCollection,
        CancellationToken ct = default);

    Task CreateEdgeAsync(
        string edgeCollection,
        string fromVertex,
        string toVertex,
        object? edgeData = null,
        CancellationToken ct = default);

    Task DeleteEdgeAsync(
        string edgeCollection,
        string fromVertex,
        string toVertex,
        CancellationToken ct = default);
}
```

### IProjectionStore (Proposed)

```csharp
public interface IProjectionStore
{
    Task SaveCheckpointAsync(ProjectorCheckpoint checkpoint, CancellationToken ct = default);
    Task<ProjectorCheckpoint?> GetCheckpointAsync(
        string projectorName,
        Guid worldId,
        CancellationToken ct = default);
    Task SaveProjectionAsync<T>(
        string collection,
        T document,
        string id,
        CancellationToken ct = default);
    Task DeleteProjectionAsync(
        string collection,
        string id,
        CancellationToken ct = default);
}
```

---

## Appendix B: Backend Comparison Matrix

| Feature                | ArangoDB       | MongoDB        | Neo4j          | PostgreSQL         | EventStoreDB   |
| ---------------------- | -------------- | -------------- | -------------- | ------------------ | -------------- |
| **Document Store**     | ✅ Native      | ✅ Native      | ⚠️ Via nodes   | ✅ JSONB           | ❌ No          |
| **Graph Store**        | ✅ Native      | ⚠️ Client-side | ✅ Native      | ⚠️ Recursive CTE   | ❌ No          |
| **Event Store**        | ✅ Custom      | ✅ Custom      | ⚠️ Awkward     | ✅ Custom          | ✅ Native      |
| **Transaction Scope**  | Single doc     | Single doc     | ACID           | ACID               | Stream         |
| **Schema Flexibility** | ✅ Schema-free | ✅ Schema-free | ✅ Schema-free | ⚠️ Schema required | ⚠️ Event types |
| **Query Language**     | AQL            | Aggregation    | Cypher         | SQL                | Projections    |
| **Best Use Case**      | All-in-one     | Documents      | Graphs         | OLTP               | Events         |
| **Licensing**          | Apache 2.0     | SSPL           | GPL/Commercial | PostgreSQL         | BSD            |

**Recommendation:**

- **Current (MVP):** ArangoDB for all (simplicity)
- **Future (Scale):** EventStoreDB + ArangoDB (events + docs/graphs)
- **Alternative:** EventStoreDB + MongoDB + Neo4j (best-of-breed)

---

**END OF DOCUMENT**
