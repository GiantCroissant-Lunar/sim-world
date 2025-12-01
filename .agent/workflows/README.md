# Sim-World Workflows

Multi-step development workflows for common sim-world tasks.

## Available Workflows

### Event System

- **[add-event-type.md](add-event-type.md)** - Add new event type to the system
- **[implement-event-handler.md](implement-event-handler.md)** - Create event handler for processing

### Schema Management

- **[add-schema-type.md](add-schema-type.md)** - Add new types to schemas
- **[version-schema.md](version-schema.md)** - Version and migrate schemas

### Graph Relationships

- **[setup-graph-relationship.md](setup-graph-relationship.md)** - Define new edge types in ArangoDB

### Development Processes

- **[commit.yaml](commit.yaml)** - Git commit workflow
- **[create-rfc.yaml](create-rfc.yaml)** - RFC creation process

## Workflow Structure

Each workflow document provides:

1. **Overview** - What the workflow accomplishes
2. **When to Use** - Scenarios for applying this workflow
3. **Prerequisites** - Required knowledge and setup
4. **Steps** - Detailed step-by-step instructions
5. **Validation** - How to verify success
6. **Common Issues** - Troubleshooting guidance
7. **Resources** - Related documentation

## Quick Reference

### When Adding Events

1. Follow [add-event-type.md](add-event-type.md)
2. Define event payload schema
3. Generate DTOs
4. Implement event handler
5. Add graph updates
6. Test with sample events

### When Modifying Schemas

1. Follow [add-schema-type.md](add-schema-type.md)
2. Update JSON schema
3. Version if breaking change
4. Generate new DTOs
5. Update mappers
6. Run validation

### When Working with Graphs

1. Follow [setup-graph-relationship.md](setup-graph-relationship.md)
2. Define edge collection
3. Create indexes
4. Write AQL queries
5. Test traversals
6. Document patterns

## Workflow YAML Format

Some workflows are defined in YAML for automation:

```yaml
# commit.yaml - Git commit workflow
name: Git Commit Workflow
steps:
  - name: Stage changes
    command: git add .
  - name: Run pre-commit hooks
    command: pre-commit run --all-files
  - name: Commit with conventional message
    command: git commit -m "{type}({scope}): {description}"
```

These can be executed via tools or used as checklists.

## See Also

- **[Commands](../commands/)** - Available automation commands
- **[Rules](../rules/)** - Development guidelines
