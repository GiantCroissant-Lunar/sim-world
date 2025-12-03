# Spec-Kit Guide for Sim-World

**Spec-Driven Development with Memory Integration**

---

## Table of Contents

1. [What is Spec-Kit?](#what-is-spec-kit)
2. [Setup Overview](#setup-overview)
3. [Core Workflow](#core-workflow)
4. [Memory Integration](#memory-integration)
5. [Available Commands](#available-commands)
6. [Example Workflow](#example-workflow)
7. [Best Practices](#best-practices)
8. [Templates](#templates)

---

## What is Spec-Kit?

Spec-Kit is a **Spec-Driven Development** methodology where specifications become executable and directly generate working implementations. Instead of writing code first, you:

1. Define specifications (what you want)
2. Create technical plans (how to build it)
3. Generate actionable tasks (step-by-step)
4. Implement with guidance (execute tasks)

This is especially valuable for complex projects like Sim-World where architectural consistency and traceability are critical.

### Key Benefits

- **Consistency**: All features follow the same development process
- **Documentation**: Specs, plans, and tasks are automatically documented
- **AI-Friendly**: Clear structure for AI agents to follow
- **Learning Loop**: Memory integration captures and shares knowledge
- **Quality**: Built-in analysis and checklist tools

---

## Setup Overview

### Directory Structure

```
sim-world/
├── .specify/                           # Spec-Kit configuration
│   ├── memory/
│   │   └── constitution.md             # Project principles (already created)
│   ├── specs/
│   │   └── [feature-name]/             # Per-feature specs
│   │       ├── spec.md                 # Requirements
│   │       ├── plan.md                 # Implementation plan
│   │       ├── tasks.md                # Task breakdown
│   │       ├── clarifications.md       # (Optional) Resolved ambiguities
│   │       ├── analysis.md             # (Optional) Consistency analysis
│   │       └── checklist.md            # (Optional) Quality checklist
│   ├── templates/                      # Templates for new specs
│   │   ├── spec-template.md
│   │   ├── plan-template.md
│   │   └── tasks-template.md
│   └── README.md                       # Spec-Kit documentation
│
└── .claude/
    └── commands/                       # Slash commands (10 total)
        ├── speckit.constitution.md     # 1. Define principles
        ├── speckit.specify.md          # 2. Define requirements
        ├── speckit.plan.md             # 3. Create plans
        ├── speckit.tasks.md            # 4. Generate tasks
        ├── speckit.implement.md        # 5. Execute tasks
        ├── speckit.clarify.md          # 6. Clarify ambiguities
        ├── speckit.analyze.md          # 7. Analyze consistency
        ├── speckit.checklist.md        # 8. Quality checklists
        ├── memory.search.md            # 9. Search memory
        └── memory.add.md               # 10. Store learnings
```

### What's Already Done

✅ Constitution created based on RFCs (event sourcing, ECS, graph-native, etc.)
✅ 8 spec-kit slash commands configured for Sim-World
✅ 2 memory integration commands (search/add)
✅ Templates for specs, plans, and tasks
✅ Documentation (this file)

---

## Core Workflow

### The 5-Phase Process

```
1. Constitution → 2. Specify → 3. Plan → 4. Tasks → 5. Implement
     (Once)        (Per Feature) (Per Feature) (Per Feature) (Per Feature)
```

#### Phase 1: Constitution (`/speckit.constitution`)

**Run Once** - Define project-wide principles and guidelines.

**Output**: `.specify/memory/constitution.md`

**Already Done**: ✅ Based on RFCs 001-011

---

#### Phase 2: Specify (`/speckit.specify`)

**Per Feature** - Define WHAT you want to build.

**Includes**:

- Feature overview
- Functional & non-functional requirements
- User stories with acceptance criteria
- Success criteria
- Out of scope items

**Output**: `.specify/specs/[feature-name]/spec.md`

**💡 Memory Tip**: Start with `/memory.search` to find similar features

---

#### Phase 3: Plan (`/speckit.plan`)

**Per Feature** - Define HOW to build it.

**Includes**:

- Technical approach and architecture
- Implementation phases
- Data models (events, entities, graph relationships)
- ECS architecture (components, systems)
- Integration points
- Testing strategy

**Output**: `.specify/specs/[feature-name]/plan.md`

---

#### Phase 4: Tasks (`/speckit.tasks`)

**Per Feature** - Break down into actionable steps.

**Includes**:

- Concrete tasks with priorities
- Dependencies between tasks
- Acceptance criteria per task
- Files to create/modify
- Testing requirements

**Output**: `.specify/specs/[feature-name]/tasks.md`

---

#### Phase 5: Implement (`/speckit.implement`)

**Per Feature** - Execute tasks and build the feature.

**Process**:

1. Read task from tasks.md
2. Verify dependencies
3. Implement according to plan
4. Test against acceptance criteria
5. Mark complete in tasks.md
6. Repeat for next task

**Output**: Working, tested code

**💡 Memory Tip**: Finish with `/memory.add` to store what you learned

---

### Optional Quality Commands

Use these anytime during the workflow:

- **`/speckit.clarify`** - Identify and resolve ambiguities
- **`/speckit.analyze`** - Check consistency across spec/plan/tasks
- **`/speckit.checklist`** - Generate quality validation checklist

---

## Memory Integration

Spec-Kit integrates with **supermemory** to create a learning loop.

### Two Commands

#### `/memory.search` - Learn from the Past

**When**: Before starting work (especially before `/speckit.specify`)

**What it does**: Searches supermemory for relevant context

**Example queries**:

```
"event sourcing patterns"
"hash chain implementation gotchas"
"ArangoDB graph traversal performance"
"ECS system architecture"
"language evolution design decisions"
```

**Returns**: Past decisions, patterns, gotchas, code examples

---

#### `/memory.add` - Share Your Learnings

**When**: After finishing work (especially after `/speckit.implement`)

**What it does**: Stores decisions, patterns, gotchas to supermemory

**Recommended Format**:

```
[DECISION] What you decided and why
[PATTERN] Solution that worked well
[GOTCHA] Pitfall to avoid
[INSIGHT] Knowledge gained
[CODE] Reusable code pattern
[DOMAIN] Domain knowledge learned
```

**Use hashtags for searchability**:

```
#domain (geology, language, species, etc.)
#technical (ecs, events, arangodb, etc.)
#type (architecture, pattern, gotcha, etc.)
```

**Example**:

```
[GOTCHA] ECS systems must NEVER write directly to ArangoDB.
Always go through: System → DomainService → EventStore → Repository → ArangoDB.
Direct writes break event sourcing.
#ecs #events #architecture #gotcha
```

---

### Memory-Enhanced Workflow

```
                    ┌─ /memory.search ─┐
                    ↓                   │
    Specify → Plan → Tasks → Implement →
                                        │
                                        ↓
                                 /memory.add
```

**Learning Loop**: Each feature makes the next one easier by building institutional knowledge!

---

## Available Commands

### Core Spec-Kit Commands (8)

| Command                 | Purpose                    | Output                                       |
| ----------------------- | -------------------------- | -------------------------------------------- |
| `/speckit.constitution` | Define project principles  | `.specify/memory/constitution.md`            |
| `/speckit.specify`      | Define requirements        | `.specify/specs/[feature]/spec.md`           |
| `/speckit.plan`         | Create implementation plan | `.specify/specs/[feature]/plan.md`           |
| `/speckit.tasks`        | Generate task breakdown    | `.specify/specs/[feature]/tasks.md`          |
| `/speckit.implement`    | Execute tasks              | Working code                                 |
| `/speckit.clarify`      | Resolve ambiguities        | `.specify/specs/[feature]/clarifications.md` |
| `/speckit.analyze`      | Check consistency          | `.specify/specs/[feature]/analysis.md`       |
| `/speckit.checklist`    | Quality validation         | `.specify/specs/[feature]/checklist.md`      |

### Memory Commands (2)

| Command          | Purpose                     | Uses                        |
| ---------------- | --------------------------- | --------------------------- |
| `/memory.search` | Search for relevant context | supermemory `search` API    |
| `/memory.add`    | Store learnings             | supermemory `addMemory` API |

---

## Example Workflow

### Scenario: Implementing "Plate Collision Event Emission"

#### Step 1: Search for Context

```bash
/memory.search
Query: "geology events hash chain"
```

_Finds_: Past decisions about event significance policies, hash chain gotchas

---

#### Step 2: Create Specification

```bash
/speckit.specify
```

**Creates**: `.specify/specs/plate-collision-events/spec.md`

**Contains**:

- Feature: Emit events when tectonic plates collide
- Requirements: Track collision intensity, affected regions, geological effects
- User Stories: "As a simulation, I want collision events so that mountain formation is traceable"
- Success: Can trace mountain formation back to plate collision events

---

#### Step 3: Create Implementation Plan

```bash
/speckit.plan
```

**Creates**: `.specify/specs/plate-collision-events/plan.md`

**Contains**:

- Technical approach: Add `PlateCollisionEvent` to event schema
- Components: `PlateComponent`, `CollisionComponent`
- System: `GeologyCollisionSystem`
- Event payload: collision point, intensity, affected plates
- Integration: Event store → ArangoDB

---

#### Step 4: Generate Tasks

```bash
/speckit.tasks
```

**Creates**: `.specify/specs/plate-collision-events/tasks.md`

**Contains**:

- Task 1: Create PlateCollisionEvent JSON schema
- Task 2: Define PlateComponent and CollisionComponent
- Task 3: Implement GeologyCollisionSystem
- Task 4: Add collision significance policy
- Task 5: Write unit tests
- Task 6: Write integration tests
- Task 7: Write oracle test for determinism

---

#### Step 5: Implement (Another Agent)

```bash
/speckit.implement
```

_Agent executes all tasks, creates code, runs tests_

---

#### Step 6: Store Learnings

```bash
/memory.add
```

**Store**:

```
[PATTERN] Plate collision detection uses Voronoi edge intersection
checks with distance threshold. Efficient for large plate counts.
#geology #pattern #performance

[GOTCHA] Collision intensity must be deterministic - use seeded random
based on plate IDs, not random state. Otherwise replay fails.
#events #determinism #gotcha

[INSIGHT] Significance policy for collisions: only emit if intensity > 0.5
AND time since last collision > 1000 ticks. Prevents event spam.
#geology #events #policy
```

---

## Best Practices

### 1. Always Start with Memory Search

Before specifying a new feature:

```bash
/memory.search "similar features in [domain]"
```

This prevents reinventing wheels and leverages past learnings.

---

### 2. Use Templates

Copy from `.specify/templates/` when creating new specs:

```bash
cp .specify/templates/spec-template.md .specify/specs/my-feature/spec.md
```

---

### 3. Keep Specs Focused

- **Specify**: Focus on WHAT, not HOW
- **Plan**: Focus on HOW, not implementation details
- **Tasks**: Focus on concrete steps

---

### 4. Reference the Constitution

Always check `.specify/memory/constitution.md` for:

- Core principles (event sourcing, ECS, graph-native)
- Anti-patterns to avoid
- Architectural rules
- Domain layer order

---

### 5. Tag Memories Consistently

Use consistent prefixes and hashtags:

- Prefixes: `[DECISION]`, `[PATTERN]`, `[GOTCHA]`, `[INSIGHT]`, `[CODE]`, `[DOMAIN]`
- Domain tags: `#geology`, `#language`, `#species`, `#culture`, etc.
- Tech tags: `#ecs`, `#events`, `#arangodb`, `#hash-chain`, etc.

---

### 6. Run Quality Commands

Before marking implementation complete:

```bash
/speckit.analyze    # Check consistency
/speckit.checklist  # Validate quality
```

---

### 7. Store Even Small Learnings

Don't wait for "big insights". Store:

- "This didn't work because..."
- "I tried X but Y was better because..."
- "Watch out for Z when doing W"

Future you will thank past you!

---

## Templates

### Spec Template Location

`.specify/templates/spec-template.md`

**Sections**:

1. Feature Overview
2. Requirements (functional, non-functional, constraints)
3. User Stories
4. Success Criteria
5. Sim-World Integration (events, graph, domain layer)
6. Edge Cases
7. Out of Scope
8. Dependencies
9. Testing Strategy

---

### Plan Template Location

`.specify/templates/plan-template.md`

**Sections**:

1. Technical Approach
2. Implementation Phases
3. Data Models (events, entities, graph)
4. ECS Architecture (components, systems)
5. Integration Points
6. Testing Strategy
7. File Structure
8. Risks & Mitigations
9. Performance Considerations
10. Migration Strategy

---

### Tasks Template Location

`.specify/templates/tasks-template.md`

**Format per task**:

- Priority: High/Medium/Low
- Complexity: Simple/Medium/Complex
- Dependencies: Other tasks
- Estimated Effort: Small/Medium/Large
- Description
- Acceptance Criteria (checklist)
- Files to Create/Modify
- Testing Requirements

---

## Sim-World Specific Guidance

### Event Sourcing Checklist

When working with events, ensure:

- [ ] Event has JSON schema in `project/schemas/`
- [ ] Event payload is deterministic (no timestamps, no random without seed)
- [ ] Hash computation uses sorted keys (`CanonicalJson.Serialize()`)
- [ ] Previous hash is correctly referenced
- [ ] Significance policy prevents spam
- [ ] Event type follows naming: `ActionPastTense` (e.g., `PlateCollision`)

---

### ECS Architecture Rules

- [ ] Components are data-only (structs, no methods)
- [ ] Systems query components with `QueryDescription`
- [ ] Systems NEVER write directly to ArangoDB
- [ ] Systems emit events via domain services
- [ ] Query patterns are efficient (use `.WithAll<>` upfront)

---

### Graph Database Checklist

- [ ] Collections created in ArangoDB
- [ ] Edge relationships defined
- [ ] Indexes planned for queries (especially `_from`/`_to` on edges)
- [ ] AQL queries tested
- [ ] Graph traversals optimized

---

### Domain Layer Order (Canonical)

Events flow **downward** only:

1. World → 2. Spatial → 3. Geology → 4. Climate → 5. Hydrology
2. Species → 7. Culture → 8. Settlement → 9. Political → 10. Language

**Rule**: Language events cannot cause Geology events (no upward causality).

---

## Troubleshooting

### "I don't know where to start"

→ Run `/speckit.constitution` to review principles, then `/speckit.specify`

---

### "My spec/plan/tasks are inconsistent"

→ Run `/speckit.analyze` to find gaps

---

### "I have ambiguous requirements"

→ Run `/speckit.clarify` to identify and resolve them

---

### "I forgot how we solved X before"

→ Run `/memory.search "X"` to find past solutions

---

### "I want to validate quality before committing"

→ Run `/speckit.checklist` to generate validation checklist

---

## Quick Reference

### Start a New Feature

```bash
# 1. Search for similar work
/memory.search "similar to [feature]"

# 2. Create specification
/speckit.specify

# 3. Create plan
/speckit.plan

# 4. Generate tasks
/speckit.tasks

# 5. (Optional) Clarify ambiguities
/speckit.clarify

# 6. (Optional) Analyze consistency
/speckit.analyze

# 7. (Optional) Generate checklist
/speckit.checklist

# 8. Implement
/speckit.implement

# 9. Store learnings
/memory.add
```

---

### Review Existing Feature

```bash
# Check what exists
ls .specify/specs/

# Read the spec
cat .specify/specs/[feature]/spec.md

# Read the plan
cat .specify/specs/[feature]/plan.md

# Check task progress
cat .specify/specs/[feature]/tasks.md
```

---

## Resources

### Documentation

- **This Guide**: `docs/SPEC_KIT_GUIDE.md`
- **Spec-Kit README**: `.specify/README.md`
- **Constitution**: `.specify/memory/constitution.md`

### RFCs

- [RFC-001: Architecture](rfcs/001-sim-world-architecture.md)
- [RFC-002: Event Sourcing](rfcs/002-event-sourcing-hash-chain.md)
- Other RFCs in `docs/rfcs/`

### External

- [GitHub Spec-Kit](https://github.com/github/spec-kit)
- [Arch ECS](https://github.com/genaray/Arch)
- [ArangoDB Manual](https://www.arangodb.com/docs/)

---

## Summary

Spec-Kit provides a **structured, repeatable process** for developing features in Sim-World:

1. **Constitution** defines principles once
2. **Specify** what you want (requirements)
3. **Plan** how to build it (architecture)
4. **Tasks** break it down (actionable steps)
5. **Implement** execute the tasks
6. **Memory** captures learnings for next time

With **memory integration**, each feature makes the next one easier by building institutional knowledge.

**Happy spec-driven development!** 🎯
