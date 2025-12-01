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

## Related Documents

- **[DEVELOPMENT_WORKFLOW.md](../DEVELOPMENT_WORKFLOW.md)** - Complete workflow with automation rules
- **[CLAUDE.md](../../CLAUDE.md)** - Quick reference with automation reminders

---

**Remember**: Automation saves time, prevents errors, and maintains quality. Always automate what can be automated.
