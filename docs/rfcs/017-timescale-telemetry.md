# RFC-017: TimescaleDB Time-Series Telemetry

## Status: Draft

## Author: (Planning Document)

## Created: 2025-12-03

## Depends On: RFC-001, RFC-002, RFC-009

---

## 1. Overview

This RFC proposes adding **TimescaleDB** as a time-series database for high-frequency telemetry and metrics in Sim-World, complementing the existing ArangoDB event store.

**Key concepts:**

1. **Dual Storage Strategy** - Events in ArangoDB, metrics in TimescaleDB
2. **Telemetry Projection** - Derive time-series metrics from `WorldEvent` stream
3. **High-Frequency Data** - Store per-tick measurements (climate, population, geology)
4. **Time-Series Analytics** - Trend analysis, aggregations, downsampling
5. **Zero Infrastructure Cost** - Leverage existing PostgreSQL (used for Letta)

**Why TimescaleDB?**

- PostgreSQL extension (not a separate database)
- Already running PostgreSQL with PostGIS for Letta agent memory
- Single image upgrade: `postgis/postgis` → `timescale/timescaledb-ha` (includes PostGIS)
- 10-100x compression for time-series data
- Built-in aggregation, downsampling, retention policies

---

## 2. Critical Principle: Telemetry is NEVER Source of Truth

**⚠️ IMPORTANT: Read this first before implementing anything.**

TimescaleDB metrics are **derived, analytics-only data**. They are NOT part of the canonical world state.

### 2.1 What This Means

✅ **Correct uses of telemetry:**

- Debugging: "Why did this species die off?"
- Visualization: Charts showing temperature trends over 10k ticks
- Analytics: Correlation between climate and population
- Performance monitoring: Query speed, projection lag

❌ **NEVER use telemetry for:**

- Simulation logic (don't read population from TimescaleDB to drive sim)
- World state (canonical state comes from projecting events)
- Event validation (hash chain verification stays in ArangoDB)
- Cross-world queries that affect gameplay/generation

### 2.2 Recovery Story

**If TimescaleDB data is lost or corrupted:**

- ✅ World is still valid (events are safe in ArangoDB)
- ✅ Can rebuild all metrics by replaying events through telemetry projectors
- ✅ No impact on simulation correctness

**If ArangoDB event store is lost:**

- ❌ World is gone (cannot recover)
- ❌ Hash chain broken
- ❌ Cannot rebuild state

**Telemetry is ephemeral. Events are eternal.**

### 2.3 Architectural Boundary

```
┌────────────────────────────────────────────┐
│          CANONICAL WORLD STATE              │
│                                             │
│  ArangoDB Event Store + Projections        │
│  • WorldEvent (hash-chained)                │
│  • Entities (current state)                 │
│  • Graph relationships                      │
│  • Source of truth                          │
└────────────────┬───────────────────────────┘
                 │
                 │ Events flow out →
                 │ (one-way, read-only)
                 ↓
┌────────────────────────────────────────────┐
│         ANALYTICS & TELEMETRY               │
│                                             │
│  TimescaleDB Metrics (derived)             │
│  • Climate trends                           │
│  • Population history                       │
│  • Geology measurements                     │
│  • NOT authoritative                        │
└────────────────────────────────────────────┘
```

**Never create a path from TimescaleDB back to simulation logic.**

### 2.4 CanonicalTick ↔ Timestamp Mapping

**CRITICAL: Time conversion must be centralized.**

TimescaleDB hypertables use `TIMESTAMPTZ` (PostgreSQL timestamp), but sim-world uses `CanonicalTick` (RFC-004) as the primary time dimension.

**Required approach:**

1. Create a centralized time mapping service (e.g., `ICanonicalTimeService`)
2. This service knows:
   - Tick duration (e.g., 1 tick = 1 second, or variable based on world scale)
   - World epoch (starting timestamp)
   - Calendar conversions (if using calendar dates from RFC-004)
3. **ALL** telemetry projectors MUST use this service for time conversion
4. **NEVER** hardcode `tick * 1 second` or similar conversions

**Example interface:**

```csharp
namespace SimWorld.Abstractions.Time;

/// <summary>
/// Centralized service for converting between CanonicalTick and real timestamps.
/// </summary>
public interface ICanonicalTimeService
{
    /// <summary>
    /// Convert a canonical tick to a timestamp for TimescaleDB.
    /// </summary>
    DateTimeOffset TickToTimestamp(string worldId, long tick);

    /// <summary>
    /// Convert a timestamp back to canonical tick (for queries).
    /// </summary>
    long TimestampToTick(string worldId, DateTimeOffset timestamp);

    /// <summary>
    /// Get the tick duration for a world (may vary by world scale).
    /// </summary>
    TimeSpan GetTickDuration(string worldId);
}
```

**Why this matters:**

- Different worlds may have different tick durations (e.g., fast-forward mode)
- Calendars in RFC-004 may not align with Unix epoch
- Changing time scale later breaks all hardcoded conversions

**Implementation note:** Until `ICanonicalTimeService` exists, telemetry projectors use a placeholder (see section 5.2), but this MUST be refactored before production use.

---

## 3. The Problem

### 3.1 Event Store Limitations for High-Frequency Data

**Current architecture (ArangoDB only):**

```
Simulation Tick
      ↓
  WorldEvent (every significant change)
      ↓
  ArangoDB Event Store
      ↓
  Query for analytics (slow for large ranges)
```

**Challenges:**

| Use Case               | Problem with Event-Only Storage                              |
| ---------------------- | ------------------------------------------------------------ |
| **Climate tracking**   | Storing temperature/rainfall every tick → millions of events |
| **Population metrics** | Per-species counts every tick → inefficient queries          |
| **Trend analysis**     | "Average temperature over 10k ticks" → slow aggregation      |
| **Downsampling**       | No built-in compression for old data                         |
| **Range queries**      | ArangoDB not optimized for time-range scans                  |

### 3.2 Query Patterns Requiring Time-Series DB

**Analytics queries that are slow/expensive on event store:**

```aql
// ArangoDB - Aggregate 10k events (slow)
FOR event IN WorldEvents
  FILTER event.tick >= 1000 AND event.tick <= 11000
    AND event.eventType == "ClimateUpdated"
  COLLECT region = event.entityId
  AGGREGATE avgTemp = AVERAGE(event.payload.temperature)
  RETURN { region, avgTemp }
```

**Same query in TimescaleDB (fast):**

```sql
-- TimescaleDB - Time-bucket aggregation (optimized)
SELECT region_id,
       time_bucket('1000 ticks', time) AS period,
       AVG(temperature) as avg_temp
FROM climate_metrics
WHERE time BETWEEN tick_to_time(1000) AND tick_to_time(11000)
GROUP BY region_id, period
ORDER BY period;
```

**Performance difference:** 10-100x faster for large time ranges.

### 3.3 Storage Efficiency

**Example: 1 million ticks, 100 regions, climate metrics:**

| Storage             | Size (uncompressed) | Size (compressed) | Compression       |
| ------------------- | ------------------- | ----------------- | ----------------- |
| **ArangoDB events** | ~50 GB              | ~50 GB            | None (JSON docs)  |
| **TimescaleDB**     | ~50 GB              | ~2-5 GB           | 10-20x (columnar) |

**Savings:** 90-95% storage reduction for telemetry data.

---

## 3. Proposed Architecture

### 3.1 Dual Storage Strategy

```
┌─────────────────────────────────────────────────────┐
│              Simulation Tick Execution               │
└────────────────┬────────────────────────────────────┘
                 │
        ┌────────┴──────────┐
        ↓                   ↓
┌───────────────┐   ┌──────────────────┐
│ WorldEvent    │   │ Telemetry Metrics│
│ (significant) │   │ (high-frequency) │
└───────┬───────┘   └────────┬─────────┘
        ↓                    ↓
┌───────────────┐   ┌──────────────────┐
│  ArangoDB     │   │  TimescaleDB     │
│  Event Store  │   │  Metrics Store   │
├───────────────┤   ├──────────────────┤
│ • Events      │   │ • Climate        │
│ • Entities    │   │ • Population     │
│ • Graph edges │   │ • Geology        │
│ • Hash chain  │   │ • Resources      │
└───────────────┘   └──────────────────┘
        ↓                    ↓
┌───────────────┐   ┌──────────────────┐
│ Materialized  │   │ Time-Series      │
│ State Views   │   │ Analytics        │
│ (RFC-009)     │   │ (This RFC)       │
└───────────────┘   └──────────────────┘
```

### 3.2 Clear Separation of Concerns

| Aspect            | ArangoDB                               | TimescaleDB                    |
| ----------------- | -------------------------------------- | ------------------------------ |
| **Purpose**       | Event sourcing, entity state           | High-frequency telemetry       |
| **Data Type**     | Significant events (discrete)          | Continuous measurements        |
| **Write Pattern** | Append-only events                     | Batch inserts (per tick)       |
| **Query Pattern** | Graph traversal, entity lookup         | Time-range aggregation         |
| **Retention**     | Permanent (hash chain)                 | Configurable (downsampling)    |
| **Examples**      | `LanguageEvolved`, `SettlementFounded` | Temperature, population counts |

### 3.3 Integration with Existing PostgreSQL

**Current docker-compose.yml:**

```yaml
postgres:
  image: postgis/postgis:16-3.4-alpine
  environment:
    POSTGRES_DB: letta
  # Currently: Letta agent memory only
```

**Proposed change:**

```yaml
postgres:
  image: timescale/timescaledb-ha:pg16 # ← Single line change
  environment:
    POSTGRES_DB: letta
  # Now provides:
  #   ✅ PostgreSQL 16
  #   ✅ PostGIS (geospatial)
  #   ✅ TimescaleDB (time-series)
  #   ✅ Letta memory (existing)
  #   ✅ Sim-world telemetry (new)
```

**Schema isolation:**

```
postgres (container)
├── letta (database)
│   ├── public (schema) ← Letta agent memory (existing)
│   └── simworld (schema) ← Sim-world telemetry (new)
│       ├── climate_metrics (hypertable)
│       ├── population_metrics (hypertable)
│       ├── geology_metrics (hypertable)
│       └── resource_metrics (hypertable)
```

---

## 4. TimescaleDB Hypertables

### 4.1 Climate Metrics

**Schema:**

```sql
CREATE TABLE simworld.climate_metrics (
    time TIMESTAMPTZ NOT NULL,
    world_id TEXT NOT NULL,
    tick BIGINT NOT NULL,
    region_id TEXT NOT NULL,

    -- Measurements
    temperature DOUBLE PRECISION,
    rainfall DOUBLE PRECISION,
    humidity DOUBLE PRECISION,
    wind_speed DOUBLE PRECISION,
    atmospheric_pressure DOUBLE PRECISION,

    -- Metadata
    recorded_at TIMESTAMPTZ DEFAULT NOW()
);

-- Convert to hypertable (TimescaleDB magic)
SELECT create_hypertable(
    'simworld.climate_metrics',
    'time',
    chunk_time_interval => INTERVAL '1 day'  -- ~86400 ticks if 1 tick/second
);

-- Indexes for common queries
CREATE INDEX idx_climate_world_region ON simworld.climate_metrics (world_id, region_id, time DESC);
CREATE INDEX idx_climate_tick ON simworld.climate_metrics (tick);

-- Compression policy (after 7 days, compress to 10-20x smaller)
ALTER TABLE simworld.climate_metrics SET (
    timescaledb.compress,
    timescaledb.compress_segmentby = 'world_id, region_id',
    timescaledb.compress_orderby = 'time DESC'
);

SELECT add_compression_policy('simworld.climate_metrics', INTERVAL '7 days');

-- Retention policy (optional: delete data older than 1 year)
SELECT add_retention_policy('simworld.climate_metrics', INTERVAL '1 year');
```

### 4.2 Population Metrics

```sql
CREATE TABLE simworld.population_metrics (
    time TIMESTAMPTZ NOT NULL,
    world_id TEXT NOT NULL,
    tick BIGINT NOT NULL,

    -- Entity
    entity_type TEXT NOT NULL,  -- 'Species', 'Settlement', 'Culture'
    entity_id TEXT NOT NULL,
    region_id TEXT,

    -- Measurements
    population BIGINT,
    birth_rate DOUBLE PRECISION,
    death_rate DOUBLE PRECISION,
    migration_rate DOUBLE PRECISION,

    recorded_at TIMESTAMPTZ DEFAULT NOW()
);

SELECT create_hypertable('simworld.population_metrics', 'time');

CREATE INDEX idx_pop_entity ON simworld.population_metrics (entity_type, entity_id, time DESC);

ALTER TABLE simworld.population_metrics SET (
    timescaledb.compress,
    timescaledb.compress_segmentby = 'world_id, entity_type, entity_id'
);

SELECT add_compression_policy('simworld.population_metrics', INTERVAL '7 days');
```

### 4.3 Geology Metrics

```sql
CREATE TABLE simworld.geology_metrics (
    time TIMESTAMPTZ NOT NULL,
    world_id TEXT NOT NULL,
    tick BIGINT NOT NULL,

    -- Plate
    plate_id TEXT NOT NULL,

    -- Measurements
    velocity_x DOUBLE PRECISION,  -- mm/year equivalent
    velocity_y DOUBLE PRECISION,
    stress_level DOUBLE PRECISION,  -- 0.0 to 1.0
    elevation_change DOUBLE PRECISION,

    -- Events (derived)
    earthquake_magnitude DOUBLE PRECISION,  -- NULL if no quake
    volcanic_activity DOUBLE PRECISION,     -- NULL if no activity

    recorded_at TIMESTAMPTZ DEFAULT NOW()
);

SELECT create_hypertable('simworld.geology_metrics', 'time');

CREATE INDEX idx_geo_plate ON simworld.geology_metrics (plate_id, time DESC);

ALTER TABLE simworld.geology_metrics SET (
    timescaledb.compress,
    timescaledb.compress_segmentby = 'world_id, plate_id'
);

SELECT add_compression_policy('simworld.geology_metrics', INTERVAL '7 days');
```

### 4.4 Resource Metrics

```sql
CREATE TABLE simworld.resource_metrics (
    time TIMESTAMPTZ NOT NULL,
    world_id TEXT NOT NULL,
    tick BIGINT NOT NULL,
    region_id TEXT NOT NULL,

    -- Resources
    water_availability DOUBLE PRECISION,
    vegetation_density DOUBLE PRECISION,
    mineral_richness DOUBLE PRECISION,
    soil_fertility DOUBLE PRECISION,

    recorded_at TIMESTAMPTZ DEFAULT NOW()
);

SELECT create_hypertable('simworld.resource_metrics', 'time');

CREATE INDEX idx_resource_region ON simworld.resource_metrics (region_id, time DESC);

ALTER TABLE simworld.resource_metrics SET (
    timescaledb.compress,
    timescaledb.compress_segmentby = 'world_id, region_id'
);

SELECT add_compression_policy('simworld.resource_metrics', INTERVAL '7 days');
```

---

## 5. Data Flow & Projection

### 5.1 Telemetry Projector Pattern

**New projector interface:**

```csharp
namespace SimWorld.Abstractions.Telemetry;

/// <summary>
/// Projects events into time-series metrics.
/// </summary>
public interface ITelemetryProjector
{
    /// <summary>
    /// Event types this projector handles.
    /// </summary>
    IReadOnlySet<string> HandledEventTypes { get; }

    /// <summary>
    /// Project event into time-series metrics.
    /// </summary>
    Task ProjectAsync(WorldEvent evt, ITelemetryContext context, CancellationToken ct = default);
}

/// <summary>
/// Context for telemetry projection operations.
/// </summary>
public interface ITelemetryContext
{
    string WorldId { get; }
    CanonicalTick CurrentTick { get; }

    /// <summary>
    /// Write metrics to TimescaleDB.
    /// </summary>
    Task WriteMetricsAsync<T>(string table, IEnumerable<T> metrics, CancellationToken ct = default);
}
```

### 5.2 Example: Climate Telemetry Projector

```csharp
namespace SimWorld.Projectors.Telemetry;

public class ClimateTelemetryProjector : ITelemetryProjector
{
    public IReadOnlySet<string> HandledEventTypes => new HashSet<string>
    {
        "ClimateShifted",
        "TemperatureChanged",
        "RainfallChanged",
        "SeasonalCycleUpdated"
    };

    public async Task ProjectAsync(WorldEvent evt, ITelemetryContext ctx, CancellationToken ct)
    {
        // Extract climate data from event payload
        var climateData = evt.Payload.Deserialize<ClimateEventData>();

        if (climateData == null) return;

        // Create metric records
        var metrics = climateData.RegionUpdates.Select(update => new ClimateMetric
        {
            Time = TickToTimestamp(evt.Tick),
            WorldId = evt.WorldId,
            Tick = evt.Tick,
            RegionId = update.RegionId,
            Temperature = update.Temperature,
            Rainfall = update.Rainfall,
            Humidity = update.Humidity,
            WindSpeed = update.WindSpeed,
            AtmosphericPressure = update.Pressure
        });

        // Batch write to TimescaleDB
        await ctx.WriteMetricsAsync("climate_metrics", metrics, ct);
    }

    private static DateTimeOffset TickToTimestamp(long tick)
    {
        // IMPORTANT: Use centralized time mapping from RFC-004 CanonicalTick
        // DO NOT hardcode tick-to-timestamp conversion here.
        // This should delegate to ICanonicalTimeService or similar.
        //
        // Example (once ICanonicalTimeService exists):
        // return _timeService.TickToTimestamp(worldId, tick);
        //
        // For now (placeholder):
        return DateTimeOffset.UnixEpoch.AddSeconds(tick);
    }
}
```

### 5.3 Batch Writing Strategy

**Per-tick batching:**

```csharp
public class TelemetryBatchWriter : IDisposable
{
    private readonly NpgsqlConnection _connection;
    private readonly Dictionary<string, List<object>> _batches = new();

    public async Task WriteMetricsAsync<T>(string table, IEnumerable<T> metrics, CancellationToken ct)
    {
        if (!_batches.ContainsKey(table))
            _batches[table] = new List<object>();

        _batches[table].AddRange(metrics.Cast<object>());

        // Flush if batch size exceeds threshold
        if (_batches[table].Count >= 1000)
        {
            await FlushAsync(table, ct);
        }
    }

    private async Task FlushAsync(string table, CancellationToken ct)
    {
        if (!_batches.TryGetValue(table, out var batch) || batch.Count == 0)
            return;

        // Use COPY for bulk insert (fastest method)
        using var writer = _connection.BeginBinaryImport(
            $"COPY simworld.{table} FROM STDIN (FORMAT BINARY)"
        );

        foreach (var metric in batch)
        {
            await WriteMetricAsync(writer, metric, ct);
        }

        await writer.CompleteAsync(ct);
        batch.Clear();
    }

    public void Dispose()
    {
        // Flush all remaining batches
        foreach (var table in _batches.Keys)
        {
            FlushAsync(table, CancellationToken.None).Wait();
        }
    }
}
```

### 5.4 Orchestrator Integration

**Where telemetry projectors fit in the event processing pipeline:**

```
Simulation Tick Cycle
        ↓
┌───────────────────┐
│ ECS Systems Run   │
│ (Generate Events) │
└────────┬──────────┘
         ↓
┌─────────────────────────────────┐
│ Event Store (ArangoDB)          │
│ • Append events                 │
│ • Update hash chain             │
└────────┬────────────────────────┘
         ↓
┌─────────────────────────────────┐
│ State Projectors (RFC-009)      │
│ • Update materialized views     │
│ • Update entity state           │
│ (ArangoDB collections)          │
└────────┬────────────────────────┘
         ↓
┌─────────────────────────────────┐
│ Telemetry Projectors (This RFC) │
│ • Derive metrics from events    │
│ • Batch write to TimescaleDB    │
│ (Parallel, can be async)        │
└─────────────────────────────────┘
```

**Execution order:**

1. **ECS tick** → Generate `WorldEvent` instances
2. **Append to event store** → Write to ArangoDB, update hash chain (critical path)
3. **State projectors** → Update current-state views (critical path)
4. **Telemetry projectors** → Write metrics (non-critical, can be async/batched)

**Key points:**

- **Telemetry projectors run AFTER state projectors** (state is more critical)
- **Telemetry can lag behind** (if TimescaleDB is slow, sim continues)
- **Telemetry can be async/batched** (e.g., every 100 ticks instead of every tick)
- **Failure in telemetry does NOT halt simulation** (log error, continue)

**Example orchestrator pseudocode:**

```csharp
public async Task RunSimulationCycleAsync(CanonicalTick tick)
{
    // 1. Run ECS systems (generate events)
    var events = await _ecsWorld.TickAsync(tick);

    // 2. Append events to ArangoDB (CRITICAL - must succeed)
    await _eventStore.AppendAsync(events);

    // 3. Run state projectors (CRITICAL - updates materialized views)
    await _stateProjectorPipeline.ProjectAsync(events);

    // 4. Run telemetry projectors (NON-CRITICAL - fire and forget)
    _ = Task.Run(async () =>
    {
        try
        {
            await _telemetryProjectorPipeline.ProjectAsync(events);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Telemetry projection failed for tick {Tick}", tick);
            // Don't throw - telemetry failure is not fatal
        }
    });

    // Continue simulation (don't wait for telemetry)
}
```

**Checkpoint tracking:**

To handle restarts and ensure telemetry doesn't fall too far behind:

```csharp
public interface ITelemetryCheckpoint
{
    /// <summary>
    /// Get the last tick successfully projected to telemetry.
    /// </summary>
    Task<long?> GetLastProjectedTickAsync(string worldId);

    /// <summary>
    /// Update the telemetry checkpoint.
    /// </summary>
    Task SetLastProjectedTickAsync(string worldId, long tick);
}

// On startup, catch up telemetry from checkpoint
public async Task CatchUpTelemetryAsync(string worldId)
{
    var lastProjectedTick = await _checkpoint.GetLastProjectedTickAsync(worldId) ?? 0;
    var currentTick = await _eventStore.GetLatestTickAsync(worldId);

    if (currentTick > lastProjectedTick)
    {
        _logger.LogInformation(
            "Telemetry is behind by {Lag} ticks, catching up...",
            currentTick - lastProjectedTick
        );

        // Replay events from checkpoint to current
        await foreach (var evt in _eventStore.GetEventsAsync(worldId, lastProjectedTick + 1, currentTick))
        {
            await _telemetryProjectorPipeline.ProjectAsync(new[] { evt });
        }

        await _checkpoint.SetLastProjectedTickAsync(worldId, currentTick);
    }
}
```

---

## 6. Time-Series Analytics

### 6.1 Continuous Aggregates (Pre-Computed Rollups)

**Problem:** Querying raw metrics over 1M ticks is slow.

**Solution:** Continuous aggregates (materialized views that auto-update).

```sql
-- 100-tick rollups (for visualization)
CREATE MATERIALIZED VIEW simworld.climate_hourly
WITH (timescaledb.continuous) AS
SELECT
    time_bucket('100 ticks'::INTERVAL, time) AS bucket,
    world_id,
    region_id,
    AVG(temperature) as avg_temp,
    MIN(temperature) as min_temp,
    MAX(temperature) as max_temp,
    AVG(rainfall) as avg_rainfall,
    COUNT(*) as sample_count
FROM simworld.climate_metrics
GROUP BY bucket, world_id, region_id;

-- Refresh policy (auto-update every 1000 ticks)
SELECT add_continuous_aggregate_policy('simworld.climate_hourly',
    start_offset => INTERVAL '2000 ticks',
    end_offset => INTERVAL '100 ticks',
    schedule_interval => INTERVAL '1000 ticks'
);

-- 1000-tick rollups (for long-term analysis)
CREATE MATERIALIZED VIEW simworld.climate_daily
WITH (timescaledb.continuous) AS
SELECT
    time_bucket('1000 ticks'::INTERVAL, time) AS bucket,
    world_id,
    region_id,
    AVG(temperature) as avg_temp,
    STDDEV(temperature) as temp_variance,
    AVG(rainfall) as avg_rainfall
FROM simworld.climate_metrics
GROUP BY bucket, world_id, region_id;
```

**Query performance:**

```sql
-- Query 10k ticks from raw table (slow: scans millions of rows)
SELECT AVG(temperature) FROM climate_metrics
WHERE tick BETWEEN 1000 AND 11000;
-- Execution time: ~500ms

-- Query from continuous aggregate (fast: scans 100 pre-computed rows)
SELECT AVG(avg_temp) FROM climate_hourly
WHERE bucket BETWEEN tick_to_time(1000) AND tick_to_time(11000);
-- Execution time: ~5ms
```

**100x speedup** for common analytics queries.

### 6.2 Useful Time-Series Queries

**Temperature trends:**

```sql
-- Find regions with rising temperatures
SELECT region_id,
       regr_slope(temperature, EXTRACT(EPOCH FROM time)) as temp_trend
FROM simworld.climate_metrics
WHERE tick > current_tick - 10000
GROUP BY region_id
HAVING regr_slope(temperature, EXTRACT(EPOCH FROM time)) > 0.01
ORDER BY temp_trend DESC;
```

**Population crash detection:**

```sql
-- Detect sudden population drops (>50% in 100 ticks)
SELECT entity_id,
       tick,
       population,
       LAG(population) OVER (PARTITION BY entity_id ORDER BY tick) as prev_pop,
       (population - LAG(population) OVER (PARTITION BY entity_id ORDER BY tick)) /
           LAG(population) OVER (PARTITION BY entity_id ORDER BY tick) as change_pct
FROM simworld.population_metrics
WHERE change_pct < -0.5;
```

**Earthquake correlation with stress:**

```sql
-- Find plates with high stress levels before earthquakes
SELECT plate_id,
       AVG(stress_level) as avg_stress_before_quake
FROM simworld.geology_metrics
WHERE time BETWEEN (SELECT time FROM geology_metrics WHERE earthquake_magnitude > 0) - INTERVAL '100 ticks'
              AND (SELECT time FROM geology_metrics WHERE earthquake_magnitude > 0)
GROUP BY plate_id;
```

**Climate-population correlation:**

```sql
-- Correlation between rainfall and population growth
SELECT
    c.region_id,
    CORR(c.rainfall, p.population) as correlation
FROM simworld.climate_metrics c
JOIN simworld.population_metrics p
    ON c.region_id = p.region_id
    AND c.tick = p.tick
WHERE c.tick > current_tick - 10000
GROUP BY c.region_id
ORDER BY correlation DESC;
```

---

## 7. Implementation Plan

**⚠️ IMPORTANT: Phasing and Priorities**

This RFC describes a **complete telemetry system**, but it should be implemented incrementally:

- **Phase 1-2** (Infrastructure + Climate): **Nice to have early** for debugging and world analysis

  - Implement AFTER basic world generation, event sourcing, and Avalonia inspector (RFC-014) are working
  - Start small: one hypertable, one projector, a few queries
  - Provides immediate value: visualizing climate trends helps debug world generation

- **Phase 3-4** (Full telemetry + APIs): **Later**, after core simulation is stable
  - Only implement if you actually need population/geology analytics
  - APIs and dashboards are polish, not core functionality
  - Can be deferred indefinitely without impacting simulation correctness

**Recommended approach:**

1. Get basic world generation working first (primordial world, terrain, climate)
2. Get Avalonia inspector working (view entities, browse events)
3. THEN add Phase 1-2 telemetry (helps debug "why did climate do X?")
4. Phase 3-4 are optional enhancements (nice for demos, not essential)

---

### Phase 1: Infrastructure Setup ⭐ **PRIORITY: Nice to have early**

**Tasks:**

1. ✅ Update `docker-compose.yml` image to `timescale/timescaledb-ha:pg16`
2. ✅ Create `scripts/init-postgres.sql` with TimescaleDB schema
3. ✅ Add `SimWorld.Infrastructure.Telemetry` project
4. ✅ Implement `ITelemetryProjector` and `ITelemetryContext` interfaces
5. ✅ Add Npgsql NuGet package for PostgreSQL access

**Deliverables:**

- TimescaleDB running with `simworld` schema
- Hypertables created (climate, population, geology, resources)
- Compression and retention policies configured

### Phase 2: Climate Telemetry ⭐ **PRIORITY: Nice to have early**

**Tasks:**

1. ✅ Implement `ClimateTelemetryProjector`
2. ✅ Create `ClimateMetric` DTO
3. ✅ Add batch writing infrastructure
4. ✅ Write integration tests for climate projection
5. ✅ Create continuous aggregates for climate rollups

**Deliverables:**

- Climate events projected to TimescaleDB
- Queries for temperature trends, rainfall patterns
- Unit and integration tests

### Phase 3: Population & Geology Telemetry 🔵 **PRIORITY: Later (optional)**

**Tasks:**

1. ✅ Implement `PopulationTelemetryProjector`
2. ✅ Implement `GeologyTelemetryProjector`
3. ✅ Add continuous aggregates for population and geology
4. ✅ Create analytics queries (population crashes, earthquake prediction)
5. ✅ Performance benchmarks (ArangoDB vs TimescaleDB for range queries)

**Deliverables:**

- Population and geology metrics in TimescaleDB
- Analytics dashboard queries
- Performance comparison report

### Phase 4: API & Visualization 🔵 **PRIORITY: Later (polish/demos only)**

**Tasks:**

1. ✅ Add telemetry query API endpoints
2. ✅ Create GraphQL schema for time-series queries
3. ✅ Implement caching for frequent queries
4. ✅ Build sample visualization (temperature/population charts)
5. ✅ Documentation and examples

**Deliverables:**

- REST/GraphQL APIs for telemetry queries
- Sample charts/graphs
- Developer documentation

---

## 8. Cost Analysis

### 8.1 Infrastructure Costs

**Current setup (Mac Mini M4):**

| Component             | Cost                  |
| --------------------- | --------------------- |
| Mac Mini M4 (owned)   | $0/month              |
| ArangoDB (Docker)     | $0/month              |
| PostgreSQL (Docker)   | $0/month              |
| Letta (Docker)        | $0/month              |
| OpenAI Embeddings     | ~$0.01-0.10/month     |
| Tailscale (free tier) | $0/month              |
| **Total**             | **~$0.01-0.10/month** |

**After adding TimescaleDB:**

| Component                                                 | Additional Cost        |
| --------------------------------------------------------- | ---------------------- |
| Replace `postgis/postgis` with `timescale/timescaledb-ha` | **$0**                 |
| Storage (compressed metrics)                              | **~$0** (Mac Mini SSD) |
| CPU/Memory overhead                                       | **Negligible**         |
| **Total additional**                                      | **$0**                 |

### 8.2 Cloud Cost Comparison (Hypothetical)

**If hosted in cloud:**

| Service     | Self-Hosted (Mac Mini) | Cloud (Managed)    |
| ----------- | ---------------------- | ------------------ |
| TimescaleDB | $0                     | $50-200/month      |
| ArangoDB    | $0                     | $50-150/month      |
| PostgreSQL  | $0                     | $30-100/month      |
| **Total**   | **$0**                 | **$130-450/month** |

**Savings: $130-450/month** by self-hosting.

### 8.3 Storage Efficiency

**Example: 1M ticks, 100 regions, climate metrics:**

| Storage               | Uncompressed | Compressed | Savings |
| --------------------- | ------------ | ---------- | ------- |
| ArangoDB (events)     | 50 GB        | 50 GB      | 0%      |
| TimescaleDB (metrics) | 50 GB        | 2-5 GB     | 90-96%  |

**Disk space savings:** ~45 GB per 1M ticks.

---

## 9. Trade-offs & Considerations

### 9.1 Benefits

✅ **Performance:**

- 10-100x faster time-range queries
- Built-in aggregation and downsampling
- Optimized for analytics workloads

✅ **Storage:**

- 90-95% compression for time-series data
- Automatic retention policies (delete old data)
- Lower storage costs for long-running worlds

✅ **Developer Experience:**

- SQL familiarity (vs. AQL for time-series)
- Continuous aggregates (auto-updating rollups)
- Rich time-series functions (moving averages, percentiles)

✅ **Cost:**

- Zero infrastructure cost (leverages existing PostgreSQL)
- No new containers or services
- Open source (Apache 2.0 license)

### 9.2 Challenges

❌ **Complexity:**

- Another database to manage (though same PostgreSQL instance)
- Data duplication (events in ArangoDB, metrics in TimescaleDB)
- Sync challenges (keeping projections up-to-date)

❌ **Event Sourcing Trade-offs:**

- Metrics are derived/projected (not source of truth)
- Replay requires re-projecting all metrics
- Potential inconsistency if projections fail

❌ **Learning Curve:**

- TimescaleDB-specific features (hypertables, continuous aggregates)
- SQL vs. AQL for analytics
- Projection pattern for telemetry

### 9.3 Mitigations

**Complexity:**

- Clear documentation (this RFC)
- Automated migration scripts
- Schema isolation (`letta` vs `simworld` schemas)

**Sync issues:**

- Idempotent projectors (replay-safe)
- Checkpoint tracking (resume from last projected tick)
- Health checks (detect projection lag)

**Learning curve:**

- Example queries and projectors
- Integration tests
- Developer guide

---

## 10. Alternatives Considered

### 10.1 Alternative 1: ArangoDB Only

**Approach:** Store all metrics as `WorldEvent` in ArangoDB.

**Pros:**

- Simpler architecture (single database)
- No data duplication
- Hash-chain integrity for all data

**Cons:**

- ❌ Poor time-range query performance
- ❌ No compression (JSON documents)
- ❌ No built-in aggregation/downsampling
- ❌ Expensive for high-frequency data

**Verdict:** Not scalable for millions of metrics.

### 10.2 Alternative 2: InfluxDB

**Approach:** Use InfluxDB (pure time-series database).

**Pros:**

- Best-in-class time-series performance
- Great compression
- Built-in retention policies

**Cons:**

- ❌ Another container/service (not PostgreSQL)
- ❌ Different query language (InfluxQL, not SQL)
- ❌ Less familiar to .NET developers
- ❌ No PostGIS equivalent (if spatial queries needed)

**Verdict:** Good, but TimescaleDB better fits existing stack.

### 10.3 Alternative 3: QuestDB

**Approach:** Use QuestDB (fastest ingestion time-series DB).

**Pros:**

- Fastest time-series ingestion (Java-based, SIMD-optimized)
- PostgreSQL wire protocol (SQL access)
- Great for high-frequency data

**Cons:**

- ❌ Newer, smaller ecosystem
- ❌ Separate container (not PostgreSQL extension)
- ❌ Less mature than TimescaleDB

**Verdict:** Interesting, but TimescaleDB more proven.

### 10.4 Alternative 4: MongoDB Time-Series Collections

**Approach:** Use MongoDB's time-series collections.

**Pros:**

- Document-oriented (JSON-friendly)
- Time-series optimizations
- Familiar to NoSQL users

**Cons:**

- ❌ Requires new database (MongoDB)
- ❌ No PostGIS equivalent
- ❌ Less efficient compression than TimescaleDB
- ❌ No continuous aggregates

**Verdict:** Not as strong as TimescaleDB for analytics.

---

## 11. Success Criteria

**Phase 1 (Infrastructure):**

- ✅ TimescaleDB running with `simworld` schema
- ✅ Hypertables created and compressed
- ✅ Docker Compose updated

**Phase 2 (Climate Telemetry):**

- ✅ Climate events projected to TimescaleDB
- ✅ Temperature/rainfall queries working
- ✅ Continuous aggregates created
- ✅ Integration tests passing

**Phase 3 (Full Telemetry):**

- ✅ Population, geology, resource metrics projected
- ✅ Analytics queries (correlations, trends)
- ✅ Performance benchmarks (10x+ improvement vs ArangoDB)

**Phase 4 (Production Ready):**

- ✅ API endpoints for telemetry queries
- ✅ Sample visualizations
- ✅ Documentation complete
- ✅ Zero production incidents

---

## 12. References

### 12.1 Related RFCs

- **RFC-002:** Event Sourcing and Hash Chain - Event storage in ArangoDB
- **RFC-009:** World State Materialization - Projection pattern for state views
- **RFC-001:** Sim-World Architecture - Overall system design

### 12.2 External Documentation

- [TimescaleDB Documentation](https://docs.timescale.com/)
- [TimescaleDB Continuous Aggregates](https://docs.timescale.com/use-timescale/latest/continuous-aggregates/)
- [TimescaleDB Compression](https://docs.timescale.com/use-timescale/latest/compression/)
- [Npgsql Documentation](https://www.npgsql.org/doc/)

### 12.3 Docker Images

- [timescale/timescaledb-ha](https://hub.docker.com/r/timescale/timescaledb-ha) - Includes PostgreSQL + TimescaleDB + PostGIS
- Current: `postgis/postgis:16-3.4-alpine`
- Proposed: `timescale/timescaledb-ha:pg16`

---

## 13. Migration Checklist

**Pre-Migration:**

- [ ] Backup existing PostgreSQL data (`pg_dump`)
- [ ] Review current Letta schema (ensure compatibility)
- [ ] Test TimescaleDB image locally

**Migration:**

- [ ] Update `docker-compose.yml` image line
- [ ] Update `scripts/init-postgres.sql` with TimescaleDB schema
- [ ] Run `docker compose down postgres && docker compose up -d postgres`
- [ ] Verify extensions: `SELECT * FROM pg_extension;`
- [ ] Test Letta still works (agent memory intact)

**Post-Migration:**

- [ ] Create `simworld` schema
- [ ] Create hypertables (climate, population, geology, resources)
- [ ] Configure compression policies
- [ ] Configure retention policies (optional)
- [ ] Run integration tests
- [ ] Monitor disk space (compression should reduce usage)

**Development:**

- [ ] Implement `ITelemetryProjector` interface
- [ ] Add `SimWorld.Infrastructure.Telemetry` project
- [ ] Write climate telemetry projector
- [ ] Add Npgsql NuGet package
- [ ] Write integration tests
- [ ] Create example queries and visualizations

---

## Appendix A: Example Docker Compose Update

**Before:**

```yaml
postgres:
  image: postgis/postgis:16-3.4-alpine
  container_name: simworld-postgres
  environment:
    POSTGRES_USER: letta
    POSTGRES_PASSWORD: letta_dev
    POSTGRES_DB: letta
  ports:
    - "5432:5432"
  volumes:
    - postgres_data:/var/lib/postgresql/data
    - ./scripts/init-postgres.sql:/docker-entrypoint-initdb.d/init.sql
```

**After:**

```yaml
postgres:
  image: timescale/timescaledb-ha:pg16 # ← Changed
  container_name: simworld-postgres
  environment:
    POSTGRES_USER: letta
    POSTGRES_PASSWORD: letta_dev
    POSTGRES_DB: letta
  ports:
    - "5432:5432"
  volumes:
    - postgres_data:/var/lib/postgresql/data
    - ./scripts/init-postgres.sql:/docker-entrypoint-initdb.d/init.sql
```

---

## Appendix B: Example Telemetry Query API

```csharp
namespace SimWorld.Api.Telemetry;

[ApiController]
[Route("api/v1/worlds/{worldId}/telemetry")]
public class TelemetryController : ControllerBase
{
    private readonly ITelemetryQueryService _queryService;

    public TelemetryController(ITelemetryQueryService queryService)
    {
        _queryService = queryService;
    }

    /// <summary>
    /// Get climate trends for a region over a time range.
    /// </summary>
    [HttpGet("climate/trends")]
    public async Task<IActionResult> GetClimateTrends(
        [FromRoute] string worldId,
        [FromQuery] string regionId,
        [FromQuery] long startTick,
        [FromQuery] long endTick,
        [FromQuery] int bucketSize = 100)
    {
        var trends = await _queryService.GetClimateTrendsAsync(
            worldId, regionId, startTick, endTick, bucketSize
        );

        return Ok(trends);
    }

    /// <summary>
    /// Get population history for an entity.
    /// </summary>
    [HttpGet("population/history")]
    public async Task<IActionResult> GetPopulationHistory(
        [FromRoute] string worldId,
        [FromQuery] string entityType,
        [FromQuery] string entityId,
        [FromQuery] long startTick,
        [FromQuery] long endTick)
    {
        var history = await _queryService.GetPopulationHistoryAsync(
            worldId, entityType, entityId, startTick, endTick
        );

        return Ok(history);
    }

    /// <summary>
    /// Get correlations between climate and population.
    /// </summary>
    [HttpGet("correlations/climate-population")]
    public async Task<IActionResult> GetClimatePopulationCorrelation(
        [FromRoute] string worldId,
        [FromQuery] string regionId,
        [FromQuery] long startTick,
        [FromQuery] long endTick)
    {
        var correlation = await _queryService.GetClimatePopulationCorrelationAsync(
            worldId, regionId, startTick, endTick
        );

        return Ok(correlation);
    }
}
```

---

**Status:** Ready for review and implementation.
