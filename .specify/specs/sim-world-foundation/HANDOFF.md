# Implementation Handoff: Sim-World Foundation

**Feature**: Sim-World Foundation (RFC-001 Implementation)
**Status**: Planning Complete → Ready for Implementation
**Estimated Effort**: 3-4 weeks
**Total Tasks**: 35

---

## 🎯 What This Feature Does

This feature implements the **foundational infrastructure** for Sim-World based on RFC-001:

- ✅ Event sourcing with SHA256 hash-chained events
- ✅ Canonical time system (ticks before calendars)
- ✅ Arch ECS infrastructure for simulation
- ✅ ArangoDB integration for graph storage
- ✅ World creation with genesis events
- ✅ Deterministic replay from event stream

This is **Phase 1** of the Sim-World migration from Build-World. Domain layers (geology, language, species, etc.) will be built on top of this foundation.

---

## 📂 Planning Artifacts (All Complete)

### 1. Specification: `spec.md`

**What it contains**:

- Feature overview and rationale
- 6 user stories with acceptance criteria
- Functional & non-functional requirements
- Event definitions (Genesis, EpochStart, PhaseTransition)
- Success metrics and testing strategy
- Sim-World integration details

**Read this first** to understand WHAT we're building and WHY.

---

### 2. Implementation Plan: `plan.md`

**What it contains**:

- 8 implementation phases
- Technical architecture overview
- Component breakdown (6 major components)
- Data models (events, entities, components)
- ECS architecture patterns
- Integration point diagrams
- Testing strategy (unit, integration, oracle)
- File structure and organization
- Risks and mitigations

**Read this second** to understand HOW to build it.

---

### 3. Task Breakdown: `tasks.md`

**What it contains**:

- 35 detailed tasks organized into 8 phases
- Each task has:
  - Priority, complexity, dependencies
  - Detailed description
  - Acceptance criteria (checkboxes ✓)
  - Files to create
  - Testing requirements

**This is your work queue** - execute tasks 1-35 in order.

---

## 🚀 Getting Started

### Step 1: Read the Context

**Required Reading** (in this order):

1. `.specify/memory/constitution.md` - Project principles
2. `docs/rfcs/001-sim-world-architecture.md` - Architecture RFC
3. `docs/rfcs/002-event-sourcing-hash-chain.md` - Event sourcing details
4. `spec.md` - Feature specification (this feature)
5. `plan.md` - Implementation plan (this feature)

**Estimated Reading Time**: 1-2 hours

---

### Step 2: Set Up Development Environment

**Prerequisites**:

- .NET 9 SDK installed
- Docker Desktop (for ArangoDB)
- Python 3.8+ (for pre-commit hooks)
- Tailscale (for Mac Mini connectivity)
- Git

**Infrastructure**:

- ArangoDB runs on Mac Mini (juis-mac-mini:8529)
- Credentials: root/simworld_dev
- See `docs/INFRASTRUCTURE_SETUP.md` for details

**Verify Setup**:

```bash
# Check .NET version
dotnet --version  # Should be 9.x

# Check Docker
docker --version

# Check ArangoDB connectivity
ping juis-mac-mini
curl http://juis-mac-mini:8529/_api/version
```

---

### Step 3: Start Implementing

**Follow this workflow**:

1. **Open** `tasks.md`
2. **Find** the next pending task (Task 1 if starting fresh)
3. **Read** the task description and acceptance criteria
4. **Implement** according to plan.md
5. **Test** as specified in the task
6. **Mark complete** (change ❌ to ✅ in tasks.md)
7. **Commit** with conventional commit message
8. **Repeat** for next task

---

### Step 4: Follow the Task Order

**IMPORTANT**: Tasks have dependencies. Follow this order:

#### Phase 1: Schemas & Contracts (Tasks 1-10)

Start here. These are the foundation contracts.

#### Phase 2: Event Store (Tasks 11-16)

Depends on Phase 1 completing.

#### Phase 3: Canonical Time (Tasks 17-18)

Can run parallel to Phase 2.

#### Phase 4: ArangoDB (Tasks 19-23)

Depends on Phase 1 and 2.

#### Phase 5: ECS (Tasks 24-28)

Depends on Phase 1 and 3.

#### Phase 6: World Service (Tasks 29-30)

Depends on Phases 2, 4.

#### Phase 7: Projectors & Replay (Tasks 31-34)

Depends on Phase 6.

#### Phase 8: Testing & Documentation (Task 35)

Depends on all previous phases.

---

## ⚠️ Critical Rules (From Constitution)

### Event Sourcing Rules

1. **Hash Chain Integrity**:

   - Every event MUST have correct `previousHash` and `hash`
   - Genesis events have `previousHash = null`
   - Use canonical JSON (sorted keys) for hashing
   - Use SHA256 from System.Security.Cryptography

2. **Determinism**:

   - NO `DateTime.Now` in events
   - NO `Random()` without seeded from world seed
   - Same seed + events = same world (always)

3. **Event Structure**:
   - All events are immutable records
   - Include `schemaVersion` for future migrations
   - Follow naming: `ActionPastTense` (PlateUplift, SoundShift)

---

### ECS Architecture Rules

1. **Components**:

   - MUST be structs (value types)
   - Data only - NO methods
   - Keep small (< 64 bytes ideal)

2. **Systems**:

   - Behavior only - query components
   - NEVER write directly to ArangoDB
   - Always emit events through domain service

3. **Data Flow**:
   ```
   ECS System → Domain Service → EventStore → Repository → ArangoDB
   ```

---

### Contracts vs Plugins

1. **Contracts** (`project/contracts/`):

   - Interfaces and models ONLY
   - NO behavior
   - NO external dependencies (except System.\*)
   - Example: `IEventStore`, `WorldEvent`

2. **Plugins** (`project/plugins/`):
   - Implementations
   - HAS behavior
   - CAN have external dependencies
   - Example: `EventStore`, `ArangoDbContext`

---

### Code Quality Standards

1. **Testing**:

   - 80%+ unit test coverage (REQUIRED)
   - Integration tests for all repositories
   - Oracle tests for determinism

2. **Documentation**:

   - XML comments on all public APIs
   - Explain WHY, not just WHAT
   - Include `<example>` tags

3. **Pre-commit Hooks**:

   - Run before EVERY commit: `pre-commit run --all-files`
   - Must pass before creating PRs

4. **Naming Conventions**:
   - Interfaces: `IServiceName`
   - Records: `EntityName` (no suffix)
   - Components: `DataNameComponent`
   - Systems: `DomainEvolutionSystem`
   - Events: `ActionPastTense`

---

## 🧪 Testing Strategy

### Unit Tests (Required)

**Coverage Target**: 80%+

**What to test**:

- Event hash computation
- Hash chain linking
- Canonical JSON serialization
- Clock tick advancement
- Event significance policies

**Run tests**:

```bash
dotnet test
dotnet test --collect:"XPlat Code Coverage"
```

---

### Integration Tests (Required)

**Requires**: Docker Compose with ArangoDB

**What to test**:

- Event persistence to ArangoDB
- Event queries with indexes
- World creation end-to-end
- Repository operations

**Setup**:

```bash
docker compose up -d  # Start ArangoDB
dotnet test --filter Category=Integration
```

---

### Oracle Tests (Required)

**What to test**:

- Determinism: Same seed → same events
- Replay: Events → state reconstruction
- Hash integrity: 100k events verified

**Run oracle tests**:

```bash
dotnet test --filter Category=Oracle
```

---

## 📁 File Structure to Create

```
project/
├── schemas/
│   ├── world-event.schema.json          (Task 1)
│   └── world-parameters.schema.json     (Task 2)
│
├── contracts/
│   ├── SimWorld.Abstractions/           (Task 4)
│   │   ├── WorldEvent.cs                (Task 5)
│   │   ├── IEventStore.cs               (Task 6)
│   │   ├── IWorldRepository.cs          (Task 7)
│   │   ├── IEventSignificancePolicy.cs  (Task 16)
│   │   └── IProjector.cs                (Task 32)
│   │
│   └── SimWorld.Time/                   (Task 8)
│       ├── CanonicalTick.cs             (Task 9)
│       ├── ICanonicalClock.cs           (Task 10)
│       └── EpochMarker.cs               (Task 10)
│
├── plugins/
│   ├── SimWorld.EventSourcing/          (Task 11)
│   │   ├── EventStore.cs                (Task 14)
│   │   ├── HashComputer.cs              (Task 13)
│   │   ├── CanonicalJsonSerializer.cs   (Task 12)
│   │   └── HashChainVerifier.cs         (Task 15)
│   │
│   ├── SimWorld.Time.Runtime/           (Task 17)
│   │   └── CanonicalClock.cs            (Task 18)
│   │
│   ├── SimWorld.Storage.ArangoDB/       (Task 19)
│   │   ├── ArangoDbContext.cs           (Task 20)
│   │   └── Repositories/
│   │       ├── EventRepository.cs       (Task 22)
│   │       └── WorldRepository.cs       (Task 23)
│   │
│   ├── SimWorld.Ecs/                    (Task 24)
│   │   ├── SimulationWorld.cs           (Task 25)
│   │   ├── BaseSystem.cs                (Task 26)
│   │   ├── SystemScheduler.cs           (Task 27)
│   │   └── Components/                  (Task 28)
│   │       ├── TickComponent.cs
│   │       └── IdComponent.cs
│   │
│   ├── SimWorld.Core/                   (Task 29)
│   │   └── WorldService.cs              (Task 30)
│   │
│   └── SimWorld.Projectors/             (Task 31)
│       ├── WorldStateProjector.cs       (Task 33)
│       └── ReplayEngine.cs              (Task 34)
│
├── scripts/
│   └── arangodb/
│       └── create-collections.aql       (Task 21)
│
└── tests/
    ├── SimWorld.Tests.Unit/
    ├── SimWorld.Tests.Integration/
    └── SimWorld.Tests.Oracle/
```

---

## 🎯 Success Criteria

**Feature is complete when**:

1. ✅ All 35 tasks marked complete
2. ✅ All tests pass (unit, integration, oracle)
3. ✅ Test coverage >= 80%
4. ✅ Pre-commit hooks pass
5. ✅ No compiler warnings
6. ✅ XML documentation complete
7. ✅ README updated with examples

**Performance Targets**:

- Event append: < 10ms
- Hash verification: < 1 second for 100k events
- Event query: < 100ms for 10k events
- Replay: < 5 minutes for 1M events

---

## 🔧 Common Issues & Solutions

### Issue: Hash Chain Breaks

**Symptom**: VerifyIntegrity fails

**Solution**:

- Check canonical JSON uses sorted keys
- Verify previousHash is correctly set
- Ensure SHA256 computation is consistent

---

### Issue: Non-Deterministic Replay

**Symptom**: Same seed produces different events

**Solution**:

- Remove any `DateTime.Now` usage
- Seed all random with world seed + tick
- Check for hidden state in systems

---

### Issue: ArangoDB Connection Fails

**Symptom**: Integration tests fail to connect

**Solution**:

- Verify Docker Compose is running
- Check Tailscale connection to Mac Mini
- Verify credentials (root/simworld_dev)

---

### Issue: Test Coverage < 80%

**Symptom**: Coverage report shows gaps

**Solution**:

- Add tests for edge cases
- Test error paths
- Cover all public methods

---

## 📞 Resources & References

### Documentation

- **Spec-Kit Guide**: `docs/SPEC_KIT_GUIDE.md`
- **Constitution**: `.specify/memory/constitution.md`
- **Infrastructure Setup**: `docs/INFRASTRUCTURE_SETUP.md`
- **Pre-commit Setup**: `docs/PRE_COMMIT_SETUP.md`

### RFCs

- **RFC-001**: `docs/rfcs/001-sim-world-architecture.md`
- **RFC-002**: `docs/rfcs/002-event-sourcing-hash-chain.md`
- **RFC-004**: `docs/rfcs/004-canonical-time-primordial-language.md`

### External

- [Arch ECS](https://github.com/genaray/Arch)
- [ArangoDB Manual](https://www.arangodb.com/docs/)
- [ArangoDB C# Client](https://github.com/ra0o0f/arangoclient.net)

---

## 💡 Tips for Success

### 1. Start Small

- Begin with Phase 1 (schemas & contracts)
- Get these right before moving to implementations
- Contracts are the foundation - take time here

### 2. Test Early and Often

- Don't wait until the end to write tests
- Write tests as you implement
- Run tests frequently (after every file change)

### 3. Reference the Constitution

- Check `.specify/memory/constitution.md` when unsure
- Follow the anti-patterns section religiously
- Adhere to domain layer order

### 4. Use the Plan

- `plan.md` has all the technical details
- Refer to it for data models, architecture patterns
- Don't guess - the plan has the answers

### 5. Mark Progress

- Update `tasks.md` as you complete tasks
- Change ❌ to ✅ for completed tasks
- Add notes if you deviate from the plan

### 6. Ask Questions

- If something is unclear, check the spec first
- Then check the plan
- If still unclear, clarify before proceeding

---

## 🚨 Before You Start

### Checklist

- [ ] Read constitution (`.specify/memory/constitution.md`)
- [ ] Read RFC-001 (`docs/rfcs/001-sim-world-architecture.md`)
- [ ] Read RFC-002 (`docs/rfcs/002-event-sourcing-hash-chain.md`)
- [ ] Read spec.md (this feature)
- [ ] Read plan.md (this feature)
- [ ] Environment set up (.NET 9, Docker, ArangoDB accessible)
- [ ] Pre-commit hooks installed
- [ ] Understood the task flow (tasks.md)
- [ ] Understood the critical rules (above)

---

## 📊 Progress Tracking

**Current Status**: ⏳ Ready to Start

**Phase Progress**:

- [ ] Phase 1: Schemas & Contracts (Tasks 1-10)
- [ ] Phase 2: Event Store (Tasks 11-16)
- [ ] Phase 3: Canonical Time (Tasks 17-18)
- [ ] Phase 4: ArangoDB (Tasks 19-23)
- [ ] Phase 5: ECS (Tasks 24-28)
- [ ] Phase 6: World Service (Tasks 29-30)
- [ ] Phase 7: Projectors & Replay (Tasks 31-34)
- [ ] Phase 8: Testing & Documentation (Task 35)

**Update this as you progress!**

---

## 🎓 After Completion

When all tasks are complete:

1. **Store Learnings** using `/memory.add`:

   - Decisions made and rationale
   - Patterns that worked well
   - Gotchas encountered
   - Performance insights
   - Domain knowledge gained

2. **Update Documentation**:

   - Add examples to README
   - Document any deviations from plan
   - Update RFCs if architecture changed

3. **Create PR**:
   - Include link to spec.md
   - Summarize what was implemented
   - Note test coverage achieved
   - Mention any open questions

---

## 🏁 Ready to Begin!

**You have everything you need**:

- ✅ Complete specification (spec.md)
- ✅ Detailed implementation plan (plan.md)
- ✅ 35 tasks with acceptance criteria (tasks.md)
- ✅ Project principles (constitution.md)
- ✅ Architecture guidance (RFCs)
- ✅ This handoff document

**Next Action**: Open `tasks.md` and start with Task 1!

Good luck, and happy coding! 🚀

---

**Questions?** Refer to:

1. This handoff document
2. spec.md (requirements)
3. plan.md (technical details)
4. constitution.md (principles)
5. RFCs (architecture)
