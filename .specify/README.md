# Spec-Kit Setup for Sim-World

This directory contains the Spec-Kit configuration for the Sim-World project, enabling Spec-Driven Development workflow.

## Directory Structure

```
.specify/
├── memory/
│   └── constitution.md          # Project governing principles
├── specs/
│   └── [feature-name]/          # Per-feature specifications
│       ├── spec.md              # Requirements and user stories
│       ├── plan.md              # Technical implementation plan
│       ├── tasks.md             # Actionable task breakdown
│       ├── clarifications.md    # Ambiguity resolutions
│       ├── analysis.md          # Consistency analysis
│       └── checklist.md         # Quality validation checklist
└── templates/
    ├── spec-template.md         # Template for new specs
    ├── plan-template.md         # Template for new plans
    └── tasks-template.md        # Template for new task lists
```

## Spec-Kit Workflow

Spec-Kit implements a structured development workflow:

### 1. Constitution (`/speckit.constitution`)

Define project principles and development guidelines. This is the foundation for all decisions.

**Output**: `.specify/memory/constitution.md`

### 2. Specify (`/speckit.specify`)

Describe what you want to build - requirements, user stories, success criteria.

**Output**: `.specify/specs/[feature-name]/spec.md`

### 3. Plan (`/speckit.plan`)

Create technical implementation plans with architecture, data models, and integration points.

**Output**: `.specify/specs/[feature-name]/plan.md`

### 4. Tasks (`/speckit.tasks`)

Generate actionable task lists that break down the plan into concrete steps.

**Output**: `.specify/specs/[feature-name]/tasks.md`

### 5. Implement (`/speckit.implement`)

Execute all tasks to build the feature according to the plan.

**Output**: Working, tested code

## Available Slash Commands

All commands are available in Claude Code via `/speckit.*`:

### Core Commands

- `/speckit.constitution` - Create or update project governing principles
- `/speckit.specify` - Define what you want to build (requirements)
- `/speckit.plan` - Create technical implementation plans
- `/speckit.tasks` - Generate actionable task lists
- `/speckit.implement` - Execute all tasks to build the feature

### Quality Commands

- `/speckit.clarify` - Clarify underspecified areas
- `/speckit.analyze` - Cross-artifact consistency & coverage analysis
- `/speckit.checklist` - Generate custom quality checklists

## Sim-World Integration

The Spec-Kit setup is customized for Sim-World's architecture:

### Event Sourcing

- All specs consider event emission
- Plans include event payload schemas
- Tasks verify hash-chain integrity

### ECS Architecture

- Specs distinguish Components (data) from Systems (behavior)
- Plans follow Contracts vs Plugins separation
- Tasks ensure no direct database access from systems

### Graph Database

- Specs define graph relationships
- Plans include AQL query examples
- Tasks create collections and edges

### Traceability

- All features maintain event history
- Deterministic replay is tested
- Ancestry chains are complete

## Constitution Highlights

The constitution (`.specify/memory/constitution.md`) establishes:

1. **Core Principles**

   - Traceability First
   - Event-Sourced Everything
   - Hash-Chain Integrity
   - Graph-Native Thinking
   - Schema-First Development
   - Rule-Driven Evolution
   - ECS Architecture
   - Deterministic Reproducibility

2. **Domain Layer Order** (for causality)

   1. World → 2. Spatial → 3. Geology → 4. Climate → 5. Hydrology
   2. Species → 7. Culture → 8. Settlement → 9. Political → 10. Language

3. **Anti-Patterns to Avoid**
   - No god objects
   - No monolithic services
   - No static generation
   - No direct database writes from ECS systems
   - No hard-coded evolution rules

## Example Workflow

### Creating a New Feature

```bash
# 1. Define the specification
/speckit.specify
# Creates: .specify/specs/my-feature/spec.md

# 2. Create implementation plan
/speckit.plan
# Creates: .specify/specs/my-feature/plan.md

# 3. Generate task list
/speckit.tasks
# Creates: .specify/specs/my-feature/tasks.md

# 4. Optional: Clarify ambiguities
/speckit.clarify
# Creates: .specify/specs/my-feature/clarifications.md

# 5. Optional: Analyze consistency
/speckit.analyze
# Creates: .specify/specs/my-feature/analysis.md

# 6. Optional: Generate checklist
/speckit.checklist
# Creates: .specify/specs/my-feature/checklist.md

# 7. Implement the feature
/speckit.implement
# Executes tasks, creates code
```

## Using Templates

Templates are provided in `.specify/templates/`:

- **spec-template.md**: Copy this when creating new specifications
- **plan-template.md**: Copy this when creating new plans
- **tasks-template.md**: Copy this when creating new task lists

You can customize these templates for your needs.

## Integration with Claude Code

Spec-Kit slash commands are located in `.claude/commands/speckit.*.md`. These commands:

1. Load relevant context (constitution, RFCs, existing code)
2. Guide you through the workflow
3. Create structured outputs
4. Ensure consistency with project principles

## Benefits

### For Developers

- Clear specifications before coding
- Structured implementation plans
- Actionable task breakdowns
- Built-in quality checks

### For AI Agents

- Explicit context and constraints
- Structured workflow to follow
- Verification checkpoints
- Alignment with project principles

### For the Project

- Consistent development approach
- Documented decision rationale
- Easier onboarding
- Maintainable codebase

## References

- [GitHub Spec-Kit](https://github.com/github/spec-kit)
- [Sim-World Constitution](.specify/memory/constitution.md)
- [RFC-001: Architecture](../docs/rfcs/001-sim-world-architecture.md)

---

**Setup Complete**: Spec-Kit is ready for Spec-Driven Development in Sim-World!
