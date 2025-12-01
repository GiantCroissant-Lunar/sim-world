# RFC-002: Event Sourcing and Hash Chain Implementation

## Status: Draft
## Author: (Planning Document)
## Created: 2024-12-01
## Depends On: RFC-001

---

## 1. Overview

This RFC details the **event sourcing** and **hash chain** implementation for Sim-World, providing the "blockchain-style" traceability without actual blockchain costs.

---

## 2. Core Concepts

### 2.1 Event Sourcing Pattern

Instead of storing "current state", we store **events that produce state**:

```
Traditional: UPDATE species SET fitness = 0.8 WHERE id = 'slime_001'

Event Sourcing: 
  INSERT event { type: 'FitnessChange', entityId: 'slime_001', oldValue: 0.5, newValue: 0.8 }
```

Benefits:
- **Complete history** - Every change is preserved
- **Audit trail** - "Who changed what, when, why"
- **Time travel** - Reconstruct any past state
- **Debugging** - Replay events to find bugs
- **Analytics** - Query history patterns

### 2.2 Hash Chain (Local Blockchain)

Each event references the previous event's hash:

```
Event N-1:
  hash = SHA256("... payload N-1 ...")
       = "abc123"

Event N:
  previousHash = "abc123"
  hash = SHA256(tick + type + entityId + payload + "abc123")
       = "def456"

Event N+1:
  previousHash = "def456"
  ...
```

This creates an **immutable, verifiable chain**:
- Any tampering breaks the hash chain
- Any event can be verified against its predecessor
- The entire world history is cryptographically sealed

---

## 3. WorldEvent Schema

### 3.1 Core Record

```csharp
namespace SimWorld.Events;

/// <summary>
/// Immutable record of a world change. Hash-chained for integrity.
/// </summary>
public sealed record WorldEvent
{
    // Identity
    public required Guid Id { get; init; }
    public required string WorldId { get; init; }      // Which world this belongs to
    
    // Timing
    public required long Tick { get; init; }           // Simulation tick
    public required DateTimeOffset RecordedAt { get; init; }  // Real-world time
    
    // Classification
    public required string EventType { get; init; }    // "SoundShift", "Speciation", etc.
    public required string DomainLayer { get; init; }  // "Language", "Species", "Geology"
    
    // Target Entity
    public required string EntityType { get; init; }   // "Language", "Species", "Region"
    public required string EntityId { get; init; }     // ArangoDB document key
    
    // Payload
    public required JsonDocument Payload { get; init; } // Event-specific data
    
    // Hash Chain
    public required string? PreviousHash { get; init; } // null only for genesis
    public required string Hash { get; init; }          // SHA256 of canonical form
    
    // Causality (optional)
    public string? CausalEventId { get; init; }        // What triggered this?
    public string? CausalChainId { get; init; }        // Group related events
    
    // Metadata
    public string? Description { get; init; }          // Human-readable summary
    public int? SignificanceScore { get; init; }       // 1-10 importance
}
```

### 3.2 JSON Schema

```json
{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "$id": "https://sim-world.local/schemas/world-event.schema.json",
  "title": "WorldEvent",
  "type": "object",
  "required": ["id", "worldId", "tick", "recordedAt", "eventType", "domainLayer", "entityType", "entityId", "payload", "hash"],
  "properties": {
    "id": { "type": "string", "format": "uuid" },
    "worldId": { "type": "string" },
    "tick": { "type": "integer", "minimum": 0 },
    "recordedAt": { "type": "string", "format": "date-time" },
    "eventType": { 
      "type": "string",
      "enum": ["Genesis", "SoundShift", "SemanticDrift", "Speciation", "Mutation", 
               "PlateUplift", "Erosion", "CultureSplit", "SettlementFounded", "StateFormed",
               "WarDeclared", "TreatySigned", "ScriptReform", "EpochStart", "EpochEnd"]
    },
    "domainLayer": {
      "type": "string", 
      "enum": ["World", "Geology", "Climate", "Hydrology", "Species", "Language", "Culture", "Political", "History"]
    },
    "entityType": { "type": "string" },
    "entityId": { "type": "string" },
    "payload": { "type": "object" },
    "previousHash": { "type": ["string", "null"] },
    "hash": { "type": "string", "pattern": "^[a-f0-9]{64}$" },
    "causalEventId": { "type": ["string", "null"], "format": "uuid" },
    "causalChainId": { "type": ["string", "null"], "format": "uuid" },
    "description": { "type": ["string", "null"] },
    "significanceScore": { "type": ["integer", "null"], "minimum": 1, "maximum": 10 }
  }
}
```

---

## 4. Hash Computation

### 4.1 Canonical Form

To ensure deterministic hashing, we define a **canonical form**:

```csharp
public static class EventHasher
{
    public static string ComputeHash(WorldEvent evt, string? previousHash)
    {
        // Canonical JSON (sorted keys, no whitespace)
        var canonical = new
        {
            tick = evt.Tick,
            eventType = evt.EventType,
            domainLayer = evt.DomainLayer,
            entityType = evt.EntityType,
            entityId = evt.EntityId,
            payload = evt.Payload.RootElement.ToString(),
            previousHash = previousHash ?? ""
        };
        
        var json = JsonSerializer.Serialize(canonical, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false,
            DefaultIgnoreCondition = JsonIgnoreCondition.Never
        });
        
        var bytes = Encoding.UTF8.GetBytes(json);
        var hashBytes = SHA256.HashData(bytes);
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }
}
```

### 4.2 Hash Verification

```csharp
public static class ChainVerifier
{
    public static bool VerifyChain(IReadOnlyList<WorldEvent> events)
    {
        for (int i = 0; i < events.Count; i++)
        {
            var evt = events[i];
            var expectedPrevHash = i == 0 ? null : events[i - 1].Hash;
            
            // Check previous hash reference
            if (evt.PreviousHash != expectedPrevHash)
                return false;
            
            // Recompute hash
            var computedHash = EventHasher.ComputeHash(evt, expectedPrevHash);
            if (evt.Hash != computedHash)
                return false;
        }
        return true;
    }
}
```

---

## 5. Event Store Interface

### 5.1 Core Interface

```csharp
public interface IEventStore
{
    // Append
    Task<WorldEvent> AppendAsync(
        string worldId,
        string eventType,
        string domainLayer,
        string entityType,
        string entityId,
        JsonDocument payload,
        long tick,
        string? causalEventId = null,
        CancellationToken ct = default);
    
    // Query
    Task<IReadOnlyList<WorldEvent>> GetEventsAsync(
        string worldId,
        long? fromTick = null,
        long? toTick = null,
        string? domainLayer = null,
        string? entityType = null,
        string? entityId = null,
        CancellationToken ct = default);
    
    // Chain operations
    Task<WorldEvent?> GetLatestEventAsync(string worldId, CancellationToken ct = default);
    Task<bool> VerifyChainAsync(string worldId, CancellationToken ct = default);
    
    // Genesis
    Task<WorldEvent> CreateGenesisAsync(
        string worldId, 
        ulong seed, 
        JsonDocument parameters,
        CancellationToken ct = default);
}
```

### 5.2 ArangoDB Implementation

```csharp
public class ArangoEventStore : IEventStore
{
    private readonly IArangoDatabase _db;
    private const string Collection = "events";
    
    public async Task<WorldEvent> AppendAsync(...)
    {
        // Get previous hash
        var latest = await GetLatestEventAsync(worldId, ct);
        var previousHash = latest?.Hash;
        
        // Create event
        var evt = new WorldEvent
        {
            Id = Guid.NewGuid(),
            WorldId = worldId,
            Tick = tick,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = eventType,
            DomainLayer = domainLayer,
            EntityType = entityType,
            EntityId = entityId,
            Payload = payload,
            PreviousHash = previousHash,
            Hash = "", // computed below
            CausalEventId = causalEventId
        };
        
        // Compute hash
        evt = evt with { Hash = EventHasher.ComputeHash(evt, previousHash) };
        
        // Insert (append-only)
        await _db.Document.CreateAsync(Collection, evt);
        
        return evt;
    }
    
    public async Task<IReadOnlyList<WorldEvent>> GetEventsAsync(...)
    {
        var query = $@"
            FOR e IN {Collection}
            FILTER e.worldId == @worldId
            {(fromTick.HasValue ? "FILTER e.tick >= @fromTick" : "")}
            {(toTick.HasValue ? "FILTER e.tick <= @toTick" : "")}
            {(domainLayer != null ? "FILTER e.domainLayer == @domainLayer" : "")}
            {(entityType != null ? "FILTER e.entityType == @entityType" : "")}
            {(entityId != null ? "FILTER e.entityId == @entityId" : "")}
            SORT e.tick ASC, e.recordedAt ASC
            RETURN e
        ";
        
        return await _db.Query<WorldEvent>(query)
            .Bind("worldId", worldId)
            .Bind("fromTick", fromTick)
            .Bind("toTick", toTick)
            .Bind("domainLayer", domainLayer)
            .Bind("entityType", entityType)
            .Bind("entityId", entityId)
            .ToListAsync(ct);
    }
}
```

---

## 6. Event Emission Patterns

### 6.1 Domain Service Pattern

```csharp
public class LanguageEvolutionService
{
    private readonly IEventStore _events;
    private readonly ILanguageRepository _languages;
    
    public async Task ApplySoundShiftAsync(
        string worldId,
        string languageId,
        SoundChangeRule rule,
        long tick,
        CancellationToken ct = default)
    {
        // Load language
        var language = await _languages.GetAsync(languageId, ct);
        
        // Compute affected lexemes
        var affected = language.Lexemes
            .Where(lex => rule.Matches(lex.ProtoForm))
            .ToList();
        
        // Apply changes
        var changes = new List<(string before, string after)>();
        foreach (var lex in affected)
        {
            var before = lex.ProtoForm;
            var after = rule.Apply(lex.ProtoForm);
            lex.ProtoForm = after;
            changes.Add((before, after));
        }
        
        // Emit event
        await _events.AppendAsync(
            worldId,
            eventType: "SoundShift",
            domainLayer: "Language",
            entityType: "Language",
            entityId: languageId,
            payload: JsonDocument.Parse(JsonSerializer.Serialize(new
            {
                ruleId = rule.Id,
                pattern = rule.ToString(),
                affectedLexemes = affected.Select(l => l.Id),
                changes = changes.Select(c => new { before = c.before, after = c.after })
            })),
            tick: tick,
            ct: ct);
        
        // Persist updated state
        await _languages.UpdateAsync(language, ct);
    }
}
```

### 6.2 Aggregate Root Pattern

```csharp
public abstract class EventSourcedAggregate
{
    private readonly List<WorldEvent> _pendingEvents = new();
    
    public IReadOnlyList<WorldEvent> PendingEvents => _pendingEvents;
    
    protected void RaiseEvent(
        string eventType,
        string domainLayer,
        JsonDocument payload,
        long tick)
    {
        // Events are staged until committed
        var evt = new WorldEvent
        {
            Id = Guid.NewGuid(),
            WorldId = WorldId,
            Tick = tick,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = eventType,
            DomainLayer = domainLayer,
            EntityType = GetType().Name,
            EntityId = Id,
            Payload = payload,
            PreviousHash = null, // Set by EventStore
            Hash = "" // Set by EventStore
        };
        
        _pendingEvents.Add(evt);
        ApplyEvent(evt); // Update in-memory state
    }
    
    protected abstract void ApplyEvent(WorldEvent evt);
    
    public void ClearPendingEvents() => _pendingEvents.Clear();
}
```

---

## 7. Multi-Chain Architecture

For performance, we can maintain **separate chains per domain**:

```
World "world_001":
├── Genesis Chain
│   └── Event 0 (Genesis)
│
├── Geology Chain
│   └── Event 1 → Event 2 → Event 3 → ...
│
├── Language Chain
│   └── Event 1 → Event 2 → Event 3 → ...
│
├── Species Chain
│   └── Event 1 → Event 2 → Event 3 → ...
│
└── Culture Chain
    └── Event 1 → Event 2 → Event 3 → ...
```

Then a **Merkle root** combines all chain heads:

```csharp
public static string ComputeWorldHash(Dictionary<string, string> chainHeads)
{
    // Sort by domain name for determinism
    var sorted = chainHeads.OrderBy(kv => kv.Key);
    
    var combined = string.Join("|", sorted.Select(kv => $"{kv.Key}:{kv.Value}"));
    var bytes = Encoding.UTF8.GetBytes(combined);
    return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
}
```

---

## 8. Event Granularity Guidelines

| Scenario | Recommendation | Rationale |
|----------|---------------|-----------|
| Every erosion tick | ❌ Don't log | Too many events |
| Every 1000 erosion ticks | ✅ Log summary | Balance |
| Species mutation | ✅ Log each | Important lineage |
| Sound change | ✅ Log each | Etymology tracking |
| Settlement founding | ✅ Log each | History |
| Temperature change | ❌ Don't log | Derived from simulation |
| Epoch transition | ✅ Log | Major milestone |
| War declaration | ✅ Log | Historical event |

**Rule of thumb**: Log events that a "historian" would record, not every micro-step.

---

## 9. Snapshot Strategy

Full replay can be slow. We support **snapshots**:

```csharp
public record WorldSnapshot
{
    public required string WorldId { get; init; }
    public required long Tick { get; init; }
    public required string ChainHash { get; init; }      // Hash at this tick
    public required DateTimeOffset CreatedAt { get; init; }
    public required JsonDocument State { get; init; }    // Full world state
}

public interface ISnapshotStore
{
    Task SaveSnapshotAsync(WorldSnapshot snapshot, CancellationToken ct = default);
    Task<WorldSnapshot?> GetNearestSnapshotAsync(string worldId, long tick, CancellationToken ct = default);
}
```

Reconstruction flow:
1. Find nearest snapshot before target tick
2. Load snapshot state
3. Replay events from snapshot tick to target tick
4. Return reconstructed state

---

## 10. Verification API

```csharp
public interface IChainVerificationService
{
    /// <summary>
    /// Verify entire chain integrity for a world.
    /// </summary>
    Task<ChainVerificationResult> VerifyWorldAsync(string worldId, CancellationToken ct = default);
    
    /// <summary>
    /// Verify a specific event against its predecessor.
    /// </summary>
    Task<bool> VerifyEventAsync(Guid eventId, CancellationToken ct = default);
    
    /// <summary>
    /// Get proof-of-existence for a specific event (for external anchoring).
    /// </summary>
    Task<string> GetMerkleProofAsync(Guid eventId, CancellationToken ct = default);
}

public record ChainVerificationResult(
    bool IsValid,
    int TotalEvents,
    int VerifiedEvents,
    Guid? FirstInvalidEventId,
    string? ErrorMessage);
```

---

## 11. Future: External Anchoring

For those who want to publish world proofs to a real blockchain:

```csharp
public interface IExternalAnchorService
{
    /// <summary>
    /// Publish a world hash to Ethereum/Solana/etc.
    /// Cost: ~$0.05 per transaction.
    /// </summary>
    Task<string> AnchorWorldHashAsync(
        string worldId, 
        string worldHash, 
        long tick,
        CancellationToken ct = default);
    
    /// <summary>
    /// Verify a local world against an external anchor.
    /// </summary>
    Task<bool> VerifyAgainstAnchorAsync(
        string worldId, 
        string transactionId,
        CancellationToken ct = default);
}
```

This is **optional** and only needed for:
- Publishing "official" world seeds
- Multi-player world verification
- NFT-style world ownership

---

## Appendix A: Event Type Payloads

### Genesis Event

```json
{
  "eventType": "Genesis",
  "payload": {
    "seed": 12345678901234567890,
    "parameters": {
      "plateCount": 8,
      "siteCount": 500,
      "simulationYears": 5000000
    },
    "version": "1.0.0"
  }
}
```

### SoundShift Event

```json
{
  "eventType": "SoundShift",
  "payload": {
    "ruleId": "ELV_SHIFT_05",
    "pattern": "k → tʃ / _e",
    "affectedLexemes": ["lex_001", "lex_042", "lex_189"],
    "changes": [
      { "lexemeId": "lex_001", "before": "keno", "after": "tʃeno" },
      { "lexemeId": "lex_042", "before": "kep", "after": "tʃep" }
    ]
  }
}
```

### Speciation Event

```json
{
  "eventType": "Speciation",
  "payload": {
    "parentSpeciesId": "species_slime_001",
    "childSpeciesId": "species_megaslime_001",
    "mutationType": "AdaptiveRadiation",
    "genomeDiff": {
      "changedGenes": ["size", "diet"],
      "oldValues": { "size": 0.3, "diet": "omnivore" },
      "newValues": { "size": 0.8, "diet": "carnivore" }
    },
    "environmentalPressure": "PredatorAbundance"
  }
}
```

---

*This RFC defines the event sourcing foundation. RFC-003 will detail the ArangoDB schema and graph queries.*
