# Sim-World Commands

AI agent commands specific to sim-world development.

## Available Commands

### Schema & DTO Management

#### `generate-dtos`

Generate C# DTOs from JSON schemas using QuickType.

**Usage:**

```bash
task generate-dtos
```

**What it does:**

1. Reads all `*.schema.json` files in `project/schemas/`
2. Runs QuickType to generate C# DTOs
3. Outputs to `project/contracts/SimWorld.Abstractions/Generated/`
4. Generates mappers if templates exist

**When to use:**

- After modifying any JSON schema
- After pulling schema changes from git
- Before building if DTOs are out of sync

**See:** [Schema Management Rules](../rules/schema-management.md)

---

#### `validate-schemas`

Validate all JSON schemas for correctness.

**Usage:**

```bash
task validate-schemas
```

**What it does:**

1. Validates each schema against JSON Schema Draft 07
2. Checks for circular references
3. Validates `$ref` integrity
4. Reports any errors

**When to use:**

- Before committing schema changes
- When debugging schema issues
- As part of CI/CD pipeline

---

### Event Processing

#### `replay-events`

Replay event chain to reconstruct world state.

**Usage:**

```bash
task replay-events -- --world-id=<worldId> --up-to-tick=<tick>
```

**What it does:**

1. Loads all events for specified world
2. Replays events in order up to specified tick
3. Rebuilds projections (species, languages, cultures)
4. Updates graph database state
5. Saves snapshots for performance

**Options:**

- `--world-id`: World ID to replay (required)
- `--up-to-tick`: Stop at this tick (optional, default: all events)
- `--from-tick`: Start from this tick (optional, default: 0)
- `--validate`: Verify hash chain integrity (optional)
- `--save-snapshot`: Save snapshot at end (optional)

**When to use:**

- After bulk event import
- To rebuild corrupted projections
- For time-travel debugging
- To generate snapshots

---

#### `validate-hash-chain`

Verify hash chain integrity for a world.

**Usage:**

```bash
task validate-hash-chain -- --world-id=<worldId>
```

**What it does:**

1. Loads all events for specified world
2. Verifies each event's hash matches computed hash
3. Checks previous hash references are correct
4. Reports any breaks in the chain

**When to use:**

- After importing events from external source
- To verify database integrity
- After database migrations
- As periodic health check

---

### World State Management

#### `export-world`

Export world state to JSON files.

**Usage:**

```bash
task export-world -- --world-id=<worldId> --output=<directory>
```

**What it does:**

1. Exports all events to JSON file
2. Exports current projections (species, languages, cultures)
3. Exports graph relationships
4. Creates manifest file with metadata

**Options:**

- `--world-id`: World ID to export (required)
- `--output`: Output directory (default: `exports/<worldId>`)
- `--include-snapshots`: Include snapshot data (optional)
- `--up-to-tick`: Export state at specific tick (optional)

**When to use:**

- Before major changes (backup)
- To share worlds with others
- For archival purposes
- To migrate between environments

---

#### `import-world`

Import world from JSON files.

**Usage:**

```bash
task import-world -- --input=<directory> --validate
```

**What it does:**

1. Loads events from JSON file
2. Validates hash chain integrity
3. Replays events to build projections
4. Updates graph database
5. Verifies consistency

**Options:**

- `--input`: Input directory (required)
- `--validate`: Validate hash chain (recommended)
- `--skip-replay`: Import events only, don't rebuild projections
- `--world-id`: Override world ID (optional)

**When to use:**

- Restoring from backup
- Loading shared worlds
- Migrating between environments
- Testing with sample data

---

### Development Utilities

#### `generate-sample-world`

Generate a sample world for testing.

**Usage:**

```bash
task generate-sample-world -- --seed=<seed> --ticks=<count>
```

**What it does:**

1. Creates a new world with specified seed
2. Simulates specified number of ticks
3. Generates events for species, languages, cultures
4. Saves to database

**Options:**

- `--seed`: Root seed (default: random)
- `--ticks`: Number of ticks to simulate (default: 10000)
- `--species-count`: Initial species count (default: 5)
- `--language-count`: Initial languages (default: 3)

**When to use:**

- Creating test data
- Demonstrating features
- Performance testing
- Development examples

---

#### `analyze-events`

Analyze event distribution and patterns.

**Usage:**

```bash
task analyze-events -- --world-id=<worldId>
```

**What it does:**

1. Loads all events for world
2. Counts events by type
3. Analyzes event density over time
4. Identifies causal chains
5. Reports statistics

**Output:**

- Event type distribution
- Events per domain layer
- Average events per tick
- Longest causal chains
- Most significant events

**When to use:**

- Understanding world complexity
- Debugging event emission
- Optimizing simulation performance
- Identifying bottlenecks

---

### Database Operations

#### `init-database`

Initialize ArangoDB with required collections and indexes.

**Usage:**

```bash
task init-database
```

**What it does:**

1. Creates document collections (worlds, events, species, etc.)
2. Creates edge collections (evolves_from, derived_from, etc.)
3. Creates indexes for performance
4. Sets up graph definitions
5. Validates connectivity

**When to use:**

- First-time database setup
- After database reset
- When adding new collections
- As part of deployment

---

#### `migrate-database`

Run database migrations.

**Usage:**

```bash
task migrate-database -- --from-version=<version> --to-version=<version>
```

**What it does:**

1. Identifies required migrations
2. Backs up data
3. Runs migration scripts
4. Validates data integrity
5. Updates schema version

**When to use:**

- After schema changes
- When upgrading system
- During deployment
- For data transformations

---

## Command Implementation

All commands are implemented in the `scripts/` directory:

- `scripts/generate-dtos.ps1` - DTO generation
- `scripts/validate-schemas.py` - Schema validation
- `scripts/replay-events.ps1` - Event replay
- `scripts/export-world.ps1` - World export
- Additional scripts as needed

Commands are registered in `Taskfile.yml` for easy execution via `task <command>`.

## See Also

- **[Workflows](../workflows/)** - Multi-step processes using these commands
- **[Rules](../rules/)** - Guidelines for when to use commands
- **[RFC-002](../../docs/rfcs/002-event-sourcing-hash-chain.md)** - Event processing details
