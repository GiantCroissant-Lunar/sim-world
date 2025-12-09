# Sim-World Implementation Plan

**Generated:** 2025-12-09
**Status:** Draft for Review

---

## 1. Current State Summary

### 1.1 Build Status

- ✅ **Build passes** (0 errors, ~1800 warnings)
- Solution: `SimWorld.sln` with contracts, plugins, hosts, and source-generators

### 1.2 Architecture Foundation (Aligned with mung-bean)

| Component                        | mung-bean | sim-world | Status             |
| -------------------------------- | --------- | --------- | ------------------ |
| `contracts/` folder              | ✅        | ✅        | Complete           |
| `plugins/` folder                | ✅        | ✅        | Complete           |
| `hosts/` folder                  | ✅        | ✅        | Complete           |
| `source-generators/` folder      | ✅        | ✅        | Complete           |
| `IRegistry` interface            | ✅        | ✅        | Complete           |
| `ServiceRegistry` implementation | ✅        | ❌        | **Missing**        |
| `SelectionMode` enum             | ✅        | ✅        | Complete           |
| `RealizeServiceAttribute`        | ✅        | ✅        | Complete           |
| `SelectionStrategyAttribute`     | ✅        | ✅        | Complete           |
| ProxyService source generator    | ✅        | ✅        | Complete           |
| DI extensions generator          | ✅        | ✅        | Complete           |
| Repository source generator      | ❌        | ✅        | sim-world specific |

### 1.3 Domain Slices Implementation Status

| Domain         | Contract `IService` | Contract `ProxyService` | Plugin `Service` | ECS Systems | Status |
| -------------- | ------------------- | ----------------------- | ---------------- | ----------- | ------ |
| **Settlement** | ✅                  | ✅                      | ✅               | ⚠️ Empty    | 80%    |
| **Climate**    | ✅                  | ❌                      | ❌               | ❌          | 20%    |
| **Time**       | ✅                  | ❌                      | ⚠️ Partial       | N/A         | 40%    |
| **Political**  | ✅                  | ❌                      | ❌               | ❌          | 20%    |
| **Species**    | ✅                  | ❌                      | ❌               | ❌          | 20%    |
| **Geology**    | ❌                  | ❌                      | ❌               | ❌          | 0%     |
| **Hydrology**  | ❌                  | ❌                      | ❌               | ❌          | 0%     |
| **Language**   | ❌                  | ❌                      | ❌               | ❌          | 0%     |
| **Culture**    | ❌                  | ❌                      | ❌               | ❌          | 0%     |

### 1.4 RFC Implementation Status

| RFC     | Title                              | Status         | Notes                                               |
| ------- | ---------------------------------- | -------------- | --------------------------------------------------- |
| RFC-001 | Architecture Overview              | ✅ Implemented | Contracts/plugins structure in place                |
| RFC-002 | Event Sourcing & Hash Chain        | ⚠️ Partial     | Core interfaces exist, full implementation pending  |
| RFC-003 | Multi-Script Language Evolution    | ❌ Not started | Depends on RFC-004                                  |
| RFC-004 | Canonical Time, Space, Primordial  | ⚠️ Partial     | `CanonicalTick` exists, primordial language pending |
| RFC-005 | Traceable Geology & Climate        | ❌ Not started | Domain slice skeleton exists                        |
| RFC-006 | Traceable Culture & Politics       | ❌ Not started |                                                     |
| RFC-007 | Traceable Species Evolution        | ❌ Not started |                                                     |
| RFC-008 | Spatial Model & Region Topology    | ⚠️ Partial     | Region types exist                                  |
| RFC-009 | World State Materialization        | ⚠️ Partial     | Projector infrastructure exists                     |
| RFC-010 | Cross-Layer Causality              | ❌ Not started |                                                     |
| RFC-011 | Versioning & Migration             | ❌ Not started |                                                     |
| RFC-012 | ECS Architecture & Multi-World     | ⚠️ Partial     | Arch ECS integrated, systems scattered              |
| RFC-013 | WebGPU Compute Pipeline            | ❌ Not started |                                                     |
| RFC-014 | Avalonia Desktop Host              | ⚠️ Partial     | Host exists, needs data integration                 |
| RFC-015 | Temporal Terrain Keyframes         | ❌ Not started |                                                     |
| RFC-016 | Tracery Text Generation            | ❌ Not started | Plugin skeleton exists                              |
| RFC-017 | TimescaleDB Telemetry              | ❌ Not started |                                                     |
| RFC-018 | Canonical Constants & Defaults     | ❌ Not started |                                                     |
| RFC-019 | Region Polygon Specification       | ❌ Not started |                                                     |
| RFC-020 | World Creation Pipeline            | ❌ Not started |                                                     |
| RFC-021 | Schema-Driven Domain Models        | ⚠️ Partial     | JSON schemas exist, Mapperly in use                 |
| RFC-022 | Domain-Sliced Project Organization | ⚠️ In Progress | Settlement slice 80%, others 0-40%                  |
| RFC-023 | Repository Source Generation       | ⚠️ In Progress | Generator exists, adoption pending                  |

---

## 2. Key Gaps (mung-bean vs sim-world)

### 2.1 Missing: ServiceRegistry Implementation

sim-world has `IRegistry` but **no `ServiceRegistry` implementation**. mung-bean has:

```csharp
// MungBean.Plugins.Contracts/ServiceRegistry.cs
public sealed class ServiceRegistry : IRegistry
{
    private readonly ConcurrentDictionary<Type, List<Entry>> _entries = new();

    public void Register<T>(T instance) { ... }
    public void Register<T>(T instance, int priority) { ... }
    public T Get<T>() { ... }
    public T Get<T>(SelectionMode mode) { ... }
    public IEnumerable<T> GetAll<T>() { ... }
}
```

**Action Required:** Add `ServiceRegistry.cs` to `SimWorld.Plugins.Contracts` or reference PluginArchi.

### 2.2 Missing: Register Methods on IRegistry

sim-world's `IRegistry` only has `Get<T>()` methods, not `Register<T>()`.

**Note:** sim-world uses `PluginArchi.Contracts.IRegistry` which should have registration. Verify integration.

### 2.3 Incomplete Domain Slices

Most domain slices have only `IService.cs` defined, missing:

- `ProxyService.cs` (source-generated partial class)
- Plugin `Service.cs` implementation
- ECS components/systems

---

## 3. Prioritized Implementation Roadmap

### Phase 1: Core Infrastructure (1-2 weeks)

**Goal:** Complete plugin/service architecture foundation

| Task                                                                   | Priority    | Effort | RFC     |
| ---------------------------------------------------------------------- | ----------- | ------ | ------- |
| 1.1 Add `ServiceRegistry` or verify PluginArchi integration            | 🔴 Critical | S      | RFC-022 |
| 1.2 Add missing `ProxyService.cs` to Climate, Time, Political, Species | 🔴 Critical | S      | RFC-022 |
| 1.3 Complete Settlement ECS systems (move from `SimWorld.Ecs`)         | 🔴 Critical | M      | RFC-022 |
| 1.4 Implement `SimWorld.Time.Services.Service`                         | 🟠 High     | M      | RFC-004 |

### Phase 2: Event Sourcing & Time (2-3 weeks)

**Goal:** Hash-chain event store and canonical time

| Task                                                      | Priority    | Effort | RFC     |
| --------------------------------------------------------- | ----------- | ------ | ------- |
| 2.1 Complete `IEventStore` implementation with hash chain | 🔴 Critical | L      | RFC-002 |
| 2.2 Implement `EarthDefaults` and canonical constants     | 🔴 Critical | M      | RFC-018 |
| 2.3 Add world creation pipeline with genesis event        | 🟠 High     | L      | RFC-020 |
| 2.4 Versioning and migration framework                    | 🟠 High     | M      | RFC-011 |

### Phase 3: Spatial & Physical (2-3 weeks)

**Goal:** Regions, geology, climate systems

| Task                                              | Priority    | Effort | RFC              |
| ------------------------------------------------- | ----------- | ------ | ---------------- |
| 3.1 Complete Climate domain slice (Service + ECS) | 🔴 Critical | L      | RFC-005, RFC-022 |
| 3.2 Create Geology domain slice                   | 🔴 Critical | L      | RFC-005, RFC-022 |
| 3.3 Region polygon validation and Voronoi         | 🟠 High     | L      | RFC-008, RFC-019 |
| 3.4 Hydrology domain slice                        | 🟠 High     | M      | RFC-005          |

### Phase 4: Domain Layers (3-4 weeks)

**Goal:** Species, language, culture evolution

| Task                                                 | Priority | Effort | RFC              |
| ---------------------------------------------------- | -------- | ------ | ---------------- |
| 4.1 Species domain slice                             | 🟠 High  | L      | RFC-007          |
| 4.2 Language domain slice with primordial vocabulary | 🟠 High  | L      | RFC-003, RFC-004 |
| 4.3 Culture domain slice                             | 🟠 High  | L      | RFC-006          |
| 4.4 Cross-layer causality engine                     | 🟠 High  | L      | RFC-010          |

### Phase 5: Integration & Tools (2-3 weeks)

**Goal:** Avalonia host with real data

| Task                                         | Priority  | Effort | RFC     |
| -------------------------------------------- | --------- | ------ | ------- |
| 5.1 Connect Avalonia host to domain services | 🟠 High   | L      | RFC-014 |
| 5.2 State materialization and projectors     | 🟠 High   | L      | RFC-009 |
| 5.3 Tracery text generation integration      | 🟡 Medium | M      | RFC-016 |
| 5.4 TimescaleDB telemetry                    | 🟡 Medium | M      | RFC-017 |

---

## 4. Immediate Next Steps (This Sprint)

### 4.1 ServiceRegistry Integration

1. Check if `PluginArchi.Contracts.IRegistry` already provides registration
2. If not, add `ServiceRegistry` to `SimWorld.Plugins.Contracts`
3. Update `IRegistry` to include `Register<T>()` methods

### 4.2 Complete Domain Slice Pattern for Climate

Use Settlement as template:

```
contracts/SimWorld.Climate/
  Services/
    IService.cs      ✅ exists
    ProxyService.cs  ❌ add

plugins/SimWorld.Climate/
  Ecs/
    Components/      ❌ add
    Systems/         ❌ add
  Services/
    Service.cs       ❌ add
```

### 4.3 Repository Source Generator Adoption

- RFC-023 defines repository generation
- Generator exists at `source-generators/SimWorld.Storage.Generators/`
- Apply to all storage repositories to reduce boilerplate

---

## 5. Architecture Comparison: mung-bean vs sim-world

### 5.1 Service Flow (Target Architecture)

```
Host (CLI/Avalonia/API)
    │
    ▼
ProxyService (source-generated, registered in DI)
    │
    ▼
ServiceRegistry.Get<IService>(SelectionMode.HighestPriority)
    │
    ▼
Service (plugin implementation)
    │
    ├──▶ ECS World (components + systems)
    │
    └──▶ Event Store (hash-chained events)
            │
            ▼
        Projectors → ArangoDB (materialized state)
```

### 5.2 Key Differences

| Aspect         | mung-bean         | sim-world             |
| -------------- | ----------------- | --------------------- |
| Primary domain | Game engine       | World simulation      |
| Event sourcing | Optional (replay) | Core architecture     |
| ECS usage      | Heavy (gameplay)  | Moderate (simulation) |
| Storage        | LiteDB plugin     | ArangoDB + graph      |
| Time model     | Frame-based       | Canonical ticks       |

---

## 6. Open Questions

1. **PluginArchi dependency**: Is sim-world fully using PluginArchi or maintaining a parallel plugin system?

2. **Event sourcing priority**: Should Phase 2 (event store) be elevated before domain slices?

3. **ECS migration**: Should existing ECS systems in `SimWorld.Ecs` be moved to domain plugins immediately or incrementally?

4. **Storage generator adoption**: Should RFC-023 generator be applied to existing repositories in Phase 1?

---

## 7. Recommendations

1. **Start with Phase 1** - Complete the service architecture foundation before adding more domains

2. **Use Settlement as template** - It's 80% complete and demonstrates the full pattern

3. **Prioritize event sourcing** - RFC-002 is foundational for traceability goals

4. **Incremental migration** - Move ECS systems to domain plugins as each slice is completed

---

_This plan is based on review of 23 RFCs, current codebase structure, and comparison with mung-bean architecture patterns._
