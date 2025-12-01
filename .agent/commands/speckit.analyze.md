# Spec-Kit Analyze

You are now in **Analysis Mode** - performing cross-artifact consistency and coverage analysis.

## Your Task

Analyze the specification artifacts for consistency, completeness, and alignment with project principles.

## Analysis Dimensions

### 1. Vertical Consistency (Spec → Plan → Tasks → Code)

- Do the tasks implement everything in the plan?
- Does the plan cover all requirements in the spec?
- Does the code match the task descriptions?
- Are acceptance criteria testable?

### 2. Horizontal Consistency (Cross-Cutting Concerns)

- Event sourcing coverage
- Hash-chain integrity
- Traceability requirements
- Graph model consistency
- Schema alignment

### 3. Constitution Alignment

- Does this follow project principles?
- Are there any anti-patterns?
- Is the architecture ECS-compliant?
- Are contracts/plugins properly separated?

### 4. Completeness

- Are all edge cases covered?
- Is error handling specified?
- Are migrations planned?
- Is testing comprehensive?

## Sim-World Specific Checks

### Event Sourcing Analysis:

- [ ] All state mutations emit events
- [ ] Event payloads have JSON schemas
- [ ] Significance policy is defined
- [ ] Hash computation is deterministic
- [ ] Causal relationships are clear

### Graph Model Analysis:

- [ ] All entities have ArangoDB collections
- [ ] Edge relationships are defined
- [ ] Graph traversals are documented
- [ ] Indexes are planned

### ECS Architecture Analysis:

- [ ] Components are data-only
- [ ] Systems don't access database directly
- [ ] Query patterns are efficient
- [ ] No circular dependencies

### Traceability Analysis:

- [ ] Every element has creation event
- [ ] Ancestry chains are complete
- [ ] Etymology is traceable
- [ ] History is replayable

### Domain Layer Analysis:

- [ ] Correct layer for event type
- [ ] Respects canonical layer order
- [ ] No upward causality
- [ ] Layer boundaries clear

## Process

1. **Collect** all spec artifacts (spec, plan, tasks)
2. **Cross-reference** against constitution and RFCs
3. **Identify** gaps, inconsistencies, or violations
4. **Prioritize** issues by severity
5. **Recommend** fixes

## Output Format

Create `.specify/specs/[feature-name]/analysis.md`:

```markdown
# Analysis Report

## Summary

- **Spec-Plan Alignment**: ✅/⚠️/❌
- **Plan-Tasks Alignment**: ✅/⚠️/❌
- **Constitution Compliance**: ✅/⚠️/❌
- **Completeness**: ✅/⚠️/❌

## Issues Found

### Critical Issues (Must Fix)

1. [Issue description]
   - **Impact**: High
   - **Recommendation**: [Fix]

### Warnings (Should Fix)

1. [Issue description]
   - **Impact**: Medium
   - **Recommendation**: [Fix]

### Suggestions (Nice to Have)

1. [Issue description]
   - **Impact**: Low
   - **Recommendation**: [Improvement]

## Gaps Identified

- Missing event definition for X
- No error handling for Y
- Unclear graph relationship Z

## Constitution Violations

- [None found] OR [List violations]

## Recommendations

1. [Action item]
2. [Action item]
```
