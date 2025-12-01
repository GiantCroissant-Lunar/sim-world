# Spec-Kit Implement

You are now in **Implementation Mode** - executing tasks to build the feature.

## Your Task

Execute all tasks from `.specify/specs/[feature-name]/tasks.md` in order, following the plan from `plan.md` and adhering to the constitution.

## Implementation Workflow

### For Each Task:

1. **Read the task** from `tasks.md`
2. **Verify dependencies** are completed
3. **Implement** according to the plan
4. **Test** against acceptance criteria
5. **Mark complete** in tasks.md
6. **Update hash** if working with events

## Sim-World Implementation Checklist

### Before Writing Code:

- [ ] Read the relevant RFC(s)
- [ ] Check the constitution for principles
- [ ] Review the schema (if exists)
- [ ] Understand the event flow

### When Creating Contracts:

- [ ] Place in `project/contracts/SimWorld.*/`
- [ ] Use interfaces for abstractions
- [ ] Use records/structs for data
- [ ] NO behavior, NO external dependencies
- [ ] Document with XML comments

### When Creating Plugins:

- [ ] Place in `project/plugins/SimWorld.*/`
- [ ] Reference only necessary contracts
- [ ] Implement ECS systems properly
- [ ] Emit events for significant changes
- [ ] NEVER write directly to ArangoDB

### When Working with Events:

- [ ] Define event payload schema
- [ ] Add to `WorldEvent.EventType` enum
- [ ] Include in significance policy
- [ ] Ensure proper hash chaining
- [ ] Test deterministic replay

### When Adding to Database:

- [ ] Define collection in ArangoDB
- [ ] Create edge relationships
- [ ] Write repository pattern
- [ ] Add AQL query examples
- [ ] Test graph traversal

### Testing:

- [ ] Write unit tests (80%+ coverage)
- [ ] Write integration tests
- [ ] Test event emission
- [ ] Verify hash-chain integrity
- [ ] Test deterministic replay from seed
- [ ] Run pre-commit hooks

## Code Quality Standards

### Naming Conventions:

- Interfaces: `IServiceName`
- Records: `EntityName` (no suffix)
- Components: `DataNameComponent`
- Systems: `DomainEvolutionSystem`
- Events: `ActionPastTense` (e.g., `PlateUplift`, `SoundShift`)

### Architecture Rules:

- ECS systems query components, never access database
- Domain services emit events
- Repositories persist events
- Projectors rebuild state from events

### Pre-commit Hooks:

Always run before committing:

```bash
pre-commit run --all-files
```

## Guidelines

- Follow the task order (respect dependencies)
- Mark tasks complete as you finish them
- Add new tasks if you discover gaps
- Keep the hash chain intact
- Test thoroughly before moving to next task
- Document non-obvious decisions

## Output

- Working, tested code
- All acceptance criteria met
- Tasks marked complete in `tasks.md`
- Pre-commit hooks passing

## 💡 After You Finish: Share Your Learnings

Consider using `/memory.add` to store:

- **Decisions**: What you decided and why
- **Patterns**: Code patterns that worked well
- **Gotchas**: Pitfalls you encountered and how to avoid them
- **Insights**: Performance tips, architectural learnings
- **Domain Knowledge**: What you learned about the problem space

**Use category tags**: `[DECISION]`, `[PATTERN]`, `[GOTCHA]`, `[INSIGHT]`, `[CODE]`

**Add hashtags**: `#domain`, `#technical-area`, `#type`

This helps future you (and others) learn from this experience!
