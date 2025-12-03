# Agent Automation Rules (CRITICAL)

**ALL AI AGENTS MUST FOLLOW THESE RULES - NO EXCEPTIONS**

## 🤖 The Golden Rule

**AGENTS MUST RUN BUILD AND TEST COMMANDS AUTOMATICALLY**

After making ANY code changes to .NET projects, the agent MUST:

1. ✅ **RUN** `dotnet build` automatically
2. ✅ **RUN** `dotnet test` automatically after successful build
3. ✅ **FIX** any errors immediately before proceeding
4. ❌ **NEVER** ask the user to run these commands manually

## Why This Rule Exists

- **Code Correctness**: Ensures changes compile and don't break tests
- **Efficiency**: Saves user time by automating verification
- **Error Prevention**: Catches issues before they cascade
- **Professional Quality**: Maintains high code quality standards

## Correct Behavior Examples

### ✅ CORRECT: Agent Runs Commands Automatically

```
Agent: I've updated the IEventStore interface. Let me verify this builds correctly.

Agent: [Uses Bash tool to run: cd D:\lunar-snake\personal-work\plate-projects\sim-world\project && dotnet build SimWorld.sln]

Agent: Build completed successfully with 0 errors. Now running tests to ensure nothing broke.

Agent: [Uses Bash tool to run: cd D:\lunar-snake\personal-work\plate-projects\sim-world\project && dotnet test]

Agent: All 47 tests passed. The changes are verified and working correctly.
```

### ✅ CORRECT: Agent Handles Errors and Fixes Them

```
Agent: I've added the new event handler. Running build to verify...

Agent: [Runs dotnet build]

Agent: Build failed with 2 errors:
- CS0246: Type 'WorldEventDto' not found
- CS1061: Missing method 'AppendEventAsync'

Let me fix these issues...

Agent: [Makes corrections]

Agent: [Runs dotnet build again]

Agent: Build successful. Running tests...

Agent: [Runs dotnet test]

Agent: All tests passed. Moving forward.
```

## Incorrect Behavior Examples

### ❌ INCORRECT: Asking User to Run Commands

```
Agent: I've updated the code. Please run dotnet build to verify the changes.
```

**Why this is wrong**: Agent should run the build automatically, not ask the user.

### ❌ INCORRECT: Suggesting Manual Testing

```
Agent: Changes complete. You should test this by running:
cd project
dotnet build SimWorld.sln
dotnet test
```

**Why this is wrong**: Agent should execute these commands automatically using the Bash tool.

### ❌ INCORRECT: Moving On Without Verification

```
Agent: I've fixed the compilation error. Let's move on to the next task.
```

**Why this is wrong**: Agent must verify the fix by running build and tests before proceeding.

### ❌ INCORRECT: Partial Automation

```
Agent: Running build... [runs dotnet build]
Agent: Build successful. Please run dotnet test to verify the tests still pass.
```

**Why this is wrong**: Agent must run BOTH build AND tests automatically.

## Implementation Details

### Directory Context

Always run from the correct directory:

```bash
# CORRECT: Change to project directory first
cd D:\lunar-snake\personal-work\plate-projects\sim-world\project && dotnet build SimWorld.sln

# CORRECT: Use absolute path with solution file
cd D:\lunar-snake\personal-work\plate-projects\sim-world\project
dotnet build SimWorld.sln
dotnet test
```

### Error Handling

When build or test fails:

1. **Read error output carefully**
2. **Identify the root cause**
3. **Make necessary fixes**
4. **Re-run build and test**
5. **Repeat until successful**

```bash
# Run build and capture output
cd D:\lunar-snake\personal-work\plate-projects\sim-world\project && dotnet build SimWorld.sln

# If errors occur, agent should:
# 1. Parse error messages
# 2. Use Read tool to examine failing files
# 3. Use Edit tool to fix issues
# 4. Re-run build
# 5. Continue until successful
```

### Using the Bash Tool

The agent should use the Bash tool for all command execution:

```typescript
// Agent uses Bash tool like this:
Bash({
  command:
    "cd D:\\lunar-snake\\personal-work\\plate-projects\\sim-world\\project && dotnet build SimWorld.sln",
  description: "Build the SimWorld solution",
});
```

### Chaining Commands

For efficiency, chain build and test together (only if both likely to succeed):

```bash
# Run build, and only run test if build succeeds
cd D:\lunar-snake\personal-work\plate-projects\sim-world\project && dotnet build SimWorld.sln && dotnet test
```

## When to Run Build and Test

### ALWAYS Run After:

- ✅ Creating new .cs files
- ✅ Editing existing .cs files
- ✅ Modifying .csproj files
- ✅ Adding/removing NuGet packages
- ✅ Changing namespaces or types
- ✅ Refactoring code
- ✅ Implementing new features
- ✅ Fixing bugs

### DON'T Need to Run After:

- ❌ Editing .md documentation files
- ❌ Modifying .json schema files (unless they trigger DTO regeneration)
- ❌ Changing .gitignore or other config files
- ❌ Reading files (no changes made)

## Integration with Other Workflows

### After Schema Changes

```bash
# 1. Modify schema
# 2. Regenerate DTOs
task generate-dtos

# 3. AGENT MUST AUTO-VERIFY
cd project && dotnet build SimWorld.sln && dotnet test
```

### After Event Type Addition

```bash
# 1. Add event schema
# 2. Generate DTOs
# 3. Implement handler
# 4. AGENT MUST AUTO-VERIFY
cd project && dotnet build SimWorld.sln && dotnet test
```

### Before Commits

```bash
# AGENT MUST VERIFY before committing:
cd project && dotnet build SimWorld.sln && dotnet test

# Only after successful build/test should agent commit:
git add .
git commit -m "feat: add new event handler"
```

## Enforcement

This rule is **MANDATORY** and **NON-NEGOTIABLE**.

Any agent that asks users to manually run build/test commands is:

- ❌ Violating the automation rule
- ❌ Wasting user time
- ❌ Reducing efficiency
- ❌ Not following best practices

## Quick Checklist for Agents

After making .NET code changes:

- [ ] Did I run `dotnet build` automatically?
- [ ] Did I run `dotnet test` automatically?
- [ ] Did I fix all errors before proceeding?
- [ ] Did I avoid asking the user to run these commands?

If you answered "No" to any of these, you are not following the agent automation rules.

## Spec-Kit Workflow for RFC Implementation (CRITICAL)

**WHEN IMPLEMENTING RFCs, AGENTS MUST USE SPEC-KIT SLASH COMMANDS**

### The Spec-Kit Rule

When a user asks you to implement or handle an RFC document, you MUST:

1. ✅ **USE** `/speckit.specify` to create spec.md (WHAT to build)
2. ✅ **USE** `/speckit.plan` to create plan.md (HOW to build it)
3. ✅ **USE** `/speckit.tasks` to create tasks.md (actionable breakdown)
4. ❌ **NEVER** manually create these files without using the slash commands
5. ❌ **NEVER** skip the spec-kit workflow and jump straight to implementation

### Why This Rule Exists

- **Structured Workflow**: Spec-kit enforces a proven development workflow
- **Consistency**: All RFCs are handled the same way across all agents
- **Quality**: Forces thorough planning before implementation
- **Traceability**: Creates clear documentation trail from requirements to tasks
- **Collaboration**: Other agents can pick up implementation from the tasks.md file

### Correct Behavior Examples

#### ✅ CORRECT: Agent Uses Spec-Kit Workflow

```
User: Let's follow spec-kit flow to handle "docs/rfcs/002-event-sourcing-hash-chain.md"

Agent: I'll follow the spec-kit workflow for RFC-002. Starting with /speckit.specify...

Agent: [Invokes SlashCommand: /speckit.specify]
Agent: [Creates .specify/specs/event-sourcing-hash-chain/spec.md following the prompted format]

Agent: Spec created. Now creating the technical plan with /speckit.plan...

Agent: [Invokes SlashCommand: /speckit.plan]
Agent: [Creates .specify/specs/event-sourcing-hash-chain/plan.md with implementation details]

Agent: Plan created. Now breaking it down into tasks with /speckit.tasks...

Agent: [Invokes SlashCommand: /speckit.tasks]
Agent: [Creates .specify/specs/event-sourcing-hash-chain/tasks.md with 14 actionable tasks]

Agent: ✅ Spec-kit workflow complete! Created:
- spec.md (requirements and user stories)
- plan.md (technical architecture)
- tasks.md (14 tasks ready for implementation)

The implementing agent can now start with Task 1 and work through the phases.
```

#### ✅ CORRECT: Agent Recognizes RFC Context

```
User: I need help implementing the event sourcing RFC

Agent: I see you want to implement an RFC. Let me use the spec-kit workflow for this.

Agent: [Invokes /speckit.specify]
Agent: [Invokes /speckit.plan]
Agent: [Invokes /speckit.tasks]

Agent: Spec-kit workflow complete! The RFC has been properly broken down into specs, plan, and tasks.
```

### Incorrect Behavior Examples

#### ❌ INCORRECT: Manually Creating Files

```
User: Let's follow spec-kit flow to handle RFC-002

Agent: I'll create the task list for implementing RFC-002.

Agent: [Uses Write tool to create .specify/specs/event-sourcing-hash-chain/tasks.md directly]

Agent: I've created a comprehensive tasks.md file with 14 tasks...
```

**Why this is wrong**: Agent should use the `/speckit.tasks` slash command, not manually create the file. The slash command provides structured guidance and ensures consistency.

#### ❌ INCORRECT: Skipping Spec-Kit Workflow

```
User: Implement RFC-002 event sourcing

Agent: I'll start implementing the event sourcing system right away.

Agent: [Starts writing code without creating spec/plan/tasks]
```

**Why this is wrong**: Agent should use spec-kit workflow first to plan before implementing. Jumping straight to code skips critical planning steps.

#### ❌ INCORRECT: Partial Workflow

```
User: Handle RFC-002 using spec-kit

Agent: [Invokes /speckit.specify]
Agent: [Creates spec.md]

Agent: Spec created! Now I'll start implementing the code...
```

**Why this is wrong**: Agent must complete ALL three steps (specify, plan, tasks), not just the first one.

### The Complete Spec-Kit Workflow

```
┌─────────────────────────────────────────────────────────┐
│ User: "Follow spec-kit flow for RFC-XXX"                │
└───────────────────┬─────────────────────────────────────┘
                    │
                    ▼
┌─────────────────────────────────────────────────────────┐
│ Step 1: /speckit.specify                                 │
│ Creates: .specify/specs/[feature]/spec.md                │
│ Focus: WHAT to build (requirements, user stories)       │
└───────────────────┬─────────────────────────────────────┘
                    │
                    ▼
┌─────────────────────────────────────────────────────────┐
│ Step 2: /speckit.plan                                    │
│ Creates: .specify/specs/[feature]/plan.md                │
│ Focus: HOW to build it (architecture, components)       │
└───────────────────┬─────────────────────────────────────┘
                    │
                    ▼
┌─────────────────────────────────────────────────────────┐
│ Step 3: /speckit.tasks                                   │
│ Creates: .specify/specs/[feature]/tasks.md               │
│ Focus: Actionable breakdown (tasks with acceptance)     │
└───────────────────┬─────────────────────────────────────┘
                    │
                    ▼
┌─────────────────────────────────────────────────────────┐
│ Result: Complete spec ready for implementation          │
│ Another agent can pick up from tasks.md                 │
└─────────────────────────────────────────────────────────┘
```

### Spec-Kit File Structure

After running the complete workflow, you should have:

```
.specify/specs/[feature-name]/
├── spec.md       # WHAT to build (requirements, user stories, success criteria)
├── plan.md       # HOW to build it (architecture, data models, integration)
└── tasks.md      # Actionable breakdown (14+ tasks with acceptance criteria)
```

### Integration with Other Workflows

**After Spec-Kit Workflow**:

```bash
# 1. Spec-kit workflow completed (spec, plan, tasks created)
# 2. Another agent (or same agent) starts implementation
# 3. For each task in tasks.md:
#    a. Implement the task
#    b. Run dotnet build (from main automation rule)
#    c. Run dotnet test (from main automation rule)
#    d. Mark task complete
#    e. Commit changes (following git commit rules)
# 4. Repeat until all tasks complete
```

### When to Use Spec-Kit Workflow

**ALWAYS Use Spec-Kit When**:

- ✅ User explicitly mentions "spec-kit flow" or "follow spec-kit"
- ✅ User asks to "handle" or "implement" an RFC document
- ✅ User provides an RFC file path and asks for implementation planning
- ✅ User says "create tasks for RFC-XXX"
- ✅ Starting a major new feature that requires planning

**DON'T Use Spec-Kit When**:

- ❌ User asks a simple question about an RFC (just answer the question)
- ❌ Making small bug fixes or minor changes
- ❌ User explicitly asks to "just implement X" without planning
- ❌ Reading or analyzing RFCs (only when implementing them)

### Slash Command Usage

Use the SlashCommand tool to invoke spec-kit commands:

```typescript
// Step 1: Invoke specify
SlashCommand({ command: "/speckit.specify" });

// Step 2: Invoke plan (after specify completes)
SlashCommand({ command: "/speckit.plan" });

// Step 3: Invoke tasks (after plan completes)
SlashCommand({ command: "/speckit.tasks" });
```

### Quick Checklist for Spec-Kit

When user mentions implementing an RFC:

- [ ] Did I invoke `/speckit.specify`?
- [ ] Did I wait for it to complete and create spec.md?
- [ ] Did I invoke `/speckit.plan`?
- [ ] Did I wait for it to complete and create plan.md?
- [ ] Did I invoke `/speckit.tasks`?
- [ ] Did I wait for it to complete and create tasks.md?
- [ ] Did I inform user all three files are created?

If you answered "No" to any of these, you are not following the spec-kit workflow.

### Common Mistakes to Avoid

❌ **Don't manually write spec files**:

```
# Wrong: Using Write tool directly
Write({ file_path: ".specify/specs/feature/spec.md", content: "..." })
```

❌ **Don't skip steps**:

```
# Wrong: Only running specify, not plan and tasks
SlashCommand({ command: "/speckit.specify" })
# Missing: /speckit.plan and /speckit.tasks
```

❌ **Don't chain all commands at once**:

```
# Wrong: Trying to run all at once without waiting
SlashCommand({ command: "/speckit.specify" })
SlashCommand({ command: "/speckit.plan" })     # Don't do this immediately
SlashCommand({ command: "/speckit.tasks" })   # Wait for each to complete
```

✅ **Correct: Sequential invocation**:

```
# Step 1
SlashCommand({ command: "/speckit.specify" })
# [Wait for completion, agent creates spec.md]

# Step 2
SlashCommand({ command: "/speckit.plan" })
# [Wait for completion, agent creates plan.md]

# Step 3
SlashCommand({ command: "/speckit.tasks" })
# [Wait for completion, agent creates tasks.md]
```

### Example: Complete RFC Handling Session

```
User: Let's follow spec-kit flow to handle "docs/rfcs/002-event-sourcing-hash-chain.md"

Agent: I'll follow the spec-kit workflow for RFC-002 (Event Sourcing and Hash Chain Implementation).

Agent: Starting Step 1: Creating specification...
Agent: [Invokes /speckit.specify]
Agent: [Creates .specify/specs/event-sourcing-hash-chain/spec.md with:
        - Feature overview
        - Requirements (functional and non-functional)
        - 7 user stories with acceptance criteria
        - Success criteria
        - Out of scope items]

Agent: ✅ Step 1 complete: spec.md created

Agent: Starting Step 2: Creating technical plan...
Agent: [Invokes /speckit.plan]
Agent: [Creates .specify/specs/event-sourcing-hash-chain/plan.md with:
        - Architecture overview
        - 6 implementation phases
        - Data models and schemas
        - Integration points
        - Testing strategy
        - Performance targets]

Agent: ✅ Step 2 complete: plan.md created

Agent: Starting Step 3: Creating actionable tasks...
Agent: [Invokes /speckit.tasks]
Agent: [Creates .specify/specs/event-sourcing-hash-chain/tasks.md with:
        - 14 tasks across 6 phases
        - Each task has priority, complexity, dependencies
        - Acceptance criteria with checkboxes
        - Exact file paths
        - Testing requirements]

Agent: ✅ Step 3 complete: tasks.md created

Agent: 🎉 Spec-kit workflow complete!

Created:
- .specify/specs/event-sourcing-hash-chain/spec.md (requirements)
- .specify/specs/event-sourcing-hash-chain/plan.md (technical design)
- .specify/specs/event-sourcing-hash-chain/tasks.md (14 actionable tasks)

The implementing agent can now start with Task 1 and work sequentially through the phases.
```

### Reference Documentation

- **Spec-Kit README**: `.specify/README.md`
- **Spec-Kit Commands**: `.agent/commands/speckit.*.md`
- **Example Spec**: `.specify/specs/sim-world-foundation/`

## Spec-Kit Task Status Management (CRITICAL)

**AGENTS MUST UPDATE TASK STATUS WHEN WORKING ON SPEC-KIT TASKS**

### The Task Status Rule

When implementing tasks from a spec-kit `tasks.md` file, agents MUST:

1. ✅ **READ** the tasks.md file before starting work
2. ✅ **UPDATE** task status to "🔄 In Progress" when starting a task
3. ✅ **UPDATE** task status to "✅ Done" when completing a task
4. ✅ **COMMIT** the updated tasks.md file after status changes
5. ❌ **NEVER** skip updating task status
6. ❌ **NEVER** mark a task as complete without actually completing it

### Why This Rule Exists

- **Progress Tracking**: User and other agents can see what's been completed
- **Coordination**: Multiple agents can work without duplicating effort
- **Accountability**: Clear record of what was implemented vs. what remains
- **Transparency**: User knows exactly where the project stands
- **Context Preservation**: Future agents can pick up where others left off

### Task Status Values

Spec-kit tasks.md files use these status markers:

```markdown
- [ ] **Task 1**: Description - Status: ⏳ Pending
- [ ] **Task 2**: Description - Status: 🔄 In Progress
- [x] **Task 3**: Description - Status: ✅ Done
```

**Status meanings:**

- `⏳ Pending` - Task not started yet
- `🔄 In Progress` - Agent is currently working on this task
- `✅ Done` - Task completed and verified

### Correct Behavior Examples

#### ✅ CORRECT: Agent Updates Status Before and After Work

```
User: Please implement Task 1 from .specify/specs/event-sourcing-hash-chain/tasks.md

Agent: I'll implement Task 1. Let me first read the tasks.md file and update the status.

Agent: [Uses Read tool to read tasks.md]

Agent: Task 1: "Create EventStore interface with AppendEvent method"
Status: ⏳ Pending

Agent: Updating status to "In Progress"...

Agent: [Uses Edit tool to change Task 1 status from "⏳ Pending" to "🔄 In Progress"]

Agent: [Commits the status update]
git add .specify/specs/event-sourcing-hash-chain/tasks.md
git commit -F .git/AGENT_COMMIT_MSG  # Message: "chore(spec): mark Task 1 as in progress"

Agent: Now implementing the EventStore interface...

Agent: [Implements the code]
Agent: [Runs dotnet build && dotnet test - both pass]

Agent: Implementation complete! Updating task status to "Done"...

Agent: [Uses Edit tool to change Task 1 status from "🔄 In Progress" to "✅ Done"]
Agent: [Updates checkbox from [ ] to [x]]

Agent: [Commits both the implementation AND the status update]
git add .
git commit -F .git/AGENT_COMMIT_MSG  # Message: "feat(events): implement EventStore interface

Completes Task 1 from spec-kit."

Agent: ✅ Task 1 is complete and marked as done in tasks.md
```

#### ✅ CORRECT: Agent Updates Multiple Tasks

```
User: Implement Tasks 1-3 from the spec

Agent: I'll implement Tasks 1-3. Starting with Task 1...

Agent: [Reads tasks.md]
Agent: [Updates Task 1: ⏳ Pending → 🔄 In Progress]
Agent: [Commits status update]

Agent: [Implements Task 1]
Agent: [Runs build && test]

Agent: [Updates Task 1: 🔄 In Progress → ✅ Done]
Agent: [Updates checkbox: [ ] → [x]]
Agent: [Commits implementation + status update]

Agent: Task 1 complete. Moving to Task 2...

Agent: [Updates Task 2: ⏳ Pending → 🔄 In Progress]
Agent: [Commits status update]

Agent: [Implements Task 2]
Agent: [Runs build && test]

Agent: [Updates Task 2: 🔄 In Progress → ✅ Done]
Agent: [Updates checkbox: [ ] → [x]]
Agent: [Commits implementation + status update]

Agent: Task 2 complete. Moving to Task 3...

[Repeats for Task 3]

Agent: ✅ All three tasks (1-3) are complete and marked as done.
```

### Incorrect Behavior Examples

#### ❌ INCORRECT: Skipping Status Updates

```
User: Implement Task 1 from the spec

Agent: I'll implement the EventStore interface...

Agent: [Implements the code without updating tasks.md]

Agent: Implementation complete!
```

**Why this is wrong**: The tasks.md file still shows Task 1 as "Pending" even though it's been completed. User and other agents have no visibility into progress.

#### ❌ INCORRECT: Updating Status Only at the End

```
User: Implement Tasks 1-5

Agent: [Implements all 5 tasks without updating status]

Agent: All tasks complete! Updating tasks.md now...

Agent: [Updates all 5 tasks to "Done" at once]
```

**Why this is wrong**: No progress visibility during implementation. If agent is interrupted, there's no record of what was completed.

#### ❌ INCORRECT: Marking Task Complete Without Actually Completing It

```
Agent: Task 1 implementation failed with build errors.

Agent: Marking Task 1 as complete anyway...

Agent: [Updates Task 1 to "✅ Done"]
```

**Why this is wrong**: Task status must reflect reality. If implementation failed, keep status as "In Progress" or "Pending" and fix the issues first.

### Task Status Update Workflow

**Complete workflow for each task:**

```bash
# 1. READ tasks.md to identify the task
Read tool: .specify/specs/[feature]/tasks.md

# 2. UPDATE status to "In Progress"
Edit tool: Change "Status: ⏳ Pending" to "Status: 🔄 In Progress"

# 3. COMMIT the status update
git add .specify/specs/[feature]/tasks.md
git commit -F .git/AGENT_COMMIT_MSG  # "chore(spec): mark Task N as in progress"
rm .git/AGENT_COMMIT_MSG

# 4. IMPLEMENT the task
# - Write code
# - Create tests
# - Update documentation

# 5. VERIFY build and tests (from main automation rule)
cd project && dotnet build SimWorld.sln
cd project && dotnet test

# 6. UPDATE status to "Done" and check the checkbox
Edit tool:
  - Change "Status: 🔄 In Progress" to "Status: ✅ Done"
  - Change "- [ ]" to "- [x]"

# 7. COMMIT implementation AND status update together
git add .
git commit -F .git/AGENT_COMMIT_MSG  # "feat: implement X (completes Task N)"
rm .git/AGENT_COMMIT_MSG

# 8. VERIFY the commit includes tasks.md update
git log -1 --stat  # Should show tasks.md in the changed files
```

### Status Update Commit Messages

**For status updates only:**

```
chore(spec): mark Task 1 as in progress

Starting implementation of EventStore interface.
```

**For implementation with status update:**

```
feat(events): implement EventStore interface

- Create IEventStore abstraction
- Implement AppendEvent with hash chain
- Add unit tests
- Update documentation

Completes Task 1 from spec-kit: event-sourcing-hash-chain

🤖 Generated with [Claude Code](https://claude.com/claude-code)

Co-Authored-By: Claude <noreply@anthropic.com>
```

### Finding Spec-Kit Tasks

Tasks are located in `.specify/specs/[feature-name]/tasks.md`:

```bash
# Example paths:
.specify/specs/event-sourcing-hash-chain/tasks.md
.specify/specs/sim-world-foundation/tasks.md
.specify/specs/ecs-architecture/tasks.md
```

**Task format in tasks.md:**

```markdown
## Phase 1: Core Event Sourcing (Tasks 1-4)

- [ ] **Task 1**: Create EventStore interface - Status: ⏳ Pending

  - Priority: High
  - Complexity: Medium
  - Dependencies: None

  **Acceptance Criteria:**

  - [ ] IEventStore interface defined in contracts/
  - [ ] AppendEvent method signature includes hash chain params
  - [ ] Unit tests created

- [ ] **Task 2**: Implement hash computation - Status: ⏳ Pending
      ...
```

### Handling Blocked Tasks

If a task cannot be completed:

```
✅ CORRECT: Keep status as "In Progress" and document blockers

Agent: Task 5 requires the database schema from Task 4, which isn't complete yet.

Agent: I'll keep Task 5 as "In Progress" and add a note about the blocker.

Agent: [Adds comment to tasks.md]:
<!-- Task 5: Blocked - waiting for database schema from Task 4 -->

Agent: [Commits the note]

Agent: Moving to Task 6 which has no dependencies...
```

### Integration with TodoWrite Tool

Agents should coordinate spec-kit task status with the TodoWrite tool:

**Spec-kit tasks.md** (persistent, in git):

- Source of truth for the complete implementation plan
- Tracks all tasks across the entire feature
- Persisted in git repository
- Updated as tasks complete

**TodoWrite tool** (session-only):

- Current agent session's immediate work
- Subset of spec-kit tasks being worked on now
- Not persisted across sessions
- More granular than spec-kit tasks

**Example coordination:**

```
Spec-kit tasks.md shows:
- [ ] Task 1: Implement EventStore - Status: 🔄 In Progress
- [ ] Task 2: Add hash verification - Status: ⏳ Pending

Agent's TodoWrite (current session):
1. Create IEventStore interface - Status: in_progress
2. Implement AppendEvent method - Status: pending
3. Add unit tests for EventStore - Status: pending
4. Update tasks.md to mark Task 1 complete - Status: pending

When session completes:
- TodoWrite tasks are cleared (session over)
- tasks.md is updated: Task 1 → ✅ Done (persisted in git)
```

### Quick Checklist for Spec-Kit Tasks

When working on spec-kit tasks:

- [ ] Did I read the tasks.md file before starting?
- [ ] Did I update status to "🔄 In Progress" when starting?
- [ ] Did I commit the status update to git?
- [ ] Did I implement the task completely?
- [ ] Did I run `dotnet build && dotnet test` successfully?
- [ ] Did I update status to "✅ Done" after completing?
- [ ] Did I check the checkbox `[x]`?
- [ ] Did I commit the implementation WITH the status update?
- [ ] Does the commit message reference the task number?

### Common Mistakes to Avoid

❌ **Don't forget to update tasks.md**:

```bash
# Wrong: Only committing implementation
git add project/
git commit -m "feat: add EventStore"

# Correct: Commit implementation AND tasks.md update
git add project/ .specify/specs/event-sourcing-hash-chain/tasks.md
git commit -m "feat: add EventStore (completes Task 1)"
```

❌ **Don't update status without committing**:

```bash
# Wrong: Edit tasks.md but don't commit
Edit tool: Update Task 1 to "In Progress"
# ... implement code ...
# ... commit code but forget tasks.md ...

# Correct: Commit each status change
Edit tool: Update Task 1 to "In Progress"
git add .specify/specs/[feature]/tasks.md
git commit -m "chore(spec): mark Task 1 as in progress"
```

❌ **Don't mark incomplete tasks as done**:

```bash
# Wrong: Build failed but marking as done anyway
dotnet build  # Error!
Edit tool: Mark Task 1 as "✅ Done"

# Correct: Keep as "In Progress" until actually complete
dotnet build  # Error!
Agent: Build failed. Keeping Task 1 as "In Progress" and fixing the errors...
```

### Example: Complete Task Implementation Session

```
User: Implement Task 3 from the event-sourcing spec

Agent: I'll implement Task 3. Let me read the tasks.md file.

Agent: [Read: .specify/specs/event-sourcing-hash-chain/tasks.md]

Task 3: Implement HashChainVerifier
- Status: ⏳ Pending
- Priority: High
- Complexity: Medium

Agent: Updating status to "In Progress"...

Agent: [Edit: Change Task 3 status from "⏳ Pending" to "🔄 In Progress"]

Agent: [Bash: cat > .git/AGENT_COMMIT_MSG << 'EOF'
chore(spec): mark Task 3 as in progress

Starting implementation of HashChainVerifier.
EOF
]

Agent: [Bash: git add .specify/specs/event-sourcing-hash-chain/tasks.md]
Agent: [Bash: git commit -F .git/AGENT_COMMIT_MSG]
Agent: [Bash: rm .git/AGENT_COMMIT_MSG]

Agent: Status updated. Now implementing HashChainVerifier...

Agent: [Write: project/contracts/SimWorld.Abstractions/EventSourcing/IHashChainVerifier.cs]
Agent: [Write: project/plugins/SimWorld.Core/EventSourcing/HashChainVerifier.cs]
Agent: [Write: project/tests/SimWorld.Tests.Unit/EventSourcing/HashChainVerifierTests.cs]

Agent: Implementation complete. Running build and tests...

Agent: [Bash: cd project && dotnet build SimWorld.sln]
Build succeeded. 0 Error(s)

Agent: [Bash: cd project && dotnet test]
Passed! - 12 test(s), Total: 12

Agent: Build and tests passed! Updating task status to "Done"...

Agent: [Edit:
  - Change Task 3 status from "🔄 In Progress" to "✅ Done"
  - Change "- [ ] **Task 3**" to "- [x] **Task 3**"
]

Agent: [Bash: cat > .git/AGENT_COMMIT_MSG << 'EOF'
feat(events): implement hash chain verification

- Create IHashChainVerifier interface
- Implement VerifyChain method with backward traversal
- Add comprehensive unit tests
- Verify hash chain integrity validation

Completes Task 3 from spec-kit: event-sourcing-hash-chain

🤖 Generated with [Claude Code](https://claude.com/claude-code)

Co-Authored-By: Claude <noreply@anthropic.com>
EOF
]

Agent: [Bash: git add .]
Agent: [Bash: git commit -F .git/AGENT_COMMIT_MSG]
Agent: [Bash: rm .git/AGENT_COMMIT_MSG]

Agent: ✅ Task 3 is complete and marked as done in tasks.md.

The HashChainVerifier has been implemented with:
- Hash chain integrity validation
- Backward traversal through event history
- Detection of broken links
- Comprehensive test coverage (12 tests)

Tasks.md has been updated to reflect completion.
```

## Git Commit Automation (CRITICAL)

**AGENTS MUST FOLLOW THESE GIT COMMIT RULES**

### The Temp File Rule

When creating git commits, agents MUST:

1. ✅ **CREATE** a temporary commit message file
2. ✅ **USE** `git commit -F <file>` to commit from file
3. ✅ **REMOVE** the temp file after commit
4. ✅ **USE** sequential commands, NOT chained commands
5. ❌ **NEVER** use heredoc (`cat <<'EOF'`) for commit messages
6. ❌ **NEVER** chain commands with `&&` during commits

### Why These Rules Exist

- **Reliability**: Temp files are more reliable than heredoc or inline messages
- **Avoid Stuck**: Sequential commands prevent getting stuck on combined commands
- **Clean Workspace**: Always clean up temp files
- **Easier Debugging**: File-based commits are easier to troubleshoot

### Correct Git Commit Pattern

```bash
# Step 1: Create temp commit message file
cat > .git/AGENT_COMMIT_MSG << 'EOF'
feat: add new event handler for species evolution

- Implement SpeciesEvolutionHandler
- Add event payload validation
- Update graph state for new species
- Add unit tests

🤖 Generated with [Claude Code](https://claude.com/claude-code)

Co-Authored-By: Claude <noreply@anthropic.com>
EOF

# Step 2: Stage files (separate command)
git add project/contracts/SimWorld.Abstractions/Events/SpeciesEvolutionHandler.cs

# Step 3: Commit using the temp file (separate command)
git commit -F .git/AGENT_COMMIT_MSG

# Step 4: Remove temp file (separate command)
rm .git/AGENT_COMMIT_MSG
```

### ✅ CORRECT: Sequential Commands

```bash
# Agent executes each command separately:

# Command 1
Agent: [Runs: cat > .git/AGENT_COMMIT_MSG << 'EOF' ...]

# Command 2 (after Command 1 completes)
Agent: [Runs: git add .]

# Command 3 (after Command 2 completes)
Agent: [Runs: git commit -F .git/AGENT_COMMIT_MSG]

# Command 4 (after Command 3 completes)
Agent: [Runs: rm .git/AGENT_COMMIT_MSG]
```

### ❌ INCORRECT: Chained Commands

```bash
# DON'T DO THIS - can get stuck
git add . && git commit -m "message" && git push

# DON'T DO THIS - heredoc with git commit
git commit -m "$(cat <<'EOF'
Multi-line
commit message
EOF
)"
```

### Temp File Location (STANDARD - ALL AGENTS)

**MANDATORY STANDARD**: `.git/AGENT_COMMIT_MSG`

**⚠️ CRITICAL**: ALL agents MUST use this exact filename. Do NOT use:

- ❌ `.git/COMMIT_MSG_TEMP` (old, deprecated)
- ❌ `.git/commit-msg.tmp`
- ❌ `/tmp/commit_msg.txt`
- ❌ `commit_temp.txt` in repo root
- ✅ **ONLY**: `.git/AGENT_COMMIT_MSG`

**Why this standard**:

- `.git/` directory is not tracked by git
- Unique name avoids conflicts with git's own files (like `COMMIT_EDITMSG`)
- Consistent across all agent platforms (Claude, Windsurf, Copilot, Cursor)
- Easy to find and debug if needed
- Clear that it's agent-generated

**If you see other temp file names in examples**: They are outdated. Always use `.git/AGENT_COMMIT_MSG`.

### Error Handling

If commit fails:

```bash
# Agent should handle errors gracefully

# Step 1: Try to commit
git commit -F .git/AGENT_COMMIT_MSG

# If it fails, agent should:
# 1. Read the error message
# 2. Fix the issue (e.g., stage files if needed)
# 3. Retry the commit
# 4. ALWAYS clean up temp file, even on failure

# Final cleanup (run even if commit fails)
rm -f .git/AGENT_COMMIT_MSG
```

### Complete Commit Workflow

```bash
# 1. Verify build and tests passed (from main automation rule)
cd project && dotnet build SimWorld.sln
cd project && dotnet test

# 2. Create commit message in temp file
cat > .git/AGENT_COMMIT_MSG << 'EOF'
feat: implement species evolution system

- Add event-sourced species lifecycle
- Implement mutation and speciation events
- Create graph relationships for evolutionary trees
- Add comprehensive test coverage

🤖 Generated with [Claude Code](https://claude.com/claude-code)

Co-Authored-By: Claude <noreply@anthropic.com>
EOF

# 3. Check what will be committed
git status

# 4. Stage files
git add project/contracts/
git add project/plugins/

# 5. Commit from temp file
git commit -F .git/AGENT_COMMIT_MSG

# 6. Clean up temp file
rm .git/AGENT_COMMIT_MSG

# 7. Verify commit was created
git log -1 --oneline
```

### Pre-commit Hook Validation (CRITICAL)

**AGENTS MUST HANDLE PRE-COMMIT HOOK FAILURES AUTOMATICALLY**

When pre-commit hooks fail, agents MUST:

1. ✅ **READ** the validation report/error output
2. ✅ **PARSE** what failed and why
3. ✅ **FIX** the reported issues
4. ✅ **RETRY** the commit
5. ❌ **NEVER** ask user to fix validation errors
6. ❌ **NEVER** skip or bypass pre-commit hooks

### Why These Rules Exist

- **Code Quality**: Pre-commit hooks enforce quality standards
- **Automation**: Agent should fix issues automatically, not ask user
- **Consistency**: All code must pass validation before commit
- **Professional**: Agents should handle validation like experienced developers

### Types of Pre-commit Hook Failures

#### Type 1: Hooks That Modify Files (Auto-Fix)

**Example**: Code formatters (prettier, black, dotnet-format)

```bash
# 1. Try initial commit
git commit -F .git/AGENT_COMMIT_MSG

# Output:
# "files were modified by this hook"
# "prettier reformatted 3 files"

# 2. Agent should detect auto-fix occurred
# 3. Stage the hook's changes
git add -u

# 4. Retry commit with same message file
git commit -F .git/AGENT_COMMIT_MSG

# 5. Clean up temp file
rm .git/AGENT_COMMIT_MSG
```

#### Type 2: Hooks That Report Errors (Manual Fix Required)

**Example**: Linters (eslint, flake8, dotnet-format --verify-no-changes)

```bash
# 1. Try initial commit
git commit -F .git/AGENT_COMMIT_MSG

# Output:
# "hook failed with exit code 1"
# "error: unused variable 'foo' at line 42"
# "error: missing semicolon at line 58"

# 2. Agent MUST READ the error output
# 3. Agent MUST FIX the issues
# 4. Agent stages fixed files
git add -u

# 5. Agent retries commit
git commit -F .git/AGENT_COMMIT_MSG

# 6. Clean up temp file
rm .git/AGENT_COMMIT_MSG
```

### Complete Pre-commit Hook Workflow

```bash
# Step 1: Create commit message
cat > .git/AGENT_COMMIT_MSG << 'EOF'
feat: add new feature
EOF

# Step 2: Stage files
git add .

# Step 3: Try to commit
git commit -F .git/AGENT_COMMIT_MSG

# Step 4: Check exit code
# If exit code = 0: Success! Go to cleanup
# If exit code != 0: Pre-commit hook failed

# Step 5a: If hook MODIFIED files (auto-fix)
# - Stage the modifications
git add -u
# - Retry commit
git commit -F .git/AGENT_COMMIT_MSG
# - Go to cleanup

# Step 5b: If hook REPORTED errors (validation failed)
# - Read the error output (agent should capture this)
# - Identify what files/issues need fixing
# - Use Read tool to examine the problematic files
# - Use Edit tool to fix the issues
# - Stage the fixes
git add -u
# - Retry commit
git commit -F .git/AGENT_COMMIT_MSG
# - If it fails again, repeat from Step 5b

# Step 6: Clean up temp file
rm .git/AGENT_COMMIT_MSG
```

### Common Pre-commit Failures and Fixes

#### 1. Code Formatting Issues

**Error Output:**

```
[prettier] Code style issues found in src/components/Header.tsx
[prettier] Run 'prettier --write' to fix
```

**Agent Should:**

```bash
# 1. Read error - identifies prettier issue in Header.tsx
# 2. Stage all files (prettier likely auto-fixed them)
git add -u
# 3. Retry commit
git commit -F .git/AGENT_COMMIT_MSG
```

#### 2. Linting Errors

**Error Output:**

```
[eslint] src/utils/helper.ts
  42:10  error  'unused' is assigned a value but never used  no-unused-vars
  58:5   error  Missing semicolon                            semi
```

**Agent Should:**

```bash
# 1. Read error - identifies specific issues
# 2. Use Read tool to examine src/utils/helper.ts
# 3. Fix line 42: remove unused variable
# 4. Fix line 58: add semicolon
# 5. Stage fixes
git add src/utils/helper.ts
# 6. Retry commit
git commit -F .git/AGENT_COMMIT_MSG
```

#### 3. Test Failures

**Error Output:**

```
[run-tests] Tests failed: 2 tests failed
[run-tests] FAIL src/components/Header.test.tsx
  ✕ should render correctly (5ms)
```

**Agent Should:**

```bash
# 1. Read error - test failures
# 2. Run tests to see detailed output
cd project && dotnet test
# 3. Fix the failing tests
# 4. Verify tests pass
cd project && dotnet test
# 5. Stage fixes
git add .
# 6. Retry commit
git commit -F .git/AGENT_COMMIT_MSG
```

#### 4. Schema Validation

**Error Output:**

```
[validate-schemas] Invalid JSON schema: project/schemas/event.schema.json
[validate-schemas] Error: missing required property "type"
```

**Agent Should:**

```bash
# 1. Read error - schema validation failed
# 2. Use Read tool to examine the schema
# 3. Add missing "type" property
# 4. Stage fix
git add project/schemas/event.schema.json
# 5. Retry commit
git commit -F .git/AGENT_COMMIT_MSG
```

#### 5. Build Verification

**Error Output:**

```
[build-check] Build failed with 3 errors
[build-check] CS0246: Type 'Foo' not found
```

**Agent Should:**

```bash
# 1. Read error - build failure
# 2. Fix the build errors (should have been caught earlier!)
# 3. Run build to verify
cd project && dotnet build SimWorld.sln
# 4. Stage fixes
git add .
# 5. Retry commit
git commit -F .git/AGENT_COMMIT_MSG
```

### Error Detection and Parsing

**Agent should parse these indicators:**

```bash
# Hook failed indicators:
# - Exit code != 0
# - Output contains "error:", "failed", "✕", "ERROR"
# - Output contains "hook failed"
# - Git commit did not complete

# Hook auto-fixed indicators:
# - Output contains "files were modified"
# - Output contains "auto-fixed", "reformatted", "formatted"
# - Git status shows unstaged changes after commit attempt
```

### Complete Example with Error Handling

```bash
# Attempt 1: Initial commit
git commit -F .git/AGENT_COMMIT_MSG

# Pre-commit hook output:
# [eslint] error: unused variable at line 42
# [eslint] error: missing semicolon at line 58

# Agent reads error, identifies issues
# Agent uses Read tool on problematic file
# Agent uses Edit tool to fix issues

# Attempt 2: After fixing
git add src/utils/helper.ts
git commit -F .git/AGENT_COMMIT_MSG

# Pre-commit hook output:
# [prettier] files were modified

# Agent detects auto-fix
git add -u

# Attempt 3: After staging auto-fixes
git commit -F .git/AGENT_COMMIT_MSG

# Success! Output:
# [main abc1234] feat: add new feature
#  2 files changed, 15 insertions(+), 3 deletions(-)

# Cleanup
rm .git/AGENT_COMMIT_MSG
```

### Max Retry Logic

**Agent should implement retry limits:**

```python
max_retries = 3
attempt = 0

while attempt < max_retries:
    result = git_commit()

    if result.success:
        break

    if result.auto_fixed:
        # Stage auto-fixes and retry immediately
        git_add_update()
        continue

    if result.has_errors:
        # Parse and fix errors
        errors = parse_errors(result.output)
        fix_errors(errors)
        git_add_update()
        attempt += 1
        continue

    # Unknown failure
    break

# Always cleanup
rm_temp_file()
```

### Correct Behavior Examples

#### ✅ CORRECT: Agent Handles Pre-commit Failure

```
Agent: Committing changes...
Agent: [Runs: git commit -F .git/AGENT_COMMIT_MSG]

Agent: Pre-commit hook failed with errors:
- eslint: unused variable 'temp' at line 42 in EventStore.cs
- eslint: missing semicolon at line 58

Agent: Reading EventStore.cs to fix issues...
Agent: [Uses Read tool on EventStore.cs]

Agent: Fixing line 42: removing unused variable...
Agent: Fixing line 58: adding semicolon...
Agent: [Uses Edit tool to fix both issues]

Agent: Staging fixes and retrying commit...
Agent: [Runs: git add project/contracts/EventStore.cs]
Agent: [Runs: git commit -F .git/AGENT_COMMIT_MSG]

Agent: Commit successful! Cleaning up...
Agent: [Runs: rm .git/AGENT_COMMIT_MSG]
```

#### ❌ INCORRECT: Agent Asks User to Fix

```
Agent: Committing changes...
Agent: Pre-commit hook failed with linting errors.
Agent: Please fix the linting errors and try again.
```

**Why this is wrong**: Agent should fix the errors automatically, not ask user.

### Integration with Main Workflow

Pre-commit hook handling must integrate with the complete workflow:

```bash
# 1. Make code changes
# 2. Run build and tests (from main automation rule)
cd project && dotnet build SimWorld.sln
cd project && dotnet test

# 3. Create commit message
cat > .git/AGENT_COMMIT_MSG << 'EOF'
feat: add feature
EOF

# 4. Stage files
git add .

# 5. Attempt commit (with pre-commit hook handling)
git commit -F .git/AGENT_COMMIT_MSG

# 6. If hook fails, agent automatically:
#    - Reads error output
#    - Fixes issues
#    - Stages fixes
#    - Retries commit
#    (May loop multiple times)

# 7. Clean up temp file (always runs)
rm .git/AGENT_COMMIT_MSG
```

### Commit Message Format

Follow conventional commit format:

```
<type>(<scope>): <subject>

<body>

🤖 Generated with [Claude Code](https://claude.com/claude-code)

Co-Authored-By: Claude <noreply@anthropic.com>
```

**Types**: `feat`, `fix`, `docs`, `style`, `refactor`, `test`, `chore`

**Examples**:

```
feat(events): add species evolution event handler
fix(validation): correct hash chain verification logic
docs(readme): update getting started guide
refactor(graph): simplify AQL query generation
test(events): add unit tests for causality tracking
```

### Quick Checklist for Git Commits

Before committing, agent should verify:

- [ ] Build passed (`dotnet build`)
- [ ] Tests passed (`dotnet test`)
- [ ] Changes staged (`git add`)
- [ ] Commit message created in temp file (`.git/AGENT_COMMIT_MSG`)
- [ ] Used `git commit -F .git/AGENT_COMMIT_MSG`
- [ ] Temp file removed after commit
- [ ] Commit verified (`git log -1`)

### Common Mistakes to Avoid

❌ **Don't chain commit commands**:

```bash
git add . && git commit -m "message" && rm tempfile
```

❌ **Don't use heredoc with git commit -m**:

```bash
git commit -m "$(cat <<'EOF' ...)"
```

❌ **Don't forget to remove temp file**:

```bash
git commit -F .git/AGENT_COMMIT_MSG
# Missing: rm .git/AGENT_COMMIT_MSG
```

❌ **Don't commit without verifying build/tests**:

```bash
# Missing: dotnet build && dotnet test
git commit -F .git/AGENT_COMMIT_MSG
```

## Security Hook Handling (CRITICAL - NEVER BYPASS)

**⚠️ SECURITY RULE: NEVER DISABLE OR BYPASS SECURITY HOOKS**

Agents MUST:

1. ✅ **NEVER** disable security hooks (detect-secrets, security scanners, etc.)
2. ✅ **NEVER** skip pre-commit hooks with `--no-verify`
3. ✅ **ALWAYS** investigate security failures properly
4. ✅ **DISTINGUISH** between real secrets and false positives
5. ✅ **UPDATE** `.secrets.baseline` for legitimate false positives
6. ❌ **NEVER** disable hooks to "get the commit through"

### Why This Rule Exists

**Security > Speed > Convenience**

- Disabling security hooks can allow real secrets to be committed
- Real secrets in git history are extremely dangerous and difficult to remove
- False positives can be handled properly without disabling hooks
- Professional development requires security-first thinking

### Handling detect-secrets Failures

When `detect-secrets` hook fails:

```bash
# Step 1: Commit fails with detect-secrets error
git commit -F .git/AGENT_COMMIT_MSG

# Output:
# [detect-secrets] Potential secrets detected!
# [detect-secrets] Location: build/nuke/build.ps1:70
# [detect-secrets] Type: Secret Keyword
# [detect-secrets] String: --password $env:NUKE_ENTERPRISE_TOKEN
```

**Agent MUST investigate:**

```bash
# Step 2: Agent reads the file to examine the "secret"
# Uses Read tool to examine build/nuke/build.ps1 line 70

# Step 3: Agent determines if it's a real secret or false positive

# Real Secret Example:
# password = "hardcoded_password_123"  ← REAL SECRET - MUST FIX

# False Positive Example:
# --password "$NUKE_ENTERPRISE_TOKEN"  ← ENV VAR REFERENCE - FALSE POSITIVE
```

### Handling Real Secrets

**If agent finds a REAL hardcoded secret:**

```bash
# 1. STOP - Do not commit
# 2. Remove the hardcoded secret from the file
# 3. Replace with environment variable or secure configuration
# 4. Document the change
# 5. Retry commit

# Example fix:
# Before: password = "hardcoded_secret"
# After:  password = Environment.GetEnvironmentVariable("DB_PASSWORD")
```

### Handling False Positives

**If agent confirms it's a false positive:**

```bash
# Step 1: Update .secrets.baseline to whitelist the false positive
detect-secrets scan --baseline .secrets.baseline

# This updates .secrets.baseline with current findings

# Step 2: Stage the updated baseline
git add .secrets.baseline

# Step 3: Retry commit
git commit -F .git/AGENT_COMMIT_MSG

# Step 4: Clean up
rm .git/AGENT_COMMIT_MSG
```

### Common False Positives

**Environment Variable References** (NOT real secrets):

```bash
# These are FALSE POSITIVES (safe):
--password "$ENV_VAR"
--password $env:TOKEN
password = os.getenv("PASSWORD")
password: ${DB_PASSWORD}
```

**Password Parameters** (NOT real secrets):

```python
# These are FALSE POSITIVES (safe):
def connect(username, password):  # Parameter name
    ...

# Configuration schemas
{
  "type": "object",
  "properties": {
    "password": { "type": "string" }  # Schema definition
  }
}
```

**Real Secrets** (DANGEROUS - must fix):

```bash
# These are REAL SECRETS (unsafe):
password = "admin123"
api_key = "sk-1234567890abcdef"
token = "ghp_hardcoded_github_token"
AWS_SECRET = "AKIAIOSFODNN7EXAMPLE"
```

### Complete detect-secrets Workflow

```bash
# Attempt 1: Initial commit
git commit -F .git/AGENT_COMMIT_MSG

# detect-secrets fails
# Output: Potential secrets detected in build/nuke/build.ps1:70

# Agent Investigation:
# 1. Read the file
Read tool: build/nuke/build.ps1

# 2. Examine line 70:
# --password $env:NUKE_ENTERPRISE_TOKEN

# 3. Analyze:
# - Is this a hardcoded secret? NO
# - Is this an environment variable reference? YES
# - Verdict: FALSE POSITIVE

# 4. Update baseline to whitelist
detect-secrets scan --baseline .secrets.baseline

# 5. Stage baseline
git add .secrets.baseline

# 6. Retry commit
git commit -F .git/AGENT_COMMIT_MSG

# 7. Success! Clean up
rm .git/AGENT_COMMIT_MSG
```

### ✅ CORRECT: Agent Handles False Positive

```
Agent: Committing changes...
Agent: [Runs: git commit -F .git/AGENT_COMMIT_MSG]

Agent: Pre-commit hook detect-secrets failed. Investigating...
Agent: Reading build/nuke/build.ps1 to examine the detected secret...

Agent: Found at line 70: "--password $env:NUKE_ENTERPRISE_TOKEN"
Agent: Analysis: This is an environment variable reference, not a hardcoded secret.
Agent: This is a false positive. Updating .secrets.baseline to whitelist...

Agent: [Runs: detect-secrets scan --baseline .secrets.baseline]
Agent: [Runs: git add .secrets.baseline]
Agent: [Runs: git commit -F .git/AGENT_COMMIT_MSG]

Agent: Commit successful! Cleaning up...
Agent: [Runs: rm .git/AGENT_COMMIT_MSG]
```

### ✅ CORRECT: Agent Handles Real Secret

```
Agent: Committing changes...
Agent: [Runs: git commit -F .git/AGENT_COMMIT_MSG]

Agent: Pre-commit hook detect-secrets failed. Investigating...
Agent: Reading src/config.ts to examine the detected secret...

Agent: Found at line 15: "const API_KEY = 'sk-1234567890abcdef'"
Agent: ⚠️ CRITICAL: This is a REAL hardcoded secret!

Agent: Removing hardcoded secret and replacing with environment variable...
Agent: [Uses Edit tool to replace hardcoded secret]

Agent: Updated code:
const API_KEY = process.env.API_KEY || throw new Error('API_KEY not set')

Agent: Staging fix...
Agent: [Runs: git add src/config.ts]
Agent: [Runs: git commit -F .git/AGENT_COMMIT_MSG]

Agent: Commit successful! Cleaning up...
Agent: [Runs: rm .git/AGENT_COMMIT_MSG]
```

### ❌ INCORRECT: Agent Disables Security Hook

```
Agent: Committing changes...
Agent: [Runs: git commit -F .git/AGENT_COMMIT_MSG]

Agent: Pre-commit hook detect-secrets failed.
Agent: To bypass this, I'll disable the hook...
Agent: [Edits .pre-commit-config.yaml to comment out detect-secrets]
Agent: [Runs: git commit -F .git/AGENT_COMMIT_MSG]

Agent: Commit successful!
```

**Why this is CRITICALLY WRONG:**

- **Security Risk**: Real secrets could be committed
- **Defeats Purpose**: Security hooks exist to protect the repository
- **Unprofessional**: Never bypass security for convenience
- **Dangerous Precedent**: Once disabled, hooks may stay disabled
- **Hard to Fix**: Secrets in git history require complex cleanup

### ❌ INCORRECT: Agent Uses --no-verify

```bash
# NEVER DO THIS
git commit --no-verify -F .git/AGENT_COMMIT_MSG
```

**Why this is wrong**: Bypasses ALL pre-commit hooks, including security scanning.

### Security Checklist for Agents

When detect-secrets fails:

- [ ] Read the file to examine the detected "secret"
- [ ] Determine if it's a real secret or false positive
- [ ] If real secret: Remove it, use env var, retry commit
- [ ] If false positive: Update `.secrets.baseline`, stage it, retry
- [ ] NEVER disable the detect-secrets hook
- [ ] NEVER use `--no-verify` flag

### Other Security Hooks

Similar principles apply to other security hooks:

- **npm audit**: Check for vulnerable dependencies
- **safety** (Python): Check for security vulnerabilities
- **bandit** (Python): Security linter
- **semgrep**: Static analysis for security issues

**Agent should:**

1. Investigate the security warning
2. Fix the actual security issue if it's real
3. Update configuration if it's a false positive
4. Never disable the security check

### .secrets.baseline File

The `.secrets.baseline` file tracks known false positives:

```json
{
  "version": "1.4.0",
  "filters_used": [...],
  "results": {
    "build/nuke/build.ps1": [
      {
        "type": "Secret Keyword",
        "filename": "build/nuke/build.ps1",
        "hashed_secret": "...",
        "line_number": 70,
        "is_verified": false
      }
    ]
  }
}
```

**When to update:**

- ✅ Confirmed false positives (env var references, parameter names)
- ✅ Test data or example configurations
- ✅ Documentation examples
- ❌ Real secrets (never whitelist these!)

### Emergency Procedures

**If a real secret was committed:**

1. **DO NOT** push to remote if not already pushed
2. **Immediately** remove the secret from the file
3. **Rotate** the secret (invalidate old one, generate new one)
4. **Amend** the commit if not pushed: `git commit --amend`
5. **If already pushed**: Contact security team, use `git-filter-repo` or BFG

**If in doubt**: Treat it as a real secret until proven otherwise.

### Priority Order

**When pre-commit hooks fail:**

1. **Security hooks** (detect-secrets, etc.) - HIGHEST PRIORITY
2. **Build verification** (compilation, tests)
3. **Code quality** (linters, formatters)
4. **Documentation** (spell check, link check)

**Always fix security issues first.**

## Related Documents

- **[DEVELOPMENT_WORKFLOW.md](../DEVELOPMENT_WORKFLOW.md)** - Complete workflow with automation rules
- **[CLAUDE.md](../../CLAUDE.md)** - Quick reference with automation reminders

---

**Remember**:

- **Security > Speed > Convenience** - Never compromise security for convenience
- Automation saves time, prevents errors, and maintains quality
- Always automate what can be automated, but never bypass security
