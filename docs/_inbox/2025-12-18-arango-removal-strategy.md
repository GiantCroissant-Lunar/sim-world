# sim-world Arango Removal Strategy

> **Date**: 2025-12-18
> **Status**: Planning
> **Impact**: 616 matches across 134 files

---

## 1. Current State Summary

### Arango Dependencies by Category

| Category                 | Files | Matches | Priority           |
| ------------------------ | ----- | ------- | ------------------ |
| **Contracts/Attributes** | 3     | ~15     | 🔴 High (breaking) |
| **Source Generators**    | 1     | 18      | 🔴 High (breaking) |
| **Storage Plugins**      | ~50   | ~300    | 🟡 Medium          |
| **Integration Tests**    | ~30   | ~200    | 🟢 Low             |
| **Infrastructure**       | ~10   | ~80     | 🟡 Medium          |

### Key Files Requiring Changes

**Contracts (Breaking Changes):**

- `@D:\lunar-snake\personal-work\plate-projects\sim-world\project\contracts\SimWorld.Storage\Attributes\ArangoRepositoryAttribute.cs`
- `@D:\lunar-snake\personal-work\plate-projects\sim-world\project\contracts\SimWorld.Storage\Attributes\AqlQueryAttribute.cs`
- `@D:\lunar-snake\personal-work\plate-projects\sim-world\project\contracts\SimWorld.Storage\Attributes\GraphTraversalAttribute.cs`

**Source Generator:**

- `@D:\lunar-snake\personal-work\plate-projects\sim-world\project\source-generators\SimWorld.Storage.Generators\RepositoryGenerator.cs`

**Plugin Projects (Rename/Restructure):**

- `SimWorld.Storage.ArangoDB/` → 14 collection files + repositories
- `SimWorld.Storage.ArangoDB.Infrastructure/`
- `SimWorld.Storage.Documents.ArangoDB/`
- `SimWorld.Storage.Events.ArangoDB/`
- `SimWorld.Storage.Graphs.ArangoDB/`

---

## 2. Refactoring Strategy

### Phase 1: Provider-Agnostic Attributes

**Step 1.1: Create new provider-agnostic attributes**

```
contracts/SimWorld.Storage/Attributes/
├── ArangoRepositoryAttribute.cs  → DEPRECATED
├── AqlQueryAttribute.cs          → DEPRECATED
├── GraphTraversalAttribute.cs    → DEPRECATED
├── RepositoryAttribute.cs        ← NEW
├── QueryAttribute.cs             ← NEW
└── TraversalAttribute.cs         ← NEW
```

**Step 1.2: Attribute mapping**

| Old                       | New                 | Notes                        |
| ------------------------- | ------------------- | ---------------------------- |
| `[ArangoRepository(...)]` | `[Repository(...)]` | Remove Arango prefix         |
| `AqlQueryAttribute`       | `[Query(...)]`      | Provider-agnostic filter DSL |
| `GraphTraversalAttribute` | `[Traversal(...)]`  | Same semantics               |

**Step 1.3: Mark old attributes obsolete (transition period)**

```csharp
// In ArangoRepositoryAttribute.cs - Phase 1 only
[Obsolete("Use RepositoryAttribute instead. Will be removed in v2.0")]
[AttributeUsage(AttributeTargets.Interface | AttributeTargets.Class)]
public sealed class ArangoRepositoryAttribute : RepositoryAttribute
{
    // Forward to new attribute
}
```

### Phase 2: Rename Plugin Projects

**Step 2.1: Consolidate Arango plugins**

```
Current:                                    New:
plugins/
├── SimWorld.Storage.ArangoDB/             → SimWorld.Storage.Provider.ArangoDB/
├── SimWorld.Storage.ArangoDB.Infrastructure/  (merge into above)
├── SimWorld.Storage.Documents.ArangoDB/   → (merge into above)
├── SimWorld.Storage.Events.ArangoDB/      → (merge into above)
├── SimWorld.Storage.Graphs.ArangoDB/      → (merge into above)
├── SimWorld.Storage.Documents.LiteDB/     → SimWorld.Storage.Provider.LiteDB/
├── SimWorld.Storage.InMemory/             → SimWorld.Storage.Provider.InMemory/
└── SimWorld.Storage.TimeSeries.QuestDB/   → SimWorld.Storage.Provider.QuestDB/
```

**Step 2.2: Update solution file**

Update `SimWorld.sln` to reference new project paths.

**Step 2.3: Update internal namespaces**

```csharp
// Old
namespace SimWorld.Storage.ArangoDB;
namespace SimWorld.Storage.ArangoDB.Repositories;

// New
namespace SimWorld.Storage.Provider.ArangoDB;
namespace SimWorld.Storage.Provider.ArangoDB.Repositories;
```

### Phase 3: Refactor Source Generator

**Step 3.1: Make generator backend-aware**

```csharp
// Current (RepositoryGenerator.cs line 312-314)
sb.AppendLine("using ArangoDB.Client;");
sb.AppendLine("using SimWorld.Storage.ArangoDB;");

// New: Backend-conditional
private string GetImports(StorageBackend backend)
{
    return backend switch
    {
        StorageBackend.ArangoDB => "using ArangoDB.Client;\nusing SimWorld.Storage.Provider.ArangoDB;",
        StorageBackend.LiteDB => "using LiteDB;\nusing SimWorld.Storage.Provider.LiteDB;",
        StorageBackend.RocksDB => "using RocksDb.Managed;\nusing SimWorld.Storage.Provider.RocksDB;",
        _ => throw new NotSupportedException()
    };
}
```

**Step 3.2: Add MSBuild configuration**

```xml
<!-- In consuming project -->
<PropertyGroup>
  <SimWorldStorageBackend>LiteDB</SimWorldStorageBackend>
</PropertyGroup>
```

**Step 3.3: Alternative - Reference UnifyStorage.Generators**

If unify-storage is created first, simply replace `SimWorld.Storage.Generators` with a reference to `UnifyStorage.Generators`.

### Phase 4: Add RocksDB Provider

**Step 4.1: Create new project**

```
plugins/SimWorld.Storage.Provider.RocksDB/
├── SimWorld.Storage.Provider.RocksDB.csproj
├── RocksDbStorageOptions.cs
├── RocksDbDocumentStore.cs
├── RocksDbGraphStore.cs
├── RocksDbEventStore.cs
└── ServiceCollectionExtensions.cs
```

**Step 4.2: Reference modern-rocksdb**

```xml
<ItemGroup>
  <ProjectReference Include="..\..\..\..\modern-rocksdb\dotnet\src\RocksDb.Managed\RocksDb.Managed.csproj" />
  <ProjectReference Include="..\..\..\..\modern-rocksdb\dotnet\src\RocksDb.Providers\RocksDb.Providers.csproj" />
</ItemGroup>
```

### Phase 5: Update Tests

**Step 5.1: Parameterize integration tests**

```csharp
// Current
public class ArangoEventStoreTests
{
    private readonly ArangoDbContext _context;
    // ...
}

// New: Provider-agnostic with fixture selection
public class EventStoreTests
{
    private readonly IEventStore _store;

    public EventStoreTests(StorageFixture fixture)
    {
        _store = fixture.CreateEventStore(); // Can be Arango, LiteDB, or RocksDB
    }
}
```

**Step 5.2: Test fixture factory**

```csharp
public class StorageFixture
{
    private readonly string _provider;

    public StorageFixture()
    {
        _provider = Environment.GetEnvironmentVariable("SIMWORLD_STORAGE_PROVIDER") ?? "InMemory";
    }

    public IEventStore CreateEventStore() => _provider switch
    {
        "ArangoDB" => new ArangoEventStore(...),
        "LiteDB" => new LiteDbEventStore(...),
        "RocksDB" => new RocksDbEventStore(...),
        _ => new InMemoryEventStore()
    };
}
```

---

## 3. File-by-File Changes

### Contracts Layer

| File                                      | Action             | New Name               |
| ----------------------------------------- | ------------------ | ---------------------- |
| `Attributes/ArangoRepositoryAttribute.cs` | Obsolete + Forward | Keep, add `[Obsolete]` |
| `Attributes/AqlQueryAttribute.cs`         | Obsolete + Forward | Keep, add `[Obsolete]` |
| `Attributes/GraphTraversalAttribute.cs`   | Obsolete + Forward | Keep, add `[Obsolete]` |
| NEW: `Attributes/RepositoryAttribute.cs`  | Create             | -                      |
| NEW: `Attributes/QueryAttribute.cs`       | Create             | -                      |
| NEW: `Attributes/TraversalAttribute.cs`   | Create             | -                      |

### Source Generator

| File                     | Action                                         |
| ------------------------ | ---------------------------------------------- |
| `RepositoryGenerator.cs` | Add backend selection, remove hardcoded Arango |

### Plugin Projects

| Current Project                            | Action | New Path                             |
| ------------------------------------------ | ------ | ------------------------------------ |
| `SimWorld.Storage.ArangoDB`                | Rename | `SimWorld.Storage.Provider.ArangoDB` |
| `SimWorld.Storage.ArangoDB.Infrastructure` | Merge  | Into Provider.ArangoDB               |
| `SimWorld.Storage.Documents.ArangoDB`      | Merge  | Into Provider.ArangoDB               |
| `SimWorld.Storage.Events.ArangoDB`         | Merge  | Into Provider.ArangoDB               |
| `SimWorld.Storage.Graphs.ArangoDB`         | Merge  | Into Provider.ArangoDB               |
| `SimWorld.Storage.Documents.LiteDB`        | Rename | `SimWorld.Storage.Provider.LiteDB`   |
| `SimWorld.Storage.InMemory`                | Rename | `SimWorld.Storage.Provider.InMemory` |
| `SimWorld.Storage.TimeSeries.QuestDB`      | Rename | `SimWorld.Storage.Provider.QuestDB`  |
| NEW                                        | Create | `SimWorld.Storage.Provider.RocksDB`  |

---

## 4. Migration Commands

### Batch rename via PowerShell

```powershell
# Rename projects
$base = "D:\lunar-snake\personal-work\plate-projects\sim-world\project\plugins"

# Rename main Arango plugin
Rename-Item "$base\SimWorld.Storage.ArangoDB" "SimWorld.Storage.Provider.ArangoDB"

# Update namespace in all .cs files
Get-ChildItem "$base\SimWorld.Storage.Provider.ArangoDB" -Filter "*.cs" -Recurse | ForEach-Object {
    (Get-Content $_.FullName) -replace 'namespace SimWorld\.Storage\.ArangoDB', 'namespace SimWorld.Storage.Provider.ArangoDB' | Set-Content $_.FullName
}

# Update using statements
Get-ChildItem "$base" -Filter "*.cs" -Recurse | ForEach-Object {
    (Get-Content $_.FullName) -replace 'using SimWorld\.Storage\.ArangoDB', 'using SimWorld.Storage.Provider.ArangoDB' | Set-Content $_.FullName
}
```

### Update solution file

```powershell
# Update .sln project references
$sln = "D:\lunar-snake\personal-work\plate-projects\sim-world\project\SimWorld.sln"
(Get-Content $sln) -replace 'SimWorld\.Storage\.ArangoDB\\', 'SimWorld.Storage.Provider.ArangoDB\' | Set-Content $sln
```

---

## 5. Compatibility & Deprecation Timeline

| Phase   | Version | Changes                            | Breaking?     |
| ------- | ------- | ---------------------------------- | ------------- |
| Phase 1 | 1.x     | Add new attributes, deprecate old  | No            |
| Phase 2 | 1.x     | Rename projects, update namespaces | Internal only |
| Phase 3 | 1.x     | Update generator for multi-backend | No            |
| Phase 4 | 1.x     | Add RocksDB provider               | No            |
| Phase 5 | 2.0     | Remove deprecated attributes       | Yes           |

---

## 6. Decision: unify-storage First or sim-world First?

### Option A: Create unify-storage first

**Pros:**

- Clean separation of concerns
- Reusable across mung-bean, sim-world, other projects
- Follows unify-ecs precedent

**Cons:**

- More upfront work before sim-world benefits
- Need to maintain two projects during transition

### Option B: Refactor sim-world first, extract later

**Pros:**

- Immediate progress on sim-world
- Can extract patterns that actually work
- Less risk of over-engineering

**Cons:**

- May need to refactor twice
- Less reusable initially

### Recommendation: Option A (unify-storage first)

Given the existing patterns in unify-ecs and the clear need for multi-backend support across mung-bean and sim-world, creating unify-storage first provides the cleanest architecture.

---

## 7. Next Steps

1. **Create unify-storage project** - Follow plan in `2025-12-18-unify-storage-architecture-plan.md`
2. **Port sim-world abstractions** - Move `IDocumentStore`, `IGraphStore`, etc. to unify-storage
3. **Create provider-agnostic attributes** - `[Repository]`, `[Query]`, `[Traversal]`
4. **Implement LiteDB emitter** - Use existing `SimWorld.Storage.Documents.LiteDB` as reference
5. **Implement RocksDB emitter** - Use `modern-rocksdb` providers
6. **Update sim-world** - Reference unify-storage, rename plugins
7. **Add RocksDB provider to sim-world** - Complete embedded storage support

---

## 8. Risk Mitigation

| Risk                             | Mitigation                                   |
| -------------------------------- | -------------------------------------------- |
| Breaking existing consumers      | Deprecation phase with forwarding attributes |
| Build failures during transition | Feature branch, incremental commits          |
| Performance regression           | Benchmark before/after for each backend      |
| Missing features in new backends | Feature flags, graceful degradation          |
| Test coverage gaps               | Run all tests with each backend              |
