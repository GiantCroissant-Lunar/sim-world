# Spec-Kit Tasks

You are now in **Task Generation Mode** - creating actionable task lists.

## Your Task

Create a task list in `.specify/specs/[feature-name]/tasks.md` that breaks down the implementation plan into concrete, actionable steps.

## Task Format

Each task should follow this structure:

```markdown
### Task N: [Task Title]

**Priority**: High/Medium/Low
**Complexity**: Simple/Medium/Complex
**Dependencies**: Task X, Task Y
**Estimated Effort**: Small/Medium/Large

**Description**:
Clear description of what needs to be done.

**Acceptance Criteria**:

- [ ] Criterion 1
- [ ] Criterion 2
- [ ] Criterion 3

**Files to Create/Modify**:

- `path/to/file1.cs`
- `path/to/file2.cs`

**Testing**:

- Unit tests for X
- Integration tests for Y
- Verify hash-chain integrity
```

## Task Categories for Sim-World

### 1. Schema Definition Tasks

- Create JSON schemas in `project/schemas/`
- Generate DTOs using QuickType
- Validate schemas

### 2. Contract Tasks (Interfaces & Models)

- Define interfaces in `project/contracts/SimWorld.*/`
- Create data models (records/structs)
- NO behavior, NO external dependencies

### 3. Plugin Tasks (Implementations)

- Implement services in `project/plugins/SimWorld.*/`
- Create ECS systems
- Add event emission logic

### 4. Event Store Tasks

- Define new event types
- Add to event significance policy
- Update hash-chain logic

### 5. Database Tasks

- Create ArangoDB collections
- Define edge relationships
- Write AQL queries

### 6. Testing Tasks

- Write unit tests
- Write integration tests
- Oracle tests for deterministic replay
- Verify traceability

## Guidelines

- Tasks should be small enough to complete in one session
- Each task should have clear acceptance criteria
- Specify exact file paths where possible
- Consider the contracts → plugins → tests flow
- Ensure tasks maintain hash-chain integrity
- Tasks should be testable and verifiable

## Output

Create `.specify/specs/[feature-name]/tasks.md` with a comprehensive, ordered task list.
