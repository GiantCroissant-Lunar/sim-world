# Testing & Coverage

This document describes the standard way to run tests and collect code coverage for Sim-World.

## Test projects

The solution contains three main test projects:

- **SimWorld.Tests.Unit** – fast unit tests for contracts and plugins
- **SimWorld.Tests.Integration** – integration tests (ArangoDB, etc.)
- **SimWorld.Tests.Oracle** – deterministic/oracle tests for event sourcing and replay

## Running the full test suite

From the `project/` directory:

```bash
 dotnet test SimWorld.sln
```

By default this will run unit, integration, and oracle tests.

### ArangoDB integration tests

The integration tests that hit ArangoDB are guarded by environment variables. To enable them, set:

```bash
# Example (PowerShell)
$env:SIMWORLD_ENABLE_ARANGO_TESTS = "1"
$env:SIMWORLD_ARANGO_URL = "http://juis-mac-mini:8529"
$env:SIMWORLD_ARANGO_DATABASE = "simworld"
$env:SIMWORLD_ARANGO_USERNAME = "root"
$env:SIMWORLD_ARANGO_PASSWORD = "simworld_dev"

dotnet test SimWorld.sln
```

If `SIMWORLD_ENABLE_ARANGO_TESTS` is not set to `1`, the Arango tests will be skipped.

## Code coverage (XPlat Code Coverage + Coverlet)

Code coverage is collected using the built-in **XPlat Code Coverage** collector (Coverlet under the hood).

A shared runsettings file is defined at:

- `project/SimWorld.Tests.runsettings`

This runsettings file:

- Enables XPlat Code Coverage with **cobertura** output format
- Excludes assemblies named `SimWorld.Tests.*` from coverage
- Uses default settings for all other assemblies

### Run tests with coverage

From the `project/` directory:

```bash
 dotnet test SimWorld.sln \
   --settings SimWorld.Tests.runsettings \
   --collect:"XPlat Code Coverage"
```

This will:

- Run all tests in the solution
- Produce coverage data under `TestResults/` in Cobertura format

You can point external tools (e.g., CI dashboards or local GUI tools) at the Cobertura report for visualization.

## Recommended workflow

- During development:
  - Run `dotnet test SimWorld.sln` frequently.
- Before larger merges or releases:
  - Run `dotnet test SimWorld.sln --settings SimWorld.Tests.runsettings --collect:"XPlat Code Coverage"`.
  - Inspect coverage and ensure critical projects (event sourcing, time, core, projectors) meet the desired coverage threshold (e.g., 80%+).

## Coverage viewer (ReportGenerator)

To view coverage results in a browser, you can use the [ReportGenerator](https://github.com/danielpalme/ReportGenerator) global tool. This is optional and not required for CI.

### 1. Install ReportGenerator (once per machine)

```bash
 dotnet tool install -g dotnet-reportgenerator-globaltool
```

### 2. Generate an HTML coverage report

After running tests with coverage enabled, for example:

```bash
 dotnet test SimWorld.sln \
   --settings SimWorld.Tests.runsettings \
   --collect:"XPlat Code Coverage"
```

You can aggregate all Cobertura coverage files and generate an HTML report:

```bash
 reportgenerator \
   -reports:tests/**/TestResults/**/coverage.cobertura.xml \
   -targetdir:coverage-report \
   -reporttypes:Html
```

Then open `coverage-report/index.html` in your browser to explore coverage for the Sim-World projects.

---

## Data Model Conventions

### WorldEvent.Id Format

**Standard Format**: `Guid.NewGuid().ToString("N")`

- **Representation**: 32-character lowercase hexadecimal string (no dashes)
- **Example**: `a1b2c3d4e5f6789012345678901234ab`

**Semantics**:

- **Purpose**: Opaque, globally unique identifier for referencing and debugging events
- **NOT used for ordering** - Event ordering is determined by:
  1. `Tick` (canonical simulation time)
  2. `RecordedAt` (real-world timestamp)
  3. Hash chain (`PreviousHash` → `Hash` linkage)

### World.Id Format

**Standard Format**: `world_{Guid:N}`

- **Example**: `world_a1b2c3d4e5f6789012345678901234ab`

### Rationale

- **Consistent representation** - All IDs use the same format (lowercase, no dashes) for easier parsing and debugging
- **Deterministic length** - 32 characters (vs. 36 with dashes) reduces storage overhead
- **Hash chain is integrity mechanism** - The `Hash` and `PreviousHash` fields provide cryptographic integrity; `Id` is just a lookup key

All test code and production code should use `.ToString("N")` for GUID generation to maintain consistency.

---

## Schema Validation

### JSON Schema as Source of Truth

Per [`.agent/rules/schema-management.md`](file:///.agent/rules/schema-management.md), JSON Schemas in `project/schemas/` are the authoritative source of truth for:

- [`world-event.schema.json`](file:///D:/lunar-snake/personal-work/plate-projects/sim-world/project/schemas/world-event.schema.json)
- [`lexeme.schema.json`](file:///D:/lunar-snake/personal-work/plate-projects/sim-world/project/schemas/lexeme.schema.json)
- [`glyph.schema.json`](file:///D:/lunar-snake/personal-work/plate-projects/sim-world/project/schemas/glyph.schema.json)

### Future Work: Task 2.5 - Schema Validation Hardening

> [!NOTE] > **Deferred to post-foundation**: Schema validation tests are planned as a follow-up task.

**Goal**: Ensure all JSON payloads validate against their schemas as part of the build/test pipeline.

**Planned approach**:

1. Add test project or test class: `SimWorld.Tests.Unit/Schemas/SchemaValidationTests.cs`
2. Use .NET JSON Schema validator (e.g., [JsonSchema.Net](https://github.com/gregsdennis/json-everything) or [NJsonSchema](https://github.com/RicoSuter/NJsonSchema))
3. Load example documents for each schema
4. Assert they validate without errors
5. Make `dotnet test` fail if examples deviate from schemas

This ensures schema and implementation stay in sync as the project evolves.

---

## Performance Benchmarking

### Future Work: Task 34.5 - Performance Benchmarking Infrastructure

> [!NOTE] > **Deferred to post-foundation**: Performance benchmarks are planned as a follow-up task.

**Goal**: Establish baseline performance characteristics for core primitives so future changes don't regress silently.

**Planned approach**:

1. Create `SimWorld.Tests.Perf` or `SimWorld.Benchmarks` project using [BenchmarkDotNet](https://benchmarkdotnet.org/)
2. Benchmark core operations:
   - `EventStore.AppendEvent` - Single world, many events
   - `EventRepository.QueryAsync` - Tick range filters, domain/entity filters
   - `ReplayEngine.RebuildAsync` - Small history, medium/large history
3. Document results in `docs/PERFORMANCE.md` with:
   - Rough throughput numbers (on Mac mini target)
   - How to re-run benchmarks
4. **Not run on every CI build** (too slow) - run on demand for performance investigations

This provides a performance regression safety net as the codebase grows.

---

## Concurrency Testing

### Current Coverage

**Existing test**: [`EventStoreTests.AppendEvent_ConcurrentAppends_MaintainsChainIntegrity`](file:///D:/lunar-snake/personal-work/plate-projects/sim-world/project/tests/SimWorld.Tests.Unit/EventSourcing/EventStoreTests.cs)

**What it verifies**:

- Many concurrent `AppendEvent` calls for a single world
- `PreviousHash` chain is correct (no gaps, no duplicates)
- Recomputed hashes match stored hashes
- Hash chain integrity is maintained under concurrency

**Primary concurrency guarantee**: The `EventStore`'s semaphore-based locking + hash chain logic ensures thread-safe event appending.

### Future Work: Concurrency Edge Cases

> [!NOTE] > **Planned follow-up**: Additional concurrency scenarios beyond single-world hash chain integrity.

**Proposed scenarios**:

1. **Multi-world concurrent appends** - Multiple worlds (`world_a`, `world_b`, etc.) appending concurrently; verify each world's hash chain is intact and independent
2. **WorldService-level concurrency** - Run `CreateWorldAsync` concurrently from multiple tasks; verify distinct `World.Id` and genesis events with no chain corruption

**Design note**: The most important concurrency invariant (hash chain integrity) is already covered. Upstream services (systems, WorldService) rely on `EventStore` guarantees and avoid extra shared mutable state.
