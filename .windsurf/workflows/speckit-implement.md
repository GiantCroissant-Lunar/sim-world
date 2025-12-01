# Implement Workflow

Execute tasks to build the feature.

## Steps

1. For each task in `.specify/specs/[feature-name]/tasks.md`:

   - Read the task
   - Verify dependencies are complete
   - Implement according to plan
   - Test against acceptance criteria
   - Mark complete in tasks.md
   - Update hash if working with events

2. Follow implementation checklist:

   - **Before coding**: Read RFCs, constitution, schemas
   - **Contracts**: Place in `contracts/`, interfaces only, NO behavior
   - **Plugins**: Place in `plugins/`, reference contracts, emit events
   - **Events**: Define schema, add to enum, ensure hash chaining
   - **Database**: Define collections/edges, write queries, test traversal
   - **Testing**: Unit tests (80%+), integration tests, hash verification

3. Apply code quality standards:

   - Naming: `IServiceName`, `EntityName`, `DataComponent`, `EvolutionSystem`
   - Events: Past tense (e.g., `PlateUplift`, `SoundShift`)
   - Architecture: ECS systems query components, never access database
   - Pre-commit: Run `pre-commit run --all-files` before committing

4. After finishing, optionally use `/memory.add` to store:
   - Decisions made and why
   - Patterns that worked well
   - Gotchas to avoid
   - Performance insights
   - Domain knowledge learned

## Reference

See full documentation: [.agent/commands/speckit.implement.md](mdc:.agent/commands/speckit.implement.md)
