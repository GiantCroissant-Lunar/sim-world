# Tasks Workflow

Break down the implementation plan into actionable tasks.

## Steps

1. Read the plan from `.specify/specs/[feature-name]/plan.md`

2. Create `.specify/specs/[feature-name]/tasks.md` with tasks following this format:

   ```markdown
   ### Task N: [Title]

   **Priority**: High/Medium/Low
   **Complexity**: Simple/Medium/Complex
   **Dependencies**: Task X, Task Y
   **Estimated Effort**: Small/Medium/Large

   **Description**: Clear description

   **Acceptance Criteria**:

   - [ ] Criterion 1
   - [ ] Criterion 2

   **Files to Create/Modify**:

   - `path/to/file.cs`

   **Testing**: Unit tests, integration tests
   ```

3. Organize tasks by category:

   - Schema definition tasks (`project/schemas/`)
   - Contract tasks (`project/contracts/` - interfaces/models)
   - Plugin tasks (`project/plugins/` - implementations)
   - Event store tasks (new event types)
   - Database tasks (ArangoDB collections/edges)
   - Testing tasks

4. Ensure tasks:
   - Are small enough for one session
   - Have clear acceptance criteria
   - Specify exact file paths
   - Maintain hash-chain integrity
   - Follow contracts → plugins → tests flow

## Reference

See full documentation: [.agent/commands/speckit.tasks.md](mdc:.agent/commands/speckit.tasks.md)
