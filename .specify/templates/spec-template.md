# Specification: [Feature Name]

**Status**: Draft | In Review | Approved
**Author**: [Your Name]
**Created**: [Date]
**Last Updated**: [Date]

---

## 1. Feature Overview

### What is Being Built?

[Brief description of the feature]

### Why is it Needed?

[Problem this solves, value it provides]

### Who Will Use It?

[Target users: developers, end users, AI agents, etc.]

---

## 2. Requirements

### 2.1 Functional Requirements

#### Must Have

- [ ] Requirement 1
- [ ] Requirement 2
- [ ] Requirement 3

#### Should Have

- [ ] Requirement 4
- [ ] Requirement 5

#### Could Have (Future)

- [ ] Requirement 6
- [ ] Requirement 7

### 2.2 Non-Functional Requirements

- **Performance**: [Targets, e.g., "< 100ms query time"]
- **Scalability**: [Limits, e.g., "Handle 1M events"]
- **Security**: [Considerations]
- **Maintainability**: [Standards to follow]

### 2.3 Constraints

- Must integrate with existing event sourcing system
- Must respect canonical layer order
- Must maintain hash chain integrity
- [Other constraints]

---

## 3. User Stories

### Story 1: [Title]

**As a** [role]
**I want** [capability]
**So that** [benefit]

**Acceptance Criteria**:

- [ ] Criterion 1
- [ ] Criterion 2
- [ ] Criterion 3

---

### Story 2: [Title]

**As a** [role]
**I want** [capability]
**So that** [benefit]

**Acceptance Criteria**:

- [ ] Criterion 1
- [ ] Criterion 2

---

## 4. Success Criteria

This feature is complete when:

1. [Specific, measurable criterion]
2. [Specific, measurable criterion]
3. [Specific, measurable criterion]

### Metrics

- [How to measure success, e.g., "Query time < 100ms"]
- [User satisfaction, performance benchmarks, etc.]

---

## 5. Sim-World Integration

### Event Sourcing

**Events to Emit**:

- `EventType1` - When [trigger]
- `EventType2` - When [trigger]

**Event Payloads**:

```json
{
  "eventType": "ExampleEvent",
  "payload": {
    "field1": "value",
    "field2": 123
  }
}
```

### Graph Model

**Collections**:

- `collection_name` - [Description]

**Edges**:

- `entity1 --[edge_type]--> entity2` - [Relationship description]

### Domain Layer

- **Layer**: [World, Spatial, Geology, etc.]
- **Causality**: [What events can trigger this?]

### Canonical Time

- **Tick Range**: [When in simulation this occurs]
- **Simulation Phase**: [Geological, Biological, Cultural, etc.]

---

## 6. Edge Cases

1. **Edge Case 1**: [Scenario]

   - **Handling**: [How to address]

2. **Edge Case 2**: [Scenario]
   - **Handling**: [How to address]

---

## 7. Out of Scope

Explicitly NOT part of this feature:

- [Thing 1]
- [Thing 2]
- [Thing 3] - Consider for future enhancement

---

## 8. Dependencies

### Depends On

- [Other features or RFCs]

### Blocks

- [What this feature enables]

---

## 9. Testing Strategy

### Unit Tests

- [What to test in isolation]

### Integration Tests

- [What to test end-to-end]

### Oracle Tests

- [Determinism verification]
- [Replay tests]
- [Hash chain integrity]

---

## 10. Open Questions

- [ ] Question 1?
- [ ] Question 2?
- [ ] Question 3?

---

## Appendix

### References

- [RFC-XXX: Related Design]
- [External Resource]

### Examples

[Code examples, mockups, diagrams]
