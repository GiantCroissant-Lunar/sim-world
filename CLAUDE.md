# Sim-World Quick Reference for Claude

Quick reference for AI agents working on sim-world.

> **Complete documentation**: See [`.agent/README.md`](.agent/README.md) for comprehensive agent infrastructure.

## 🚀 Start Here

**New to sim-world?** Read in this order:

1. **[.agent/DEVELOPMENT_WORKFLOW.md](.agent/DEVELOPMENT_WORKFLOW.md)** - 🤖 **CRITICAL: Agent automation rules** (READ FIRST!)
2. **[.agent/README.md](.agent/README.md)** - Complete agent infrastructure overview
3. **[.agent/rules/event-sourcing.md](.agent/rules/event-sourcing.md)** - Event-first design
4. **[.agent/rules/schema-management.md](.agent/rules/schema-management.md)** - JSON Schema + QuickType
5. **[.agent/rules/graph-modeling.md](.agent/rules/graph-modeling.md)** - ArangoDB patterns
6. **[.agent/rules/testing-conventions.md](.agent/rules/testing-conventions.md)** - Test naming conventions
7. **[.agent/rules/supporting-libraries.md](.agent/rules/supporting-libraries.md)** - Supporting libraries (RNG, spatial, text gen, ECS)

## 📁 Directory Structure

```
sim-world/
├── .agent/                    # 👈 START HERE - Agent infrastructure
│   ├── README.md              # Complete overview
│   ├── rules/                 # Development rules
│   ├── commands/              # Automation commands
│   ├── workflows/             # Step-by-step processes
│   ├── adapters/              # External services
│   └── providers/             # Platform-specific hints
├── docs/
│   └── rfcs/                  # Architecture specifications
│       ├── 001-sim-world-architecture.md
│       ├── 002-event-sourcing-hash-chain.md
│       └── 003-multi-script-language-evolution.md
├── project/
│   ├── schemas/               # JSON Schema definitions
│   ├── contracts/             # Shared abstractions & events
│   └── plugins/               # Domain-specific logic
└── scripts/                   # Automation scripts
```

## 🎯 Core Principles

See [`.agent/README.md`](.agent/README.md) for complete principles documentation.

**Quick overview:**

1. **Event-First Design** - Every world change is a `WorldEvent`

   - See: [.agent/rules/event-sourcing.md](.agent/rules/event-sourcing.md)

2. **Schema-First Development** - Define JSON Schema → Generate DTOs (QuickType) → Domain Models → Mappers (Mapperly)

   - See: [.agent/rules/schema-management.md](.agent/rules/schema-management.md)
   - See: [RFC-021](docs/rfcs/021-schema-driven-domain-models.md) for architecture

3. **Graph-Native Relationships** - Use ArangoDB edges for ancestry, etymology, causality
   - See: [.agent/rules/graph-modeling.md](.agent/rules/graph-modeling.md)

## 🔄 Development Workflow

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
- **HANDLE PRE-COMMIT HOOKS** - if validation fails, read errors, fix issues, retry commit automatically
- **NEVER ASK USER** to fix pre-commit hook failures
- **See**: [.agent/rules/agent-automation.md](.agent/rules/agent-automation.md) for complete git commit rules

**When writing tests:**

- **NEVER** include RFC numbers in test file names (e.g., NOT `RFC002EventStoreTests.cs`)
- **NEVER** include RFC numbers in test method names (e.g., NOT `RFC002_AppendEvent_Test()`)
- **USE** behavior-focused names: `{Method}_{Scenario}_{Outcome}` (e.g., `AppendEvent_WithValidEvent_MaintainsHashChain`)
- **USE** file pattern: `{ConceptUnderTest}Tests.cs` (e.g., `EventStoreTests.cs`)
- **RFC REFERENCES** are OK as comments inside test files for context
- **See**: [.agent/rules/testing-conventions.md](.agent/rules/testing-conventions.md) for complete testing conventions

**When working on spec-kit tasks:**

- **READ** the tasks.md file before starting work
- **UPDATE** task status to "🔄 In Progress" when starting a task
- **COMMIT** the status update to git
- **UPDATE** task status to "✅ Done" when completing a task
- **COMMIT** implementation AND status update together
- **NEVER** skip updating task status or mark incomplete tasks as done
- **See**: [.agent/rules/agent-automation.md](.agent/rules/agent-automation.md#spec-kit-task-status-management-critical) for complete spec-kit task workflow

**Quick reference:**

```bash
# 1. Identify task → 2. Read docs → 3. Implement
task generate-dtos
task validate-schemas

# 4. AGENT AUTO-VERIFIES (.NET - MANDATORY)
# Agent runs these automatically, not user:
cd project
dotnet build SimWorld.sln
dotnet test

# 5. Commit (after verification passes)
```

## 🆘 Quick Answers

**Complete Q&A**: See [`.agent/QUICK_ANSWERS.md`](.agent/QUICK_ANSWERS.md)

**Most common:**

- Adding events? → [.agent/workflows/add-event-type.md](.agent/workflows/add-event-type.md)
- Modifying schemas? → [.agent/rules/schema-management.md](.agent/rules/schema-management.md)
- Graph queries? → [.agent/rules/graph-modeling.md](.agent/rules/graph-modeling.md)
- Using supporting libraries? → [.agent/rules/supporting-libraries.md](.agent/rules/supporting-libraries.md)

## 📋 Checklists

**Complete checklists**: See [`.agent/DEVELOPMENT_WORKFLOW.md`](.agent/DEVELOPMENT_WORKFLOW.md)

### After Implementation (MANDATORY)

- [ ] `dotnet build` (STOP if fails)
- [ ] `dotnet test` (STOP if fails)

### Before Committing

- [ ] Build/tests passed
- [ ] Schemas validated
- [ ] DTOs regenerated (if needed)
- [ ] Conventional commit message

## 🔧 Commands

**Complete commands**: See [`.agent/commands/README.md`](.agent/commands/README.md)

**Most used:**

```bash
# Build & Test (MANDATORY after code changes)
dotnet build && dotnet test

# Schema & DTOs
task generate-dtos
task validate-schemas

# Events
task replay-events --world-id=<id>
task validate-hash-chain --world-id=<id>
```

## 📚 Key Documents

- **[.agent/README.md](.agent/README.md)** - Complete agent infrastructure
- **[.agent/DEVELOPMENT_WORKFLOW.md](.agent/DEVELOPMENT_WORKFLOW.md)** - Workflow & checklists
- **[.agent/QUICK_ANSWERS.md](.agent/QUICK_ANSWERS.md)** - Common Q&A
- **[RFC-001](docs/rfcs/001-sim-world-architecture.md)** - Architecture overview
- **[RFC-002](docs/rfcs/002-event-sourcing-hash-chain.md)** - Event sourcing & hash chains
- **[RFC-021](docs/rfcs/021-schema-driven-domain-models.md)** - Schema-driven domain models & Mapperly

## 🌟 Tips for AI Agents

1. **Always check `.agent/` first** - Rules, workflows, commands are your guides
2. **🤖 AUTO-VERIFY after code changes** - YOU run `dotnet build && dotnet test` automatically (never ask user)
3. **📝 Use standard temp file** - Create `.git/AGENT_COMMIT_MSG` (standard name), use `git commit -F`, then remove
4. **⚠️ Sequential commands only** - Never chain git commands with `&&`, run one at a time
5. **🔧 Handle pre-commit hooks** - If validation fails, read errors, fix automatically, retry commit
6. **📋 Update spec-kit task status** - Mark tasks "In Progress" when starting, "Done" when complete, commit updates
7. **🧪 Test naming conventions** - NEVER use RFC numbers in test file/method names; use behavior-focused names only
8. **📚 Use supporting libraries** - Check [supporting-libraries.md](.agent/rules/supporting-libraries.md) before implementing (RNG, spatial, text gen, ECS)
9. **Event-first thinking** - If it changes the world, it needs an event
10. **Schema-first development** - Never hand-write DTOs or mappers (use QuickType + Mapperly)
11. **Graph-native queries** - Use AQL for relationships, not client-side joins
12. **Fix errors immediately** - Don't proceed to next task if build/tests fail

---

**Complete documentation**: [.agent/README.md](.agent/README.md)
