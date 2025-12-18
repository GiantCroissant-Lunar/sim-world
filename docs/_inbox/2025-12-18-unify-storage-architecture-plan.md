# Unify-Storage Architecture Plan

> **Date**: 2025-12-18
> **Status**: Planning
> **Related Projects**: sim-world, unify-ecs, modern-rocksdb

---

## 1. Executive Summary

This document outlines a plan to:

1. **Create `unify-storage`** - A new shared library under `plate-projects/` following unify-ecs patterns
2. **Refactor sim-world** - Remove Arango-specific naming and adopt provider-agnostic storage abstractions
3. **Enable source generation** - Generate backend-specific repository implementations from provider-agnostic attributes

---

## 2. Current State Analysis

### 2.1 sim-world Storage Architecture

**Current structure:**

```
sim-world/project/
├── contracts/
│   ├── SimWorld.Abstractions/Storage/    # Provider-agnostic interfaces (already exists)
│   │   ├── IDocumentStore.cs             # Expression-based queries ✅
│   │   ├── IGraphStore.cs                # Graph traversal ✅
│   │   ├── IEventStore.cs
│   │   ├── ISpecification.cs             # Specification pattern ✅
│   │   └── ...
│   └── SimWorld.Storage/Attributes/      # Arango-specific attributes ❌
│       ├── ArangoRepositoryAttribute.cs
│       ├── AqlQueryAttribute.cs
│       └── GraphTraversalAttribute.cs
├── plugins/
│   ├── SimWorld.Storage.ArangoDB/        # ~20 collection files, tightly coupled
│   ├── SimWorld.Storage.Documents.ArangoDB/
│   ├── SimWorld.Storage.Documents.LiteDB/ # Already implements IDocumentStore ✅
│   ├── SimWorld.Storage.Events.ArangoDB/
│   ├── SimWorld.Storage.Graphs.ArangoDB/
│   ├── SimWorld.Storage.InMemory/
│   └── SimWorld.Storage.TimeSeries.QuestDB/
└── source-generators/
    └── SimWorld.Storage.Generators/       # Generates Arango-specific code ❌
        └── RepositoryGenerator.cs         # 561 lines, Arango-only
```

**Issues identified:**

1. **Arango naming in contracts** - `ArangoRepositoryAttribute`, `AqlQueryAttribute` leak implementation
2. **Generator is Arango-only** - `RepositoryGenerator.cs` hardcodes ArangoDB.Client usage
3. **31+ Arango references** in project (excluding bin/obj)
4. **RFC-025 in progress** - Already working toward provider-agnostic storage

**Good foundations:**

- `IDocumentStore` already uses `Expression<Func<T, bool>>` predicates ✅
- `IGraphStore` has clean traversal abstraction ✅
- `ISpecification<T>` pattern implemented ✅
- LiteDB provider already implements abstraction ✅

### 2.2 unify-ecs Patterns (Reference)

**Key patterns to adopt:**

```
unify-ecs/dotnet/
├── src/
│   ├── UnifyEcs.Attributes/              # Provider-agnostic attributes
│   │   ├── EcsComponentAttribute.cs
│   │   ├── EcsSystemAttribute.cs
│   │   ├── QueryAttribute.cs
│   │   └── EcsRequiresAttribute.cs       # Feature requirements
│   ├── UnifyEcs.Generators/              # Multi-backend source gen
│   │   ├── EcsGenerator.cs               # Core incremental generator
│   │   ├── EcsGenerator.Models.cs        # Parsed models
│   │   ├── Backends.Arch.cs              # Arch-specific emitter
│   │   └── Backends.Entitas.cs           # Entitas-specific emitter
│   ├── UnifyEcs.Core/                    # Runtime helpers
│   └── UnifyEcs.Runtime.Arch/            # Arch runtime support
└── tests/
```

**Source generation approach:**

1. **Attribute-driven** - User decorates types with `[EcsComponent]`, `[EcsSystem]`, `[Query]`
2. **MSBuild configuration** - `<UnifyEcsBackends>Arch;Dots</UnifyEcsBackends>`
3. **Backend emitters** - Each backend has dedicated emitter implementing `IBackendEmitter`
4. **Feature validation** - Check backend capabilities at compile-time
5. **Incremental generation** - Roslyn incremental generator for performance

### 2.3 modern-rocksdb Status

**Completed (per CAPABILITY_MATRIX.md):**

- All core KV operations ✅
- Iterator with prefix scan ✅
- WriteBatch ✅
- Column families ✅
- Snapshots ✅
- Transactions (optimistic + TransactionDB) ✅
- Backup/Restore ✅
- SST file writer + ingestion ✅
- Checkpoints ✅

**Graph layer abstractions:**

```csharp
// RocksDb.Abstractions/IGraphStore.cs - Already designed
public interface IGraphStore : IDisposable
{
    IGraphReadTx BeginRead();
    IGraphWriteTx BeginWrite();
}

public interface IGraphReadTx : IDisposable
{
    bool TryGetNode(long nodeId, Span<byte> buffer, out int written);
    bool TryGetEdge(long edgeId, Span<byte> buffer, out int written);
    IEnumerable<EdgeRef> GetOutgoingEdges(long fromId, int? edgeType = null);
    IEnumerable<EdgeRef> GetIncomingEdges(long toId, int? edgeType = null);
}
```

**Key schema (from MODERNIZATION_PLAN.md):**

```
N:<nodeId>        -> NodeRecord (properties)
E:<edgeId>        -> EdgeRecord (from, to, type, properties)
O:<fromId>:<type>:<toId>  -> edgeId (outgoing adjacency)
I:<toId>:<type>:<fromId>  -> edgeId (incoming adjacency)
```

---

## 3. Proposed Architecture: unify-storage

### 3.1 Project Structure

```
plate-projects/unify-storage/
├── README.md
├── Taskfile.yml
├── GitVersion.yml
├── .pre-commit-config.yaml
├── AGENTS.md
├── CLAUDE.md
├── build/
│   └── nuke/
│       ├── build.cmd
│       ├── build.ps1
│       └── build.sh
├── docs/
│   └── rfcs/
│       ├── RFC-0001-core-architecture.md
│       ├── RFC-0002-attribute-api-design.md
│       ├── RFC-0003-source-generator-pipeline.md
│       ├── RFC-0004-litedb-backend.md
│       ├── RFC-0005-rocksdb-backend.md
│       └── RFC-0006-arango-backend-migration.md
└── dotnet/                                    # All .NET projects under dotnet/
    ├── Directory.Build.props
    ├── Directory.Packages.props
    ├── UnifyStorage.sln
    ├── src/
    │   ├── UnifyStorage.Attributes/           # Provider-agnostic attributes
    │   │   ├── UnifyStorage.Attributes.csproj
    │   │   ├── RepositoryAttribute.cs         # [Repository(...)]
    │   │   ├── DocumentAttribute.cs           # [Document(...)]
    │   │   ├── GraphEntityAttribute.cs        # [GraphEntity(...)]
    │   │   ├── QueryAttribute.cs              # [Query(...)]
    │   │   ├── TraversalAttribute.cs          # [Traversal(...)]
    │   │   ├── StorageRequiresAttribute.cs    # Feature requirements
    │   │   └── StorageFeature.cs              # Capability flags
    │   │
    │   ├── UnifyStorage.Abstractions/         # Core interfaces (from sim-world)
    │   │   ├── UnifyStorage.Abstractions.csproj
    │   │   ├── IDocumentStore.cs
    │   │   ├── IGraphStore.cs
    │   │   ├── IEventStore.cs
    │   │   ├── IKeyValueStore.cs              # From modern-rocksdb
    │   │   ├── ISpecification.cs
    │   │   ├── QueryOptions.cs
    │   │   └── Specification.cs
    │   │
    │   ├── UnifyStorage.Generators/           # Multi-backend source gen
    │   │   ├── UnifyStorage.Generators.csproj
    │   │   ├── RepositoryGenerator.cs         # Core incremental generator
    │   │   ├── RepositoryGenerator.Models.cs
    │   │   ├── IBackendEmitter.cs
    │   │   ├── Backends/
    │   │   │   ├── LiteDbEmitter.cs           # LiteDB backend
    │   │   │   ├── RocksDbEmitter.cs          # RocksDB backend
    │   │   │   ├── ArangoDbEmitter.cs         # ArangoDB backend (migration)
    │   │   │   └── InMemoryEmitter.cs         # Testing/fallback
    │   │   └── Diagnostics.cs
    │   │
    │   ├── UnifyStorage.Runtime.LiteDb/       # LiteDB runtime helpers
    │   │   ├── UnifyStorage.Runtime.LiteDb.csproj
    │   │   ├── LiteDbDocumentStore.cs
    │   │   ├── LiteDbQueryCompiler.cs
    │   │   └── LiteDbExpressionVisitor.cs
    │   │
    │   ├── UnifyStorage.Runtime.RocksDb/      # RocksDB runtime helpers
    │   │   ├── UnifyStorage.Runtime.RocksDb.csproj
    │   │   ├── RocksDbDocumentStore.cs
    │   │   ├── RocksDbGraphStore.cs
    │   │   └── KeyBuilder.cs
    │   │
    │   └── UnifyStorage.Runtime.ArangoDB/     # ArangoDB runtime (transition)
    │       ├── UnifyStorage.Runtime.ArangoDB.csproj
    │       └── ...
    │
    └── tests/
        ├── UnifyStorage.Generators.Tests/
        │   └── UnifyStorage.Generators.Tests.csproj
        ├── UnifyStorage.Runtime.LiteDb.Tests/
        │   └── UnifyStorage.Runtime.LiteDb.Tests.csproj
        └── UnifyStorage.Runtime.RocksDb.Tests/
            └── UnifyStorage.Runtime.RocksDb.Tests.csproj
```

### 3.2 Provider-Agnostic Attributes

**Replace Arango-specific with generic:**

```csharp
// UnifyStorage.Attributes/RepositoryAttribute.cs
namespace UnifyStorage.Attributes;

/// <summary>
/// Marks a type for repository code generation across storage backends.
/// </summary>
[AttributeUsage(AttributeTargets.Interface | AttributeTargets.Class)]
public sealed class RepositoryAttribute : Attribute
{
    /// <summary>Collection/table name.</summary>
    public required string Collection { get; init; }

    /// <summary>Document/record type for storage.</summary>
    public required Type DocumentType { get; init; }

    /// <summary>Domain entity type.</summary>
    public required Type DomainType { get; init; }

    /// <summary>Optional mapper class name. Defaults to "{DomainType}Mapper".</summary>
    public string? MapperType { get; init; }

    /// <summary>Whether to generate world-scoped queries. Default: true.</summary>
    public bool IncludeWorldFilter { get; init; } = true;

    /// <summary>Property name for primary key. Default: "Key".</summary>
    public string KeyProperty { get; init; } = "Key";

    /// <summary>Property name for world scope. Default: "WorldId".</summary>
    public string WorldIdProperty { get; init; } = "WorldId";
}

/// <summary>
/// Marks a method for custom query generation.
/// Query DSL is provider-agnostic; generator translates to backend-specific.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class QueryAttribute : Attribute
{
    /// <summary>
    /// Provider-agnostic query expression using specification pattern.
    /// Example: "doc.Status == @status || doc.Status == @altStatus"
    /// </summary>
    public string? Filter { get; init; }

    /// <summary>Whether to map results to domain type. Default: true.</summary>
    public bool MapResults { get; init; } = true;
}

/// <summary>
/// Declares storage feature requirements for a repository.
/// </summary>
[AttributeUsage(AttributeTargets.Interface | AttributeTargets.Class)]
public sealed class StorageRequiresAttribute : Attribute
{
    public StorageFeature Features { get; }
    public MissingFeatureBehavior IfMissing { get; init; } = MissingFeatureBehavior.Error;

    public StorageRequiresAttribute(StorageFeature features)
    {
        Features = features;
    }
}

/// <summary>
/// Storage backend capabilities.
/// </summary>
[Flags]
public enum StorageFeature
{
    None = 0,
    Basic = 1 << 0,              // CRUD operations
    Expressions = 1 << 1,        // LINQ expression queries
    Specifications = 1 << 2,     // Specification pattern
    GraphTraversal = 1 << 3,     // Graph edges/traversal
    Transactions = 1 << 4,       // ACID transactions
    BulkOperations = 1 << 5,     // Batch insert/update
    Snapshots = 1 << 6,          // Point-in-time reads
    FullTextSearch = 1 << 7,     // Text search
    GeoSpatial = 1 << 8,         // Geo queries
}

public enum MissingFeatureBehavior
{
    Error,      // Compile-time error
    Warn,       // Warning, generate stub
    Emulate,    // Generate emulation code
    Skip        // Don't generate for this backend
}
```

### 3.3 Source Generator Architecture

**Following unify-ecs patterns:**

```csharp
// UnifyStorage.Generators/RepositoryGenerator.cs
[Generator(LanguageNames.CSharp)]
public sealed class RepositoryGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        // 1. Discover repositories with [Repository] attribute
        var repositories = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                "UnifyStorage.Attributes.RepositoryAttribute",
                predicate: (node, _) => node is TypeDeclarationSyntax,
                transform: ParseRepository);

        // 2. Load MSBuild configuration
        var config = context.AnalyzerConfigOptionsProvider
            .Select(ParseConfig);

        // 3. Combine and generate per-backend
        var combined = repositories.Collect().Combine(config);

        context.RegisterSourceOutput(combined, Generate);
    }

    private static void Generate(
        SourceProductionContext ctx,
        (ImmutableArray<RepositoryModel> Repos, GeneratorConfig Config) data)
    {
        foreach (var backend in data.Config.Backends)
        {
            var emitter = GetEmitter(backend);
            foreach (var repo in data.Repos)
            {
                var source = emitter.EmitRepository(repo);
                ctx.AddSource($"{repo.Name}.{backend}.g.cs", source);
            }
        }
    }
}
```

**MSBuild configuration:**

```xml
<!-- In consumer project .csproj -->
<PropertyGroup>
  <UnifyStorageBackends>LiteDb;RocksDb</UnifyStorageBackends>
  <UnifyStorageMissingFeaturePolicy>Warn</UnifyStorageMissingFeaturePolicy>
</PropertyGroup>

<ItemGroup>
  <PackageReference Include="UnifyStorage.Attributes" Version="1.0.0" />
  <PackageReference Include="UnifyStorage.Generators" Version="1.0.0"
                    PrivateAssets="all" OutputItemType="Analyzer" />
  <PackageReference Include="UnifyStorage.Runtime.LiteDb" Version="1.0.0" />
  <PackageReference Include="UnifyStorage.Runtime.RocksDb" Version="1.0.0" />
</ItemGroup>
```

### 3.4 Backend Emitters

**LiteDB Emitter example:**

```csharp
// UnifyStorage.Generators/Backends/LiteDbEmitter.cs
public sealed class LiteDbEmitter : IBackendEmitter
{
    public StorageBackend Backend => StorageBackend.LiteDb;

    public StorageFeature NativeFeatures =>
        StorageFeature.Basic |
        StorageFeature.Expressions |
        StorageFeature.BulkOperations;

    public StorageFeature EmulatableFeatures =>
        StorageFeature.Specifications;

    public string EmitRepository(RepositoryModel model)
    {
        var sb = new StringBuilder();

        sb.AppendLine("// <auto-generated/>");
        sb.AppendLine("// UnifyStorage Generated for LiteDB Backend");
        sb.AppendLine();
        sb.AppendLine("using LiteDB;");
        sb.AppendLine("using UnifyStorage.Runtime.LiteDb;");
        sb.AppendLine();

        // Generate class implementing interface
        sb.AppendLine($"namespace {model.Namespace};");
        sb.AppendLine();
        sb.AppendLine($"public partial class {model.ImplementationName} : {model.InterfaceName}");
        sb.AppendLine("{");

        // Constructor
        sb.AppendLine("    private readonly LiteDbDocumentStore _store;");
        sb.AppendLine($"    private const string Collection = \"{model.CollectionName}\";");
        sb.AppendLine();
        sb.AppendLine($"    public {model.ImplementationName}(LiteDbDocumentStore store)");
        sb.AppendLine("    {");
        sb.AppendLine("        _store = store ?? throw new ArgumentNullException(nameof(store));");
        sb.AppendLine("    }");

        // Generate CRUD methods using LiteDB-specific patterns
        EmitGetById(sb, model);
        EmitList(sb, model);
        EmitAdd(sb, model);
        EmitUpdate(sb, model);
        EmitDelete(sb, model);

        // Generate custom query methods
        foreach (var query in model.CustomQueries)
        {
            EmitCustomQuery(sb, model, query);
        }

        sb.AppendLine("}");
        return sb.ToString();
    }

    private void EmitGetById(StringBuilder sb, RepositoryModel model)
    {
        sb.AppendLine();
        sb.AppendLine($"    public async Task<{model.DomainType}?> GetByIdAsync(string id, CancellationToken ct = default)");
        sb.AppendLine("    {");
        sb.AppendLine($"        var doc = await _store.GetAsync<{model.DocumentType}>(Collection, id, ct);");
        sb.AppendLine($"        return doc is null ? null : {model.MapperType}.ToDomain(doc);");
        sb.AppendLine("    }");
    }

    // ... other emit methods
}
```

**RocksDB Emitter example:**

```csharp
// UnifyStorage.Generators/Backends/RocksDbEmitter.cs
public sealed class RocksDbEmitter : IBackendEmitter
{
    public StorageBackend Backend => StorageBackend.RocksDb;

    public StorageFeature NativeFeatures =>
        StorageFeature.Basic |
        StorageFeature.Transactions |
        StorageFeature.Snapshots |
        StorageFeature.GraphTraversal |  // Via key schema
        StorageFeature.BulkOperations;

    public StorageFeature EmulatableFeatures =>
        StorageFeature.Expressions |     // Compile to prefix scans
        StorageFeature.Specifications;

    public string EmitRepository(RepositoryModel model)
    {
        var sb = new StringBuilder();

        sb.AppendLine("// <auto-generated/>");
        sb.AppendLine("// UnifyStorage Generated for RocksDB Backend");
        sb.AppendLine();
        sb.AppendLine("using RocksDb.Managed;");
        sb.AppendLine("using UnifyStorage.Runtime.RocksDb;");
        sb.AppendLine();

        // RocksDB uses key-value patterns
        // Collections are column families or key prefixes
        // Documents are serialized (MessagePack/JSON)

        sb.AppendLine($"namespace {model.Namespace};");
        sb.AppendLine();
        sb.AppendLine($"public partial class {model.ImplementationName} : {model.InterfaceName}");
        sb.AppendLine("{");
        sb.AppendLine("    private readonly RocksDbDocumentStore _store;");
        sb.AppendLine($"    private static readonly byte[] CollectionPrefix = ");
        sb.AppendLine($"        System.Text.Encoding.UTF8.GetBytes(\"{model.CollectionName}:\");");
        sb.AppendLine();

        // Generate methods using RocksDB key-value patterns
        EmitGetById(sb, model);
        EmitList(sb, model);  // Uses prefix iteration
        EmitAdd(sb, model);   // Uses WriteBatch
        EmitUpdate(sb, model);
        EmitDelete(sb, model);

        sb.AppendLine("}");
        return sb.ToString();
    }

    private void EmitList(StringBuilder sb, RepositoryModel model)
    {
        sb.AppendLine();
        sb.AppendLine($"    public async IAsyncEnumerable<{model.DomainType}> ListAsync(");
        sb.AppendLine("        [EnumeratorCancellation] CancellationToken ct = default)");
        sb.AppendLine("    {");
        sb.AppendLine("        // Use prefix iteration for collection scan");
        sb.AppendLine("        using var iterator = _store.CreateIterator();");
        sb.AppendLine("        iterator.Seek(CollectionPrefix);");
        sb.AppendLine();
        sb.AppendLine("        while (iterator.Valid && iterator.Key.StartsWith(CollectionPrefix))");
        sb.AppendLine("        {");
        sb.AppendLine("            ct.ThrowIfCancellationRequested();");
        sb.AppendLine($"            var doc = _store.Deserialize<{model.DocumentType}>(iterator.Value);");
        sb.AppendLine($"            yield return {model.MapperType}.ToDomain(doc);");
        sb.AppendLine("            iterator.Next();");
        sb.AppendLine("            await Task.Yield();");
        sb.AppendLine("        }");
        sb.AppendLine("    }");
    }
}
```

### 3.5 Backend Capability Matrix

| Feature          | LiteDB    | RocksDB    | ArangoDB  | InMemory   |
| ---------------- | --------- | ---------- | --------- | ---------- |
| Basic CRUD       | ✅ Native | ✅ Native  | ✅ Native | ✅ Native  |
| LINQ Expressions | ✅ Native | 🟡 Emulate | ✅ Native | ✅ Native  |
| Specifications   | ✅ Native | 🟡 Emulate | ✅ Native | ✅ Native  |
| Graph Traversal  | ❌ Skip   | ✅ Native  | ✅ Native | 🟡 Emulate |
| Transactions     | ✅ Native | ✅ Native  | ✅ Native | ❌ Skip    |
| Bulk Operations  | ✅ Native | ✅ Native  | ✅ Native | ✅ Native  |
| Snapshots        | ❌ Skip   | ✅ Native  | ✅ Native | ❌ Skip    |
| Full Text        | ✅ Native | ❌ Skip    | ✅ Native | ❌ Skip    |
| GeoSpatial       | ❌ Skip   | ❌ Skip    | ✅ Native | ❌ Skip    |

---

## 4. sim-world Refactoring Strategy

### 4.1 Phase 1: Rename Arango-Specific Attributes (Breaking Change)

**Current → New mapping:**

| Current                       | New                                 | Location                                   |
| ----------------------------- | ----------------------------------- | ------------------------------------------ |
| `ArangoRepositoryAttribute`   | `RepositoryAttribute`               | SimWorld.Storage → UnifyStorage.Attributes |
| `AqlQueryAttribute`           | `QueryAttribute`                    | SimWorld.Storage → UnifyStorage.Attributes |
| `GraphTraversalAttribute`     | `TraversalAttribute`                | SimWorld.Storage → UnifyStorage.Attributes |
| `SimWorld.Storage.Generators` | Reference `UnifyStorage.Generators` | Source gen project                         |

### 4.2 Phase 2: Refactor Plugin Naming

**Current → New structure:**

```
plugins/
├── SimWorld.Storage.ArangoDB/           → SimWorld.Storage.Provider.ArangoDB/
├── SimWorld.Storage.Documents.ArangoDB/ → (merge into Provider.ArangoDB)
├── SimWorld.Storage.Events.ArangoDB/    → (merge into Provider.ArangoDB)
├── SimWorld.Storage.Graphs.ArangoDB/    → (merge into Provider.ArangoDB)
├── SimWorld.Storage.Documents.LiteDB/   → SimWorld.Storage.Provider.LiteDB/
├── SimWorld.Storage.InMemory/           → SimWorld.Storage.Provider.InMemory/
├── SimWorld.Storage.TimeSeries.QuestDB/ → SimWorld.Storage.Provider.QuestDB/
└── NEW: SimWorld.Storage.Provider.RocksDB/
```

### 4.3 Phase 3: Update Generator References

**Changes to `RepositoryGenerator.cs`:**

1. Remove hardcoded `using ArangoDB.Client;`
2. Remove hardcoded `ArangoDbContext` references
3. Reference `UnifyStorage.Generators` or adopt its architecture
4. Add backend selection via MSBuild properties

### 4.4 Phase 4: Add RocksDB Provider

**New plugin:**

```
plugins/SimWorld.Storage.Provider.RocksDB/
├── SimWorld.Storage.Provider.RocksDB.csproj
├── RocksDbStorageOptions.cs
├── RocksDbDocumentStore.cs        # Implements IDocumentStore
├── RocksDbGraphStore.cs           # Implements IGraphStore (from modern-rocksdb)
├── RocksDbEventStore.cs           # Implements IEventStore
└── ServiceCollectionExtensions.cs
```

**Package references:**

```xml
<ItemGroup>
  <PackageReference Include="RocksDb.Managed" Version="x.y.z" />
  <PackageReference Include="RocksDb.Providers" Version="x.y.z" />
</ItemGroup>
```

---

## 5. Implementation Roadmap

### Phase 0: Setup (1-2 days)

- [ ] Create `plate-projects/unify-storage/` directory structure
- [ ] Set up solution file, Directory.Build.props
- [ ] Create basic project files (.csproj)
- [ ] Add Taskfile.yml, GitVersion.yml

### Phase 1: Core Abstractions (2-3 days)

- [ ] Create `UnifyStorage.Abstractions` (port from SimWorld.Abstractions.Storage)
- [ ] Create `UnifyStorage.Attributes` with provider-agnostic attributes
- [ ] Define `StorageFeature` capability flags
- [ ] Write initial RFC documents

### Phase 2: Generator Framework (3-5 days)

- [ ] Create `UnifyStorage.Generators` incremental generator
- [ ] Implement `RepositoryGenerator` core logic
- [ ] Implement `IBackendEmitter` interface
- [ ] Add MSBuild configuration support

### Phase 3: Backend Emitters (5-7 days)

- [ ] Implement `LiteDbEmitter`
- [ ] Implement `InMemoryEmitter` (testing)
- [ ] Implement `ArangoDbEmitter` (migration path)
- [ ] Implement `RocksDbEmitter`

### Phase 4: Runtime Libraries (3-5 days)

- [ ] Create `UnifyStorage.Runtime.LiteDb`
- [ ] Create `UnifyStorage.Runtime.RocksDb`
- [ ] Create `UnifyStorage.Runtime.ArangoDB`
- [ ] Write unit tests for each runtime

### Phase 5: sim-world Migration (5-7 days)

- [ ] Update `SimWorld.Storage` to reference `UnifyStorage.Attributes`
- [ ] Rename/remove Arango-specific attributes
- [ ] Update storage plugins to new structure
- [ ] Create `SimWorld.Storage.Provider.RocksDB`
- [ ] Update host projects to configure backends via MSBuild
- [ ] Run full test suite

### Phase 6: Documentation & Polish (2-3 days)

- [ ] Complete RFC documents
- [ ] Update sim-world AGENTS.md
- [ ] Create migration guide
- [ ] Add benchmarks comparing backends

**Total Estimate: 21-32 days**

---

## 6. Key Decisions (RESOLVED)

### 6.1 Namespace Strategy ✅

**Decision: Fully separate namespaces** (matches unify-ecs pattern)

```csharp
namespace UnifyStorage.Attributes;     // Attributes
namespace UnifyStorage.Abstractions;   // Interfaces
namespace UnifyStorage.Runtime.LiteDb; // Runtime
```

### 6.2 sim-world Abstraction Placement ✅

**Decision: Replace entirely with UnifyStorage.Abstractions**

```csharp
// SimWorld.Abstractions.Storage removed
// All storage interfaces from UnifyStorage.Abstractions
```

### 6.3 RocksDB Graph vs Document Store ✅

**Decision: Separate stores** (matches modern-rocksdb design)

```csharp
// Use IGraphStore for graph traversal (RocksDB native)
// Use IDocumentStore for document queries (emulated)
```

### 6.4 Query DSL ✅

**Decision: Generate backend-specific queries directly**

Since we use source code generation, there's no need for an intermediate DSL. The generator emits native query code for each backend:

```csharp
// User writes (provider-agnostic):
[Repository(Collection = "languages")]
public partial interface ILanguageRepository
{
    [Query(Filter = "doc.Status == @status")]
    IAsyncEnumerable<Language> GetByStatusAsync(string status);
}

// Generator emits for LiteDB:
public IAsyncEnumerable<Language> GetByStatusAsync(string status)
{
    return _store.QueryAsync<LanguageDoc>("languages",
        doc => doc.Status == status);  // Native LiteDB expression
}

// Generator emits for ArangoDB:
public IAsyncEnumerable<Language> GetByStatusAsync(string status)
{
    var aql = "FOR doc IN languages FILTER doc.Status == @status RETURN doc";
    return _context.Query<LanguageDoc>(aql, new { status });
}

// Generator emits for RocksDB:
public IAsyncEnumerable<Language> GetByStatusAsync(string status)
{
    // Prefix scan with in-memory filter
    return _store.ScanWithFilter("languages:",
        doc => doc.Status == status);
}
```

### 6.5 Serialization ✅

**Decision: Follow backend native format, generate cross-format support when useful**

- **LiteDB**: BSON (native)
- **RocksDB**: MessagePack (efficient binary, good .NET support)
- **ArangoDB**: JSON (native)

When cross-backend scenarios require it (migration, debugging, event sourcing), generator can emit additional serialization helpers:

```csharp
// Optional: Generate for cross-backend scenarios
[Repository(Collection = "languages", GenerateCrossFormat = true)]
public partial interface ILanguageRepository { }

// Generates:
public partial class LanguageRepository
{
    // Native format for this backend
    private byte[] SerializeNative(Language entity) => MessagePackSerializer.Serialize(entity);

    // JSON for debugging/migration
    public string ToJson(Language entity) => JsonSerializer.Serialize(entity);
    public Language FromJson(string json) => JsonSerializer.Deserialize<Language>(json);
}
```

### 6.6 Graph Key Schema ✅

**Decision: Standardize modern-rocksdb schema in UnifyStorage.Abstractions**

The `N:/E:/O:/I:` key schema from modern-rocksdb is well-designed for graph traversal:

```
N:<nodeId>                      -> NodeRecord (properties)
E:<edgeId>                      -> EdgeRecord (from, to, type, properties)
O:<fromId>:<type>:<toId>        -> edgeId (outgoing adjacency index)
I:<toId>:<type>:<fromId>        -> edgeId (incoming adjacency index)
```

**Rationale:**

- Already proven in modern-rocksdb with full test coverage
- Efficient prefix scans for adjacency queries
- Type index enables filtering by edge type
- Consistent across any KV-based graph backend

This schema will be:

1. Documented in `UnifyStorage.Abstractions` as the canonical graph key schema
2. Implemented by `UnifyStorage.Runtime.RocksDb`
3. Available for other KV backends (LMDB, LevelDB) if needed in future

### 6.7 Multi-Backend Usage ✅

**Decision: Support simultaneous multi-backend usage**

Backends are NOT mutually exclusive. A single application may use:

- **LiteDB** for document storage (lightweight embedded)
- **RocksDB** for graph traversal (high-performance embedded)
- **ArangoDB** for complex queries (server-based, optional)
- **QuestDB** for time-series data

```csharp
// DI registration supports multiple backends
services.AddUnifyStorage(options =>
{
    options.AddLiteDb(cfg => cfg.ConnectionString = "sim-world.db");
    options.AddRocksDb(cfg => cfg.Path = "./rocksdb-data");
    options.AddArangoDB(cfg => cfg.ConnectionString = "http://localhost:8529");
});

// Repository can specify preferred backend
[Repository(Collection = "languages", PreferredBackend = StorageBackend.LiteDb)]
public partial interface ILanguageRepository { }

[Repository(Collection = "etymology_edges", PreferredBackend = StorageBackend.RocksDb)]
public partial interface IEtymologyGraphRepository { }
```

---

## 7. Remaining Open Questions

1. **Schema Evolution**: How do we handle document schema changes across backends?

2. **Embedded vs Server**: Should configuration distinguish between embedded (LiteDB, RocksDB) and server (ArangoDB) modes for connection management?

3. **Transaction Coordination**: When using multiple backends, should we support distributed transactions or leave that to application code?

---

## 8. References

- RFC-025: Provider-Agnostic Storage Abstraction (sim-world)
- unify-ecs RFC-0001 through RFC-0014
- modern-rocksdb MODERNIZATION_PLAN.md
- modern-rocksdb CAPABILITY_MATRIX.md
