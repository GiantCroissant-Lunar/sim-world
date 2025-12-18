# sim-world + unify-storage Integration Plan

> **Date**: 2025-12-18
> **Status**: Planning (Superseded by RFC-026)
> **Dependencies**: unify-storage (48/48 tests passing ✅)
> **Superseded By**: [RFC-026](../rfcs/026-embedded-storage-profile-unify-storage.md)

---

## ⚠️ Important Corrections

This initial assessment overstated unify-storage's production readiness. See [RFC-026](../rfcs/026-embedded-storage-profile-unify-storage.md) for the accurate gap analysis and migration plan.

**Key corrections from review:**

1. **Not "100% API compatible"** - `IDocumentStore` gaps exist (see §2.2)
2. **No real RocksDB KV backend** - `UnifyStorage.Runtime.RocksDb` uses `IKeyValueStore` abstraction but doesn't ship a real RocksDB implementation
3. **Non-deterministic keys** - Current impl uses `long.Parse(vertexId)` and `edgeCollection.GetHashCode()` (process-randomized in .NET)
4. **No IEventStore** - unify-storage does not have event store abstraction/implementation

---

## 1. Executive Summary

Apply **unify-storage** to simplify sim-world's storage layer by:

1. **Replacing ArangoDB graph storage** with RocksDB + Satsuma (via unify-storage patterns)
2. **Adopting traversal algorithms** - Reuse Satsuma integration approach, but fix determinism issues
3. **Removing Arango-specific attributes** - Already planned in `2025-12-18-arango-removal-strategy.md`
4. **Simplifying deployment** - LiteDB for documents + RocksDB for graphs/events (no Docker/ArangoDB required)

---

## 2. Interface Compatibility Analysis

### 2.1 IGraphStore Comparison

| Method                     | sim-world | unify-storage | Compatible           |
| -------------------------- | --------- | ------------- | -------------------- |
| `TraverseOutboundAsync<T>` | ✅        | ✅            | ✅ Signature matches |
| `TraverseInboundAsync<T>`  | ✅        | ✅            | ✅ Signature matches |
| `TraverseAnyAsync<T>`      | ✅        | ✅            | ✅ Signature matches |
| `ShortestPathAsync<T>`     | ✅        | ✅            | ✅ Signature matches |
| `GetNeighborsAsync<T>`     | ✅        | ✅            | ✅ Signature matches |
| `CreateEdgeAsync`          | ✅        | ✅            | ✅ Signature matches |
| `DeleteEdgeAsync`          | ✅        | ✅            | ✅ Signature matches |

**Verdict**: API signatures match, but **semantic gaps exist**:

- sim-world uses `"collection/id"` vertex handles; unify-storage uses `long.Parse(vertexId)`
- unify-storage uses `edgeCollection.GetHashCode()` which is **non-deterministic across processes**

### 2.2 IDocumentStore Comparison

| Method                      | sim-world | unify-storage | Compatible                      |
| --------------------------- | --------- | ------------- | ------------------------------- |
| `GetAsync<T>`               | ✅        | ✅            | ✅ Identical                    |
| `QueryAsync<T>` (predicate) | ✅        | ✅            | ✅ Identical                    |
| `QueryAsync<T>` (spec)      | ✅        | ✅            | ✅ Identical                    |
| `UpsertAsync<T>`            | ✅        | ✅            | ✅ Identical                    |
| `DeleteAsync`               | ✅        | ✅            | ✅ Identical                    |
| `CountAsync<T>` (predicate) | ✅        | ✅            | ✅ Identical                    |
| `CountAsync<T>` (spec)      | ✅        | ❌            | ❌ **Missing in unify-storage** |
| `ExistsAsync`               | ✅        | ✅            | ✅ Identical                    |
| `BulkInsertAsync<T>`        | ✅        | ✅            | ✅ Identical                    |

**Verdict**: **NOT 100% compatible** - sim-world has `CountAsync(..., ISpecification<T>)` overload that unify-storage lacks

### 2.3 Supporting Types

| Type                  | sim-world                   | unify-storage           | Notes                    |
| --------------------- | --------------------------- | ----------------------- | ------------------------ |
| `GraphDirection`      | ✅ `Outbound/Inbound/Any`   | ✅ Same                 | Namespace differs        |
| `QueryOptions.Offset` | ✅                          | ❌ `Skip`               | **Naming differs**       |
| `QueryOptions.SortBy` | ✅ List of `SortExpression` | ❌ Single string + bool | **Multi-sort vs single** |
| `ISpecification<T>`   | ✅                          | ✅                      | Same pattern             |

### 2.4 IEventStore

| Interface     | sim-world    | unify-storage         |
| ------------- | ------------ | --------------------- |
| `IEventStore` | ✅ Full impl | ❌ **Does not exist** |

**Verdict**: unify-storage has no event store - sim-world must implement its own RocksDB event store

---

## 3. Critical Gaps to Address (Before Integration)

### 3.1 Blocking Issues

| Gap                              | Location                                   | Required Fix                                      |
| -------------------------------- | ------------------------------------------ | ------------------------------------------------- |
| No real RocksDB `IKeyValueStore` | `UnifyStorage.Runtime.RocksDb`             | Implement wrapper over `modern-rocksdb`           |
| Non-deterministic edge type ID   | `RocksDbGraphStore.cs`                     | Replace `GetHashCode()` with stable hash (FNV-1a) |
| Numeric vertex ID assumption     | `RocksDbGraphStore.cs`                     | Add vertex handle ⇄ nodeId mapping layer          |
| No `IEventStore`                 | `UnifyStorage.Abstractions`                | Implement in sim-world (new work)                 |
| Missing `CountAsync(spec)`       | `UnifyStorage.Abstractions.IDocumentStore` | Add overload or keep sim-world's LiteDB impl      |

### 3.2 Semantic Issues

| Issue                                        | Impact                   | Mitigation                                         |
| -------------------------------------------- | ------------------------ | -------------------------------------------------- |
| `QueryOptions` shape differs                 | Multi-sort not supported | Keep sim-world's LiteDB for documents              |
| Vertex ID format (`collection/id` vs `long`) | All edge operations fail | Implement bidirectional mapping (see RFC-026 §9.3) |
| World isolation not in key schema            | Multi-world collision    | Use per-world DB directories                       |

---

## 4. Integration Options (Revised)

### Option A: Reference unify-storage Traversal Algorithms Only (Recommended)

**Approach**: sim-world implements its own RocksDB provider using:

- unify-storage's Satsuma traversal _patterns_ as reference
- Its own deterministic key schema
- Its own vertex handle mapping

```
sim-world.Storage.Provider.RocksDb
├── Uses: modern-rocksdb (direct dependency)
├── Uses: Plate.ModernSatsuma (traversal algorithms)
└── References: unify-storage patterns (not runtime)
```

**Pros**:

- Full control over determinism
- No coupling to unify-storage's incomplete implementations
- Can fix gaps without cross-project coordination

**Cons**:

- More code in sim-world
- Some duplication with unify-storage

### Option B: Fix unify-storage First, Then Integrate

**Approach**: Upstream fixes to unify-storage, then sim-world uses it

**Required upstream fixes**:

1. Add real `IKeyValueStore` → RocksDB wrapper
2. Replace `GetHashCode()` with deterministic hash
3. Add vertex handle mapping layer
4. Add `CountAsync(spec)` to `IDocumentStore`

**Pros**:

- Single source of truth
- Benefits other plate-projects

**Cons**:

- Blocks sim-world progress on upstream work
- More coordination overhead

---

## 5. Revised Phased Plan (Per RFC-026)

### Phase 0: Determinism Fixes (BLOCKING) ⭐

**Must complete before any persisted data:**

1. **Stable hash function** - Implement FNV-1a or similar for edge type IDs
2. **Vertex mapping layer** - `V:{handle}` → `nodeId`, `R:{nodeId}` → `handle`
3. **Ban `GetHashCode()`** - Add analyzer/test to prevent usage in key material

**Effort**: ~4 hours

### Phase 1: Real RocksDB Backend (BLOCKING)

Either:

- Add `IKeyValueStore` → `modern-rocksdb` wrapper in unify-storage, OR
- Implement directly in sim-world's provider

**Effort**: ~8 hours

### Phase 2: RocksDB Graph Provider

Create `SimWorld.Storage.Provider.RocksDb` with:

- Deterministic edge keys: `O:{fromId}:{edgeTypeId}:{toId}`
- Vertex handle mapping
- Satsuma traversal integration

**Deliverables**:

```
plugins/SimWorld.Storage.Provider.RocksDb/
├── Graph/
│   ├── RocksDbGraphStore.cs
│   ├── GraphIdMapper.cs          # Handle ⇄ NodeId mapping
│   ├── StableHash.cs             # FNV-1a implementation
│   └── GraphKeySchema.cs
├── RocksDbOptions.cs
└── ServiceCollectionExtensions.cs
```

**Effort**: ~8 hours

### Phase 3: RocksDB Event Store (NEW WORK)

Implement `IEventStore` on RocksDB per RFC-026 §10:

- Key schema: `E:{domainLayer}:{tick}:{seq}` → EventRecord
- Chain heads: `H:{domainLayer}` → latest hash
- Deterministic hash chain verification

**Effort**: ~16 hours

### Phase 4: Configuration + Host Wiring

Add storage profiles per RFC-026 §8:

- `Embedded` (default): LiteDB docs + RocksDB graphs/events
- `LegacyArango`: Current behavior
- `Hybrid`: LiteDB docs + RocksDB graphs + Arango events

**Effort**: ~4 hours

### Phase 5: Migration + Validation

- Migrate etymology service to RocksDB
- Run parity tests against InMemory + Arango + RocksDB
- Benchmark traversal performance

**Effort**: ~8 hours

### Phase 6: Deprecate ArangoDB (Optional)

Once validated, proceed with arango-removal-strategy.md

**Effort**: ~8 hours

---

## 6. Total Effort Estimate (Revised)

| Phase     | Work                   | Effort   |
| --------- | ---------------------- | -------- |
| Phase 0   | Determinism fixes      | ~4h      |
| Phase 1   | Real RocksDB backend   | ~8h      |
| Phase 2   | RocksDB graph provider | ~8h      |
| Phase 3   | RocksDB event store    | ~16h     |
| Phase 4   | Config + host wiring   | ~4h      |
| Phase 5   | Migration + validation | ~8h      |
| Phase 6   | Arango deprecation     | ~8h      |
| **Total** |                        | **~56h** |

**vs Original Estimate**: Was ~18h, now ~56h due to:

- Event store implementation (not in unify-storage)
- Determinism layer (mapping, stable hashing)
- Real RocksDB backend needed

---

## 7. Testing Strategy

### Unit Tests

- Existing 860 sim-world tests should continue passing
- Add determinism tests (stable hash, key encoding)

### Contract Parity Tests (Critical Addition)

Run same test suite against all providers:

- InMemory (baseline)
- ArangoDB (legacy)
- RocksDB (new)

### Determinism Tests

```csharp
[Fact]
public void EdgeTypeId_IsDeterministic_AcrossProcesses()
{
    // Must NOT use string.GetHashCode()
    var id1 = StableHash.Fnv1a32("etymology");
    var id2 = StableHash.Fnv1a32("etymology");
    Assert.Equal(id1, id2);
}

[Fact]
public void VertexMapping_RoundTrips_Handle()
{
    var handle = "lexemes/abc123";
    var nodeId = mapper.GetOrCreateNodeId(handle);
    var resolved = mapper.GetHandle(nodeId);
    Assert.Equal(handle, resolved);
}
```

### Integration Tests

- Use `StorageFixture` pattern from arango-removal-strategy
- Parameterize tests to run against InMemory and RocksDB

---

## 8. Migration Risks (Revised)

| Risk                                 | Severity    | Mitigation                                                                  |
| ------------------------------------ | ----------- | --------------------------------------------------------------------------- |
| **Non-deterministic keys persisted** | 🔴 Critical | Ban `GetHashCode()` via tests; implement stable hash before any persistence |
| **Vertex ID format mismatch**        | 🔴 Critical | Implement mapping layer; do not assume numeric IDs                          |
| **Event store complexity**           | 🟡 High     | Heavy invariant tests; use Hybrid profile during validation                 |
| **No real RocksDB backend**          | 🟡 High     | Implement before any integration work                                       |
| Performance regression               | 🟢 Medium   | Benchmark before migrating etymology service                                |
| Edge data serialization mismatch     | 🟢 Low      | Test round-trip with MessagePack                                            |

---

## 9. Relationship to RFC-026

This document is **superseded by [RFC-026](../rfcs/026-embedded-storage-profile-unify-storage.md)** which provides:

- Complete gap analysis (§5)
- Deterministic key schema design (§9.3-9.6)
- Event store key schema (§10.3)
- Storage profiles (§8)
- Detailed migration phases (§14)

Use RFC-026 as the authoritative reference.

---

## 10. References

- **[RFC-026](../rfcs/026-embedded-storage-profile-unify-storage.md)** - Authoritative embedded storage RFC
- [SESSION-HANDOVER-2025-12-18.md](../../../unify-storage/docs/SESSION-HANDOVER-2025-12-18.md) - unify-storage status
- [sim-world-integration.md](../../../unify-storage/docs/sim-world-integration.md) - Integration guide (optimistic)
- [2025-12-18-arango-removal-strategy.md](./2025-12-18-arango-removal-strategy.md) - Arango removal plan
- [RFC-025-IMPLEMENTATION-PLAN.md](../architecture/RFC-025-IMPLEMENTATION-PLAN.md) - Storage roadmap
