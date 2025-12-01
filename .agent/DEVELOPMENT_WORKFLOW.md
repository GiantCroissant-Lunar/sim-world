# Development Workflow

Standard workflow for working on sim-world.

## Workflow Steps

```bash
# 1. Identify task from backlog or RFC

# 2. Read relevant documentation
cat .agent/rules/event-sourcing.md
cat .agent/workflows/add-event-type.md

# 3. Implement using commands
task generate-dtos
task validate-schemas

# 4. VERIFY BUILD (.NET projects - MANDATORY before proceeding)
dotnet build
dotnet test

# 5. Additional validation
# - Hash chain integrity (if touching events)
# - Graph relationships (if touching graph)

# 6. Commit with conventional commit message
```

## ⚠️ .NET Verification Rule

**MANDATORY**: After completing ANY .NET code changes, IMMEDIATELY verify before proceeding:

1. **Build the solution**: `dotnet build`
   - Ensures no compilation errors
   - Verifies all references are correct
   - Catches syntax and type errors

2. **Run tests**: `dotnet test`
   - Verifies existing functionality still works
   - Catches breaking changes
   - Ensures code quality standards

**CRITICAL**: Do NOT proceed with commits, additional changes, or PRs until build and tests pass successfully.

**If build or tests fail**: Fix issues immediately before continuing.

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
