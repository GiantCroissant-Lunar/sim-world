# Development Workflow

Standard workflow for working on sim-world.

## 🤖 AGENT AUTOMATION RULE (CRITICAL)

**FOR ALL AI AGENTS: YOU MUST FOLLOW THIS RULE WITHOUT EXCEPTION**

> **Complete automation rules**: See [`rules/agent-automation.md`](rules/agent-automation.md)

After making ANY code changes to .NET projects:

1. **AGENT MUST RUN BUILD AUTOMATICALLY**: Execute `dotnet build` from the correct directory
2. **AGENT MUST RUN TESTS AUTOMATICALLY**: Execute `dotnet test` after successful build
3. **AGENT MUST NEVER ASK USER TO RUN THESE MANUALLY**: Do not say "please run dotnet build" - just run it
4. **AGENT MUST FIX ERRORS BEFORE PROCEEDING**: If build/test fails, fix immediately, do not move to next task

**WHY THIS RULE EXISTS:**

- Ensures code correctness before proceeding
- Prevents cascading errors from bad code
- Saves user time and improves efficiency
- Catches compilation and type errors immediately

**CORRECT BEHAVIOR:**

```
✅ Agent: "I've updated the code. Now running dotnet build to verify..."
✅ Agent: [Runs dotnet build automatically]
✅ Agent: "Build successful. Running tests..."
✅ Agent: [Runs dotnet test automatically]
✅ Agent: "All tests passed. Moving to next task."
```

**INCORRECT BEHAVIOR:**

```
❌ Agent: "I've updated the code. Please run dotnet build to verify."
❌ Agent: "Changes complete. You should test this by running dotnet test."
❌ Agent: "From project/, please re-run: dotnet build SimWorld.sln"
```

**EXECUTION DETAILS:**

- Always run from the correct directory (usually `D:\lunar-snake\personal-work\plate-projects\sim-world\project`)
- Use full solution path if needed: `dotnet build SimWorld.sln`
- Parse output to detect errors
- If errors occur, read error messages and fix them
- Re-run build after fixes until successful

**GIT COMMIT EXECUTION:**

- Create temp file for commit message: `.git/AGENT_COMMIT_MSG` (STANDARD - all agents use this)
- Use `git commit -F .git/AGENT_COMMIT_MSG` (NOT heredoc)
- Remove temp file after commit: `rm .git/AGENT_COMMIT_MSG`
- Run git commands SEQUENTIALLY, never chain with `&&`
- **Pre-commit hook failures**: Read error output, fix issues automatically, retry commit
- **Never ask user** to fix pre-commit validation errors
- See complete rules: [rules/agent-automation.md](rules/agent-automation.md#git-commit-automation-critical)

## Workflow Steps

```bash
# 1. Identify task from backlog, RFC, or spec-kit tasks.md

# 2. IF working on spec-kit task: Update status to "🔄 In Progress" and commit
# Read: .specify/specs/[feature]/tasks.md
# Edit: Change status from "⏳ Pending" to "🔄 In Progress"
# git add .specify/specs/[feature]/tasks.md
# git commit -F .git/AGENT_COMMIT_MSG  # "chore(spec): mark Task N as in progress"
# rm .git/AGENT_COMMIT_MSG

# 3. Read relevant documentation
cat .agent/rules/event-sourcing.md
cat .agent/workflows/add-event-type.md

# 4. Implement using commands
task generate-dtos
task validate-schemas

# 5. VERIFY BUILD (.NET projects - MANDATORY before proceeding)
dotnet build
dotnet test

# 6. Additional validation
# - Hash chain integrity (if touching events)
# - Graph relationships (if touching graph)

# 7. IF working on spec-kit task: Update status to "✅ Done" and commit with implementation
# Edit: Change status from "🔄 In Progress" to "✅ Done"
# Edit: Change checkbox from "- [ ]" to "- [x]"
# git add .  # Includes both implementation AND tasks.md update
# git commit -F .git/AGENT_COMMIT_MSG  # "feat: implement X (completes Task N)"
# rm .git/AGENT_COMMIT_MSG

# 8. Commit with conventional commit message (if not spec-kit task)
```

## ⚠️ .NET Verification Rule

**MANDATORY FOR AGENTS**: After completing ANY .NET code changes, AGENT MUST AUTOMATICALLY:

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

## Checklists

### After Implementation Complete (MANDATORY)

**Run IMMEDIATELY after finishing code changes:**

- [ ] **Build successful**: `dotnet build` (STOP if this fails)
- [ ] **Tests pass**: `dotnet test` (STOP if this fails)
- [ ] Fix any errors before proceeding

### Before Committing

- [ ] Build and tests passed (verified above)
- [ ] Schemas validated: `task validate-schemas`
- [ ] DTOs regenerated if schemas changed: `task generate-dtos`
- [ ] Hash chain integrity verified (if touching events)
- [ ] Graph relationships tested (if touching graph)
- [ ] **Spec-kit task status updated** (if working on spec-kit task):
  - [ ] Task marked "✅ Done" in tasks.md
  - [ ] Checkbox changed from `[ ]` to `[x]`
  - [ ] tasks.md file included in commit
- [ ] Conventional commit message

### Before Creating PR

- [ ] RFC updated if architecture changed
- [ ] Documentation updated
- [ ] Integration tests pass
- [ ] No breaking changes (or documented migration path)

## Common Tasks Quick Reference

### Adding a New Event Type

**Workflow**: [add-event-type.md](workflows/add-event-type.md)

**Quick steps**:

1. Define event payload schema
2. Generate DTOs: `task generate-dtos`
3. Create domain event model
4. Implement event handler
5. Register handler in DI
6. Update graph state
7. Test with sample world

### Modifying Schemas

**Rules**: [schema-management.md](rules/schema-management.md)

**Quick steps**:

1. Update JSON schema
2. Version if breaking change
3. Generate DTOs: `task generate-dtos`
4. Update mappers
5. Run validation: `task validate-schemas`

### Working with Graph Relationships

**Rules**: [graph-modeling.md](rules/graph-modeling.md)

**Quick steps**:

1. Define edge collection and schema
2. Create indexes for performance
3. Write AQL traversal queries
4. Test multi-hop patterns
5. Document edge semantics

## Learning Path

**For new contributors:**

1. Read [README.md](README.md) - Agent infrastructure overview
2. Read [RFC-001](../docs/rfcs/001-sim-world-architecture.md) - Architecture
3. Read [rules/event-sourcing.md](rules/event-sourcing.md) - Event patterns
4. Follow [workflows/add-event-type.md](workflows/add-event-type.md) - First event
5. Review [rules/graph-modeling.md](rules/graph-modeling.md) - Graph patterns
6. Explore [rules/schema-management.md](rules/schema-management.md) - Schemas

**For experienced contributors:**

- RFCs for architecture decisions
- `rules/` for development patterns
- `workflows/` for complex processes
