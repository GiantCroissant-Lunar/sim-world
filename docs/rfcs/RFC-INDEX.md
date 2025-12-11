# RFC Cross-Reference & Dependency Map

## Overview

This document maps dependencies and relationships between all Sim-World RFCs to help navigate the architecture and understand implementation order.

---

## RFC Dependency Graph

```
                    ┌─────────────────────────────────────────────────────────────┐
                    │                     RFC-001                                  │
                    │             Architecture Overview                            │
                    └───────────────────────┬─────────────────────────────────────┘
                                            │
        ┌───────────────────────────────────┼───────────────────────────────────┐
        │                                   │                                   │
        ▼                                   ▼                                   ▼
┌───────────────┐                 ┌───────────────┐                   ┌───────────────┐
│   RFC-002     │                 │   RFC-004     │                   │   RFC-008     │
│ Event Sourcing│                 │ Canonical Time│                   │ Spatial Model │
│  Hash Chain   │                 │ Space, Prim.  │                   │ Region Topo.  │
└───────┬───────┘                 └───────┬───────┘                   └───────┬───────┘
        │                                 │                                   │
        │         ┌───────────────────────┼───────────────────────┐           │
        │         │                       │                       │           │
        ▼         ▼                       ▼                       ▼           ▼
┌───────────────────────┐       ┌───────────────┐       ┌───────────────────────┐
│      RFC-009          │       │   RFC-018     │       │      RFC-019          │
│ State Materialization │       │  Canonical    │       │  Region Polygon       │
│    & Snapshots        │       │  Constants    │       │  Specification        │
└───────────────────────┘       └───────────────┘       └───────────────────────┘
        │                                 │                       │
        │         ┌───────────────────────┴───────────────────────┤
        │         │                                               │
        ▼         ▼                                               ▼
┌───────────────────────────────────────────────────────────────────────────────┐
│                                 DOMAIN LAYERS                                  │
├───────────────┬───────────────┬───────────────┬───────────────┬───────────────┤
│   RFC-005     │   RFC-006     │   RFC-007     │   RFC-003     │   RFC-016     │
│   Geology &   │   Culture &   │   Species     │   Language    │   Tracery     │
│   Climate     │   Politics    │   Evolution   │   Evolution   │   Text Gen    │
└───────┬───────┴───────────────┴───────────────┴───────┬───────┴───────────────┘
        │                                               │
        │         ┌─────────────────────────────────────┘
        │         │
        ▼         ▼
┌───────────────────────┐       ┌───────────────┐       ┌───────────────────────┐
│      RFC-015          │       │   RFC-010     │       │      RFC-011          │
│  Temporal Terrain     │       │ Cross-Layer   │       │   Versioning &        │
│    Keyframes          │       │  Causality    │       │   Migration           │
└───────────────────────┘       └───────────────┘       └───────────────────────┘
                                        │
        ┌───────────────────────────────┴───────────────────────────────┐
        │                                                               │
        ▼                                                               ▼
┌───────────────────────┐                                     ┌───────────────────────┐
│      RFC-012          │                                     │      RFC-020          │
│   ECS Architecture    │                                     │   World Creation      │
│    Multi-World        │                                     │     Pipeline          │
└───────┬───────────────┘                                     └───────────────────────┘
        │
        │         ┌─────────────────────────────────────────────────────┐
        │         │                                                     │
        ▼         ▼                                                     ▼
┌───────────────────────┐       ┌───────────────┐       ┌───────────────────────┐
│      RFC-013          │       │   RFC-014     │       │      RFC-017          │
│   WebGPU Compute      │       │ Avalonia Host │       │   TimescaleDB         │
│     Pipeline          │       │ Dev Inspector │       │    Telemetry          │
└───────────────────────┘       └───────────────┘       └───────────────────────┘
```

---

## Dependency Matrix

| RFC     | Depends On                                                             |
| ------- | ---------------------------------------------------------------------- |
| RFC-001 | (Foundation)                                                           |
| RFC-002 | RFC-001                                                                |
| RFC-003 | RFC-001, RFC-002                                                       |
| RFC-004 | RFC-001, RFC-002                                                       |
| RFC-005 | RFC-001, RFC-002, RFC-004                                              |
| RFC-006 | RFC-001, RFC-002, RFC-004, RFC-005                                     |
| RFC-007 | RFC-001, RFC-002, RFC-004                                              |
| RFC-008 | RFC-001, RFC-002, RFC-004, RFC-005                                     |
| RFC-009 | RFC-001, RFC-002, RFC-004, RFC-008, RFC-010, RFC-011                   |
| RFC-010 | RFC-001, RFC-002, RFC-005, RFC-006, RFC-007                            |
| RFC-011 | RFC-001, RFC-002                                                       |
| RFC-012 | RFC-001, RFC-008                                                       |
| RFC-013 | RFC-001, RFC-012                                                       |
| RFC-014 | RFC-001, RFC-002, RFC-004, RFC-009, RFC-012                            |
| RFC-015 | RFC-001, RFC-002, RFC-004, RFC-005, RFC-009, RFC-012, RFC-013          |
| RFC-016 | RFC-003, RFC-006                                                       |
| RFC-017 | RFC-001, RFC-002, RFC-009                                              |
| RFC-018 | RFC-004                                                                |
| RFC-019 | RFC-004, RFC-008, RFC-014                                              |
| RFC-020 | RFC-001, RFC-002, RFC-004, RFC-005, RFC-008, RFC-012, RFC-015, RFC-018 |
| RFC-021 | RFC-001, RFC-002, RFC-011                                              |
| RFC-022 | RFC-001, RFC-002, RFC-005, RFC-008, RFC-012, RFC-021                   |

---

## Implementation Tiers

### Tier 1: Foundation (Implement First)

These RFCs form the core and must be implemented first:

| RFC     | Title                                  | Priority    |
| ------- | -------------------------------------- | ----------- |
| RFC-001 | Architecture Overview                  | 🔴 Critical |
| RFC-002 | Event Sourcing & Hash Chain            | 🔴 Critical |
| RFC-004 | Canonical Time, Space, Primordial      | 🔴 Critical |
| RFC-018 | Canonical Constants & Defaults         | 🔴 Critical |
| RFC-011 | Versioning & Migration                 | 🔴 Critical |
| RFC-021 | Schema-Driven Domain Models & Mapperly | 🔴 Critical |

### Tier 2: Spatial & Physical (Implement Second)

| RFC     | Title                           | Priority    |
| ------- | ------------------------------- | ----------- |
| RFC-008 | Spatial Model & Region Topology | 🔴 Critical |
| RFC-019 | Region Polygon Specification    | 🟠 High     |
| RFC-005 | Geology & Climate               | 🔴 Critical |
| RFC-012 | ECS Architecture & Multi-World  | 🔴 Critical |
| RFC-013 | WebGPU Compute Pipeline         | 🟠 High     |
| RFC-015 | Temporal Terrain Keyframes      | 🟠 High     |

### Tier 3: Domain Layers (Implement Third)

| RFC     | Title                 | Priority |
| ------- | --------------------- | -------- |
| RFC-007 | Species Evolution     | 🟠 High  |
| RFC-003 | Language Evolution    | 🟠 High  |
| RFC-006 | Culture & Politics    | 🟠 High  |
| RFC-010 | Cross-Layer Causality | 🟠 High  |

### Tier 4: Integration & Tools (Implement Fourth)

| RFC     | Title                             | Priority |
| ------- | --------------------------------- | -------- |
| RFC-009 | State Materialization & Snapshots | 🟠 High  |
| RFC-014 | Avalonia Desktop Host             | 🟠 High  |
| RFC-020 | World Creation Pipeline           | 🟠 High  |

### Tier 5: Enhancement (Implement Last)

| RFC     | Title                   | Priority  |
| ------- | ----------------------- | --------- |
| RFC-016 | Tracery Text Generation | 🟡 Medium |
| RFC-017 | TimescaleDB Telemetry   | 🟡 Medium |

---

## Recommended Implementation Roadmap

Based on the review analysis and RFC dependencies, here's a suggested implementation sequence:

### Sprint 1: Core Runtime (Weeks 1-2)

**Goal**: Event sourcing backbone

| Task            | RFCs             | Deliverables                                                          |
| --------------- | ---------------- | --------------------------------------------------------------------- |
| Event store     | RFC-002          | `IEventStore`, hash chain, ArangoDB collections                       |
| Canonical types | RFC-004, RFC-018 | `CanonicalTick`, `CanonicalLength`, `CanonicalScale`, `EarthDefaults` |
| Versioning      | RFC-011          | Schema versioning, migration framework                                |

### Sprint 2: Spatial Foundation (Weeks 3-4)

**Goal**: Region graph and geometry

| Task               | RFCs             | Deliverables                                          |
| ------------------ | ---------------- | ----------------------------------------------------- |
| Region model       | RFC-008, RFC-019 | `Region`, `RegionBoundary`, polygon validation        |
| Voronoi generation | RFC-008          | Hierarchical subdivision, L0 plates                   |
| ECS setup          | RFC-012          | Multi-world architecture, Physical/Eco/Socio-Cultural |

### Sprint 3: Physical World (Weeks 5-6)

**Goal**: Terrain and geology

| Task          | RFCs             | Deliverables                            |
| ------------- | ---------------- | --------------------------------------- |
| Heightfield   | RFC-005, RFC-015 | GPU heightfield, terrain keyframes      |
| GPU compute   | RFC-013          | WebGPU pipeline, erosion simulation     |
| Climate zones | RFC-005          | Temperature, rainfall, biome assignment |

### Sprint 4: Dev Inspector (Weeks 7-8)

**Goal**: Visualization and debugging

| Task          | RFCs             | Deliverables                         |
| ------------- | ---------------- | ------------------------------------ |
| Avalonia host | RFC-014          | `IWorldStateReader`, fake data stubs |
| Map rendering | RFC-014, RFC-019 | Region polygons, layer overlays      |
| Timeline      | RFC-014          | Tick scrubber, event markers         |

### Sprint 5: World Creation (Weeks 9-10)

**Goal**: End-to-end world bootstrap

| Task       | RFCs             | Deliverables                         |
| ---------- | ---------------- | ------------------------------------ |
| Pipeline   | RFC-020          | `IWorldCreationPipeline`, presets    |
| Genesis    | RFC-002, RFC-020 | Genesis event, primordial vocabulary |
| Validation | RFC-020          | World readiness checks               |

### Sprint 6: Domain Layers (Weeks 11-14)

**Goal**: Species, language, culture

| Task      | RFCs    | Deliverables                           |
| --------- | ------- | -------------------------------------- |
| Species   | RFC-007 | Speciation events, population tracking |
| Language  | RFC-003 | Sound changes, lexemes, scripts        |
| Culture   | RFC-006 | Settlements, states, borders           |
| Causality | RFC-010 | Chain propagation, rule engine         |

### Sprint 7: Materialization (Weeks 15-16)

**Goal**: Query-ready state

| Task        | RFCs    | Deliverables                     |
| ----------- | ------- | -------------------------------- |
| Projectors  | RFC-009 | Per-domain projectors, snapshots |
| Time travel | RFC-009 | State reconstruction at any tick |
| Real data   | RFC-014 | Connect Avalonia to projectors   |

### Sprint 8: Polish (Weeks 17+)

**Goal**: Analytics and text generation

| Task          | RFCs    | Deliverables                        |
| ------------- | ------- | ----------------------------------- |
| Telemetry     | RFC-017 | TimescaleDB metrics, dashboards     |
| Tracery       | RFC-016 | Grammar-based text from world state |
| Documentation | All     | API docs, examples                  |

---

## Cross-RFC Issues Resolved

These cross-RFC issues (identified in the review) are now addressed:

| Issue                                  | Resolution                                                                 |
| -------------------------------------- | -------------------------------------------------------------------------- |
| ⚠️ Canonical Units undefined           | **RFC-018** defines Earth-scale defaults, conversion functions             |
| ⚠️ Terrain Source logic duplicated     | RFC-005 references RFC-015 for keyframed mode                              |
| ⚠️ IWorldStateReader needs multi-world | **RFC-014** extended with ECS domain introspection                         |
| ⚠️ Tracery needs language data         | RFC-016 depends on RFC-003 language bootstrap                              |
| ⚠️ Region polygon constraints missing  | **RFC-019** + RFC-008 §3.2 define winding, simplicity, validation          |
| ⚠️ No standard IDs                     | RFC-001 Appendix B defines ID conventions                                  |
| ⚠️ No world creation pipeline          | **RFC-020** defines end-to-end bootstrap                                   |
| ⚠️ Earth-like defaults missing         | **RFC-004 §2.7.6a** + **RFC-018** provide quick reference + full constants |

---

## RFC Categories

### Core Architecture

- RFC-001: Architecture Overview
- RFC-002: Event Sourcing & Hash Chain
- RFC-011: Versioning & Migration
- RFC-021: Schema-Driven Domain Models & Mapperly

### Project Organization

- RFC-022: Domain-Sliced Project Organization (Contracts, Plugins, ECS) – see also `022-domain-sliced-project-organization-migration-plan.md` for migration status

### Time & Space

- RFC-004: Canonical Time, Space, Primordial Language
- RFC-018: Canonical Constants & Earth-Scale Defaults
- RFC-008: Spatial Model & Region Topology
- RFC-019: Region Polygon Specification

### Physical Simulation

- RFC-005: Traceable Geology & Climate
- RFC-012: ECS Architecture & Multi-World
- RFC-013: WebGPU Compute Pipeline
- RFC-015: Temporal Terrain Keyframes

### Domain Evolution

- RFC-003: Multi-Script Language Evolution
- RFC-006: Traceable Culture & Politics
- RFC-007: Traceable Species Evolution
- RFC-010: Cross-Layer Causality

### State & Persistence

- RFC-009: World State Materialization & Snapshots
- RFC-017: TimescaleDB Telemetry

### Tools & UI

- RFC-014: Avalonia Desktop Host & Dev Inspector
- RFC-016: Tracery Text Generation
- RFC-020: World Creation Pipeline

---

## Quick Navigation

| If you need to...                   | Read...          |
| ----------------------------------- | ---------------- |
| Understand the overall architecture | RFC-001          |
| Learn how events work               | RFC-002          |
| Understand time and space units     | RFC-004, RFC-018 |
| Set up domain models and mappers    | RFC-021          |
| Work with regions                   | RFC-008, RFC-019 |
| Implement terrain                   | RFC-005, RFC-015 |
| Build languages                     | RFC-003, RFC-004 |
| Create species                      | RFC-007          |
| Develop cultures                    | RFC-006          |
| Understand causality                | RFC-010          |
| Set up ECS worlds                   | RFC-012          |
| Implement GPU compute               | RFC-013          |
| Build the desktop UI                | RFC-014          |
| Create a new world                  | RFC-020          |
| Add telemetry                       | RFC-017          |

---

_Last updated: 2024-12-03_
