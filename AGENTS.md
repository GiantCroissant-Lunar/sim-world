# Sim-World Agent Infrastructure

Quick overview of the agent infrastructure for the **sim-world** subproject.

> **Complete documentation**: See [`.agent/README.md`](.agent/README.md) for comprehensive infrastructure.

## Quick Start

**New to sim-world?** Start here:

1. **[`.agent/rules/agent-automation.md`](.agent/rules/agent-automation.md)** - 🤖 **CRITICAL: Agent automation rules** (READ FIRST!)
2. **[`.agent/README.md`](.agent/README.md)** - Complete infrastructure overview and quick start guide
3. **[`.agent/rules/event-sourcing.md`](.agent/rules/event-sourcing.md)** - Event-first design with hash chains
4. **[`.agent/rules/schema-management.md`](.agent/rules/schema-management.md)** - Schema-first design with QuickType
5. **[`.agent/rules/graph-modeling.md`](.agent/rules/graph-modeling.md)** - Graph patterns for evolutionary relationships
6. **[`.agent/workflows/add-event-type.md`](.agent/workflows/add-event-type.md)** - Step-by-step workflow for adding events
7. **[`.agent/DEVELOPMENT_WORKFLOW.md`](.agent/DEVELOPMENT_WORKFLOW.md)** - Standard workflow & checklists

## Directory Structure

```
.agent/
├── README.md           # Complete overview (START HERE)
├── rules/              # Sim-world development rules
│   ├── event-sourcing.md        # Event patterns, hash chains (CRITICAL)
│   ├── schema-management.md     # JSON Schema + QuickType workflow
│   ├── graph-modeling.md        # ArangoDB patterns
│   └── domain-modeling.md       # DDD for event sourcing
├── commands/           # Event processing and simulation commands
│   └── README.md                # generate-dtos, replay-events, validate-hash-chain, etc.
├── workflows/          # Multi-step development processes
│   ├── add-event-type.md        # Adding new event types
│   └── add-schema-type.md       # Adding new schema types
├── adapters/           # External service integrations
│   └── README.md                # ArangoDB, event store (future)
└── providers/          # Platform-specific hints
    └── README.md                # Claude, Windsurf, Copilot, Cursor
```

## Core Documentation

**Complete structure**: See [Directory Structure](#directory-structure) below.

**Key documents:**

- **Rules**: [`.agent/rules/`](.agent/rules/) - Event sourcing, schemas, graph modeling, DDD
- **Commands**: [`.agent/commands/`](.agent/commands/) - Automation commands (DTOs, validation, events)
- **Workflows**: [`.agent/workflows/`](.agent/workflows/) - Step-by-step processes (add-event-type, etc.)
- **Development**: [`.agent/DEVELOPMENT_WORKFLOW.md`](.agent/DEVELOPMENT_WORKFLOW.md) - Standard workflow
- **Q&A**: [`.agent/QUICK_ANSWERS.md`](.agent/QUICK_ANSWERS.md) - Common questions

## Key Principles

**Complete principles**: See [`.agent/README.md`](.agent/README.md)

1. **Event-First Design** - Every world change is a `WorldEvent`

   - See: [`.agent/rules/event-sourcing.md`](.agent/rules/event-sourcing.md)

2. **Schema-First Design** - JSON Schema → QuickType → DTOs (never hand-write)

   - See: [`.agent/rules/schema-management.md`](.agent/rules/schema-management.md)

3. **Graph-Native Thinking** - ArangoDB for relationships (ancestry, etymology, causality)
   - See: [`.agent/rules/graph-modeling.md`](.agent/rules/graph-modeling.md)

## Platform Support

Sim-world supports multiple AI platforms:

- **Claude Code** - See [`CLAUDE.md`](CLAUDE.md) for quick reference
- **Windsurf** - See [`.windsurf/rules/agent_infrastructure.md`](.windsurf/rules/agent_infrastructure.md)
- **GitHub Copilot** - Uses parent platform configuration
- **Cursor** - Uses parent platform configuration

**See:** [`.agent/providers/README.md`](.agent/providers/README.md)

## Relationship to Build-World

Sim-world is a ground-up refactoring of build-world:

| Aspect       | Build-World | Sim-World                    |
| ------------ | ----------- | ---------------------------- |
| Storage      | JSON files  | ArangoDB (graph DB)          |
| Generation   | One-shot    | Event-sourced, time-stepped  |
| Traceability | None        | Full hash-chained history    |
| Languages    | Basic       | Multi-script with etymology  |
| Evolution    | Static      | Dynamic over simulation time |

**Key innovation:** Sim-world adds blockchain-style event sourcing for complete traceability.

**See:** [RFC-001](docs/rfcs/001-sim-world-architecture.md) for detailed comparison.

## Resources

- **[.agent/README.md](.agent/README.md)** - Complete infrastructure documentation (START HERE)
- **[CLAUDE.md](CLAUDE.md)** - Claude Code quick reference
- **[Parent AGENTS.md](../../../AGENTS.md)** - Parent project agent infrastructure
- **[RFC-001](docs/rfcs/001-sim-world-architecture.md)** - Architecture overview
- **[RFC-002](docs/rfcs/002-event-sourcing-hash-chain.md)** - Event sourcing details
- **[RFC-003](docs/rfcs/003-multi-script-language-evolution.md)** - Language systems
- **[Schemas](project/schemas/)** - JSON Schema definitions

## Quick Reference

**Starting a new task?**

1. Identify task from backlog or RFC
2. Check [`.agent/rules/`](.agent/rules/) - Understand how to implement
3. Follow [`.agent/workflows/`](.agent/workflows/) - Use structured processes
4. Run [`.agent/commands/`](.agent/commands/) - Execute standard operations
5. Test and validate changes
6. Commit with conventional commit message

**Need help?**

- **Event work?** → [`.agent/rules/event-sourcing.md`](.agent/rules/event-sourcing.md)
- **Schema work?** → [`.agent/rules/schema-management.md`](.agent/rules/schema-management.md)
- **Graph work?** → [`.agent/rules/graph-modeling.md`](.agent/rules/graph-modeling.md)
- **Adding events?** → [`.agent/workflows/add-event-type.md`](.agent/workflows/add-event-type.md)

## Development Workflow

**Complete workflow**: See [`.agent/DEVELOPMENT_WORKFLOW.md`](.agent/DEVELOPMENT_WORKFLOW.md)

**🤖 CRITICAL FOR AGENTS**:

**After ANY .NET code changes:**

- **AGENT MUST RUN** `dotnet build` automatically (from `project/` directory)
- **AGENT MUST RUN** `dotnet test` automatically after successful build
- **NEVER ASK USER** to run these commands manually
- **FIX ERRORS IMMEDIATELY** if build/test fails before proceeding

**When creating git commits:**

- **USE STANDARD TEMP FILE** (`.git/AGENT_COMMIT_MSG`) - ALL agents must use this exact name
- **USE** `git commit -F .git/AGENT_COMMIT_MSG` (not heredoc)
- **REMOVE** temp file after commit (`rm .git/AGENT_COMMIT_MSG`)
- **RUN SEQUENTIALLY** - never chain git commands with `&&`
- **HANDLE PRE-COMMIT HOOKS** - if validation fails, read errors, fix issues, retry automatically
- **NEVER ASK USER** to fix pre-commit hook failures
- **See**: [`.agent/rules/agent-automation.md`](.agent/rules/agent-automation.md#git-commit-automation-critical)

**Quick version:**

```bash
# 1. Identify task from backlog or RFC

# 2. Read relevant documentation
cat .agent/rules/event-sourcing.md
cat .agent/workflows/add-event-type.md

# 3. Implement using commands
task generate-dtos
task validate-schemas

# 4. AGENT AUTO-VERIFIES (.NET - MANDATORY)
# Agent runs these automatically, not user:
cd project
dotnet build SimWorld.sln
dotnet test

# 5. Additional validation
# - Hash chain integrity (if touching events)
# - Graph relationships (if touching graph)

# 6. Commit with conventional commit message
```

### ⚠️ .NET Verification Rule

**🤖 MANDATORY FOR AI AGENTS**: After completing ANY .NET code changes, AGENT MUST AUTOMATICALLY:

1. **Run build**: Execute `dotnet build` from project directory

   - Ensures no compilation errors
   - Verifies all references are correct
   - Catches syntax and type errors
   - **AGENT RUNS THIS - NOT USER**

2. **Run tests**: Execute `dotnet test` after successful build
   - Verifies existing functionality still works
   - Catches breaking changes
   - Ensures code quality standards
   - **AGENT RUNS THIS - NOT USER**

**CRITICAL**:

- Agent does NOT proceed with commits, additional changes, or PRs until build and tests pass
- Agent does NOT ask user to run these commands
- Agent MUST run these commands automatically using the Bash tool

**If build or tests fail**: Agent fixes issues immediately before continuing.

**Complete automation rules**: See [`.agent/rules/agent-automation.md`](.agent/rules/agent-automation.md)

## Learning Path

**For new contributors:**

1. Read [`.agent/README.md`](.agent/README.md)
2. Read [RFC-001](docs/rfcs/001-sim-world-architecture.md)
3. Read [`.agent/rules/event-sourcing.md`](.agent/rules/event-sourcing.md)
4. Follow [`.agent/workflows/add-event-type.md`](.agent/workflows/add-event-type.md)
5. Review [`.agent/rules/graph-modeling.md`](.agent/rules/graph-modeling.md)

**For experienced contributors:**

- RFCs for architecture decisions
- `.agent/rules/` for development patterns
- `.agent/workflows/` for complex processes

---

**For complete documentation, see [`.agent/README.md`](.agent/README.md)**
