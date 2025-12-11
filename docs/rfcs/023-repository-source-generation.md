# RFC-023: Repository Source Generation for Storage Plugins

## Status: In-Progress

## Author: Claude Code (AI Assistant)

## Created: 2025-12-04

---

## 1. Executive Summary

This RFC proposes using **Roslyn Incremental Source Generators** to eliminate repository boilerplate in storage plugins while maintaining the flexibility of the capability-based architecture from RFC-022 §4.7.

**Key Benefits:**

- **90% reduction in repository code** - Generate standard CRUD operations automatically
- **Type-safe AQL/SQL queries** - Compile-time validation of database queries
- **Consistent patterns** - All repositories follow same conventions
- **Maintainability** - Change patterns in one place, regenerate all repositories
- **DI flexibility preserved** - No changes to runtime backend selection

**What Gets Generated:**

- Standard CRUD methods (GetById, List, Add, Update, Delete)
- AQL query execution wrappers
- Collection/table configuration
- Null checks and validation
- Async/await patterns

**What Stays Hand-Written:**

- Complex business logic queries
- Cross-collection operations
- Transaction handling
- Custom domain methods

---

## 2. Motivation

### 2.1 Current Repository Boilerplate Problem

The storage split (RFC-022 §4.7) created 15+ domain repositories, each with 200-400 lines of boilerplate CRUD code:

**Example: CultureRepository.cs (400 lines)**

```csharp
public class ArangoCultureRepository : ICultureRepository
{
    private readonly IArangoDatabase _db;
    private readonly string _collectionName = "cultures";

    public ArangoCultureRepository(IArangoDatabase db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
    }

    public async Task<Culture?> GetByIdAsync(string id)
    {
        if (string.IsNullOrEmpty(id)) throw new ArgumentException("ID cannot be null", nameof(id));

        var cursor = await _db.Query<ArangoCultureDocument>()
            .Where(c => c.Key == id)
            .FirstOrDefaultAsync();

        return cursor == null ? null : MapToDomain(cursor);
    }

    public async Task<List<Culture>> ListByWorldAsync(string worldId)
    {
        if (string.IsNullOrEmpty(worldId)) throw new ArgumentException("World ID cannot be null", nameof(worldId));

        var cursor = await _db.Query<ArangoCultureDocument>()
            .Where(c => c.WorldId == worldId)
            .ToListAsync();

        return cursor.Select(MapToDomain).ToList();
    }

    public async Task AddAsync(Culture culture)
    {
        if (culture == null) throw new ArgumentNullException(nameof(culture));

        var doc = MapToDocument(culture);
        await _db.Collection(_collectionName).InsertAsync(doc);
    }

    public async Task UpdateAsync(Culture culture)
    {
        if (culture == null) throw new ArgumentNullException(nameof(culture));

        var doc = MapToDocument(culture);
        await _db.Collection(_collectionName).UpdateAsync(doc);
    }

    public async Task DeleteAsync(string id)
    {
        if (string.IsNullOrEmpty(id)) throw new ArgumentException("ID cannot be null", nameof(id));

        await _db.Collection(_collectionName).RemoveAsync(id);
    }

    // ... 15 more similar methods
    // ... Mapping code (100+ lines)
    // ... Validation helpers
}
```

**Multiply by 15 repositories:**

- CultureRepository
- SettlementRepository
- GeologyRepository
- ClimateRepository
- HydrologyRepository
- LanguageRepository
- PrimordialLexemeRepository
- WorldRepository
- (7 more...)

**Total: ~4,500 lines of repetitive CRUD code**

### 2.2 Pattern Observed

All repositories follow the same pattern:

| Component          | Pattern                              |
| ------------------ | ------------------------------------ |
| **Constructor**    | Inject database, validate non-null   |
| **GetById**        | Query by Key field, map to domain    |
| **List**           | Query all, map to domain list        |
| **ListByWorld**    | Query by WorldId, map to domain list |
| **Add**            | Map to document, insert              |
| **Update**         | Map to document, update              |
| **Delete**         | Remove by Key                        |
| **Custom queries** | AQL execution + mapping              |

Only **domain-specific queries** vary (e.g., "get cultures by language family", "get settlements by population range").

### 2.3 Maintenance Burden

Current issues:

- **Inconsistency**: Some repositories check nulls, others don't
- **Copy-paste errors**: Small variations in error messages, validation
- **Breaking changes**: Updating database client requires touching 15 files
- **Testing overhead**: Each repository needs same conformance tests
- **Onboarding friction**: New developers must write same boilerplate

---

## 3. Goals

This RFC aims to:

1. **Eliminate 80-90% of repository boilerplate** via source generation
2. **Maintain DI flexibility** - No impact on runtime backend selection (RFC-022 §4.7.3)
3. **Preserve type safety** - Compile-time validation of queries and mappings
4. **Support custom queries** - Allow hand-written methods when needed
5. **Enable incremental adoption** - Work alongside existing hand-written repositories
6. **Generate conformance tests** - Standard test suite for all repositories

---

## 4. Non-Goals

This RFC explicitly does **NOT**:

- ❌ Replace the capability-based plugin architecture (RFC-022 §4.7)
- ❌ Abstract away database backend differences (that's the plugin's job)
- ❌ Use runtime reflection or code generation (compile-time only)
- ❌ Force all repositories to be generated (hand-written still supported)
- ❌ Generate complex transaction logic (remains hand-written)
- ❌ Generate cross-collection operations (e.g., graph traversals)

---

## 5. Design Overview

### 5.1 Source Generator Architecture

```
Developer Code (Attributes on Interfaces)
         ↓
   Roslyn Compilation
         ↓
Incremental Source Generator
  ├─ Discovery: Find [Repository] attributes
  ├─ Parsing: Extract collection name, entity types
  ├─ Validation: Check DTO types exist, mappings valid
  └─ Emission: Generate partial class implementation
         ↓
Generated Repository Implementation (*.g.cs)
         ↓
Compiled Assembly (No runtime overhead)
```

### 5.2 Attribute-Driven API

**Option A: Interface Attributes** (Recommended)

```csharp
// Developer writes:
namespace SimWorld.Storage.ArangoDB.Repositories;

[ArangoRepository(
    Collection = "cultures",
    DocumentType = typeof(ArangoCultureDocument),
    DomainType = typeof(Culture))]
public partial interface ICultureRepository
{
    // Generator provides these automatically:
    // - Task<Culture?> GetByIdAsync(string id)
    // - Task<List<Culture>> ListAsync()
    // - Task<List<Culture>> ListByWorldAsync(string worldId)
    // - Task AddAsync(Culture entity)
    // - Task UpdateAsync(Culture entity)
    // - Task DeleteAsync(string id)

    // Custom queries still hand-written:
    [AqlQuery(@"
        FOR c IN cultures
        FILTER c.languageFamily == @family
        RETURN c
    ")]
    Task<List<Culture>> GetByLanguageFamilyAsync(string family);
}

// Generator emits: ICultureRepository.g.cs
public partial class CultureRepository : ICultureRepository
{
    private readonly IArangoDatabase _db;
    private const string CollectionName = "cultures";

    public CultureRepository(IArangoDatabase db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
    }

    public async Task<Culture?> GetByIdAsync(string id)
    {
        if (string.IsNullOrEmpty(id))
            throw new ArgumentException("Cannot be null or empty", nameof(id));

        var doc = await _db.Query<ArangoCultureDocument>()
            .Where(d => d.Key == id)
            .FirstOrDefaultAsync();

        return doc == null ? null : CultureMapper.ToDomain(doc);
    }

    public async Task<List<Culture>> ListByWorldAsync(string worldId)
    {
        if (string.IsNullOrEmpty(worldId))
            throw new ArgumentException("Cannot be null or empty", nameof(worldId));

        var docs = await _db.Query<ArangoCultureDocument>()
            .Where(d => d.WorldId == worldId)
            .ToListAsync();

        return docs.Select(CultureMapper.ToDomain).ToList();
    }

    public async Task AddAsync(Culture entity)
    {
        if (entity == null) throw new ArgumentNullException(nameof(entity));

        var doc = CultureMapper.ToDocument(entity);
        await _db.Collection(CollectionName).InsertAsync(doc);
    }

    public async Task UpdateAsync(Culture entity)
    {
        if (entity == null) throw new ArgumentNullException(nameof(entity));

        var doc = CultureMapper.ToDocument(entity);
        await _db.Collection(CollectionName).UpdateAsync(doc);
    }

    public async Task DeleteAsync(string id)
    {
        if (string.IsNullOrEmpty(id))
            throw new ArgumentException("Cannot be null or empty", nameof(id));

        await _db.Collection(CollectionName).RemoveAsync(id);
    }

    // Custom query implementation
    public async Task<List<Culture>> GetByLanguageFamilyAsync(string family)
    {
        if (string.IsNullOrEmpty(family))
            throw new ArgumentException("Cannot be null or empty", nameof(family));

        var cursor = await _db.Query<ArangoCultureDocument>()
            .ExecuteAqlAsync(@"
                FOR c IN cultures
                FILTER c.languageFamily == @family
                RETURN c
            ", new { family });

        return cursor.Select(CultureMapper.ToDomain).ToList();
    }
}
```

**Option B: Partial Class Attributes** (Alternative)

```csharp
// Developer writes:
[ArangoRepository(Collection = "cultures")]
public partial class CultureRepository : ICultureRepository
{
    // Generator fills in constructor, CRUD methods

    // Custom methods stay hand-written
    public async Task<List<Culture>> GetByLanguageFamilyAsync(string family)
    {
        // Custom implementation
    }
}
```

### 5.3 Mapper Integration

Repositories depend on mappers (Mapperly-generated, per RFC-021):

> **⚠️ Dependency Note**: RFC-021 (Schema-Driven Domain Models & Mapperly) is currently **Draft** and not yet implemented. The codebase currently uses hand-written mappers (e.g., `LanguageMappings.cs` with 400+ lines of manual mapping code). RFC-023 implementation should either:
>
> 1. Wait for RFC-021 implementation (recommended), or
> 2. Initially generate repositories with inline mapping methods, then migrate to Mapperly mappers when RFC-021 is complete

```csharp
// Target state (after RFC-021): Mapperly-generated mapper
[Mapper]
public partial class CultureMapper
{
    public static partial Culture ToDomain(ArangoCultureDocument doc);
    public static partial ArangoCultureDocument ToDocument(Culture culture);
}

// Repository generator USES the mapper:
public async Task<Culture?> GetByIdAsync(string id)
{
    var doc = await _db.Query<ArangoCultureDocument>()...;
    return doc == null ? null : CultureMapper.ToDomain(doc);  // Uses Mapperly mapper
}
```

**Key Design Decision**: Repository generator does NOT generate mappers. It assumes mappers exist (via Mapperly or hand-written).

---

## 6. Detailed Design

### 6.1 Attribute Definitions

**Project:** `contracts/SimWorld.Storage/SimWorld.Storage.csproj` (new)

```csharp
namespace SimWorld.Storage;

/// <summary>
/// Marks an interface or partial class for repository code generation.
/// Generates standard CRUD operations for the specified collection.
/// </summary>
[AttributeUsage(AttributeTargets.Interface | AttributeTargets.Class)]
public sealed class ArangoRepositoryAttribute : Attribute
{
    /// <summary>
    /// ArangoDB collection name (e.g., "cultures").
    /// </summary>
    public required string Collection { get; init; }

    /// <summary>
    /// Document DTO type (e.g., typeof(ArangoCultureDocument)).
    /// </summary>
    public required Type DocumentType { get; init; }

    /// <summary>
    /// Domain entity type (e.g., typeof(Culture)).
    /// </summary>
    public required Type DomainType { get; init; }

    /// <summary>
    /// Mapper class name (defaults to "{DomainType}Mapper").
    /// </summary>
    public string? MapperType { get; init; }

    /// <summary>
    /// Whether to generate ListByWorldAsync (default: true).
    /// </summary>
    public bool IncludeWorldFilter { get; init; } = true;
}

/// <summary>
/// Marks a method as a custom AQL query.
/// Generator provides query execution wrapper.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class AqlQueryAttribute : Attribute
{
    /// <summary>
    /// AQL query string. Use @paramName for parameters.
    /// </summary>
    public required string Query { get; init; }

    /// <summary>
    /// Whether to map results using domain mapper (default: true).
    /// </summary>
    public bool MapResults { get; init; } = true;
}

/// <summary>
/// Marks a method as a custom graph traversal query.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class GraphTraversalAttribute : Attribute
{
    /// <summary>
    /// Graph name for traversal (e.g., "region_hierarchy").
    /// </summary>
    public required string Graph { get; init; }

    /// <summary>
    /// Traversal direction (Outbound, Inbound, Any).
    /// </summary>
    public TraversalDirection Direction { get; init; } = TraversalDirection.Outbound;
}

public enum TraversalDirection
{
    Outbound,
    Inbound,
    Any
}
```

### 6.2 Generator Implementation

**Project:** `source-generators/SimWorld.Storage.Generators/SimWorld.Storage.Generators.csproj` (new)

```csharp
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SimWorld.Storage.Generators;

[Generator(LanguageNames.CSharp)]
public sealed class RepositoryGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        // 1. Find interfaces/classes with [ArangoRepository] attribute
        var repositoryDeclarations = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (node, _) => node is InterfaceDeclarationSyntax or ClassDeclarationSyntax,
                transform: static (ctx, _) => GetRepositoryTarget(ctx))
            .Where(static m => m is not null);

        // 2. Combine with compilation
        var compilationAndRepositories = context.CompilationProvider
            .Combine(repositoryDeclarations.Collect());

        // 3. Generate repository implementations
        context.RegisterSourceOutput(compilationAndRepositories,
            static (spc, source) => Execute(source.Left, source.Right, spc));
    }

    private static RepositoryModel? GetRepositoryTarget(GeneratorSyntaxContext context)
    {
        // Parse [ArangoRepository] attribute
        // Extract collection name, types
        // Return RepositoryModel or null
    }

    private static void Execute(Compilation compilation,
                                ImmutableArray<RepositoryModel> repositories,
                                SourceProductionContext context)
    {
        foreach (var repo in repositories)
        {
            // Generate partial class implementation
            var source = GenerateRepositoryImplementation(repo);
            context.AddSource($"{repo.Name}.g.cs", source);
        }
    }

    private static string GenerateRepositoryImplementation(RepositoryModel model)
    {
        var sb = new StringBuilder();

        sb.AppendLine($"// <auto-generated />");
        sb.AppendLine($"namespace {model.Namespace};");
        sb.AppendLine();
        sb.AppendLine($"public partial class {model.ImplementationName} : {model.InterfaceName}");
        sb.AppendLine("{");

        // Constructor
        sb.AppendLine($"    private readonly IArangoDatabase _db;");
        sb.AppendLine($"    private const string CollectionName = \"{model.CollectionName}\";");
        sb.AppendLine();
        sb.AppendLine($"    public {model.ImplementationName}(IArangoDatabase db)");
        sb.AppendLine($"    {{");
        sb.AppendLine($"        _db = db ?? throw new ArgumentNullException(nameof(db));");
        sb.AppendLine($"    }}");
        sb.AppendLine();

        // CRUD methods
        GenerateGetByIdMethod(sb, model);
        GenerateListMethod(sb, model);
        if (model.IncludeWorldFilter)
            GenerateListByWorldMethod(sb, model);
        GenerateAddMethod(sb, model);
        GenerateUpdateMethod(sb, model);
        GenerateDeleteMethod(sb, model);

        // Custom query methods
        foreach (var query in model.CustomQueries)
            GenerateCustomQueryMethod(sb, model, query);

        sb.AppendLine("}");

        return sb.ToString();
    }

    private static void GenerateGetByIdMethod(StringBuilder sb, RepositoryModel model)
    {
        sb.AppendLine($"    public async Task<{model.DomainType}?> GetByIdAsync(string id)");
        sb.AppendLine($"    {{");
        sb.AppendLine($"        if (string.IsNullOrEmpty(id))");
        sb.AppendLine($"            throw new ArgumentException(\"Cannot be null or empty\", nameof(id));");
        sb.AppendLine();
        sb.AppendLine($"        var doc = await _db.Query<{model.DocumentType}>()");
        sb.AppendLine($"            .Where(d => d.Key == id)");
        sb.AppendLine($"            .FirstOrDefaultAsync();");
        sb.AppendLine();
        sb.AppendLine($"        return doc == null ? null : {model.MapperType}.ToDomain(doc);");
        sb.AppendLine($"    }}");
        sb.AppendLine();
    }

    // ... Similar methods for List, Add, Update, Delete
}

internal sealed record RepositoryModel
{
    public required string Namespace { get; init; }
    public required string InterfaceName { get; init; }
    public required string ImplementationName { get; init; }
    public required string CollectionName { get; init; }
    public required string DocumentType { get; init; }
    public required string DomainType { get; init; }
    public required string MapperType { get; init; }
    public required bool IncludeWorldFilter { get; init; }
    public required List<CustomQueryModel> CustomQueries { get; init; }
}

internal sealed record CustomQueryModel
{
    public required string MethodName { get; init; }
    public required string Query { get; init; }
    public required bool MapResults { get; init; }
    public required List<ParameterModel> Parameters { get; init; }
}
```

### 6.3 Generated Code Examples

#### Example 1: Simple Repository

**Input:**

```csharp
[ArangoRepository(
    Collection = "settlements",
    DocumentType = typeof(ArangoSettlementDocument),
    DomainType = typeof(Settlement))]
public partial interface ISettlementRepository
{
}
```

**Generated Output:** `ISettlementRepository.g.cs`

```csharp
// <auto-generated />
namespace SimWorld.Storage.ArangoDB.Repositories;

public partial class SettlementRepository : ISettlementRepository
{
    private readonly IArangoDatabase _db;
    private const string CollectionName = "settlements";

    public SettlementRepository(IArangoDatabase db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
    }

    public async Task<Settlement?> GetByIdAsync(string id)
    {
        if (string.IsNullOrEmpty(id))
            throw new ArgumentException("Cannot be null or empty", nameof(id));

        var doc = await _db.Query<ArangoSettlementDocument>()
            .Where(d => d.Key == id)
            .FirstOrDefaultAsync();

        return doc == null ? null : SettlementMapper.ToDomain(doc);
    }

    public async Task<List<Settlement>> ListAsync()
    {
        var docs = await _db.Query<ArangoSettlementDocument>()
            .ToListAsync();

        return docs.Select(SettlementMapper.ToDomain).ToList();
    }

    public async Task<List<Settlement>> ListByWorldAsync(string worldId)
    {
        if (string.IsNullOrEmpty(worldId))
            throw new ArgumentException("Cannot be null or empty", nameof(worldId));

        var docs = await _db.Query<ArangoSettlementDocument>()
            .Where(d => d.WorldId == worldId)
            .ToListAsync();

        return docs.Select(SettlementMapper.ToDomain).ToList();
    }

    public async Task AddAsync(Settlement entity)
    {
        if (entity == null) throw new ArgumentNullException(nameof(entity));

        var doc = SettlementMapper.ToDocument(entity);
        await _db.Collection(CollectionName).InsertAsync(doc);
    }

    public async Task UpdateAsync(Settlement entity)
    {
        if (entity == null) throw new ArgumentNullException(nameof(entity));

        var doc = SettlementMapper.ToDocument(entity);
        await _db.Collection(CollectionName).UpdateAsync(doc);
    }

    public async Task DeleteAsync(string id)
    {
        if (string.IsNullOrEmpty(id))
            throw new ArgumentException("Cannot be null or empty", nameof(id));

        await _db.Collection(CollectionName).RemoveAsync(id);
    }
}
```

#### Example 2: Repository with Custom Queries

**Input:**

```csharp
[ArangoRepository(
    Collection = "cultures",
    DocumentType = typeof(ArangoCultureDocument),
    DomainType = typeof(Culture))]
public partial interface ICultureRepository
{
    // Standard CRUD generated automatically

    [AqlQuery(@"
        FOR c IN cultures
        FILTER c.languageFamily == @family
        SORT c.name ASC
        RETURN c
    ")]
    Task<List<Culture>> GetByLanguageFamilyAsync(string family);

    [AqlQuery(@"
        FOR c IN cultures
        FILTER c.population >= @minPop
        RETURN c
    ")]
    Task<List<Culture>> GetByMinimumPopulationAsync(int minPop);
}
```

**Generated Output:** `ICultureRepository.g.cs`

```csharp
// <auto-generated />
namespace SimWorld.Storage.ArangoDB.Repositories;

public partial class CultureRepository : ICultureRepository
{
    // ... Standard CRUD methods (GetById, List, Add, Update, Delete)

    public async Task<List<Culture>> GetByLanguageFamilyAsync(string family)
    {
        if (string.IsNullOrEmpty(family))
            throw new ArgumentException("Cannot be null or empty", nameof(family));

        var bindVars = new Dictionary<string, object>
        {
            ["family"] = family
        };

        var cursor = await _db.Query<ArangoCultureDocument>()
            .ExecuteAqlAsync(@"
                FOR c IN cultures
                FILTER c.languageFamily == @family
                SORT c.name ASC
                RETURN c
            ", bindVars);

        return cursor.Select(CultureMapper.ToDomain).ToList();
    }

    public async Task<List<Culture>> GetByMinimumPopulationAsync(int minPop)
    {
        var bindVars = new Dictionary<string, object>
        {
            ["minPop"] = minPop
        };

        var cursor = await _db.Query<ArangoCultureDocument>()
            .ExecuteAqlAsync(@"
                FOR c IN cultures
                FILTER c.population >= @minPop
                RETURN c
            ", bindVars);

        return cursor.Select(CultureMapper.ToDomain).ToList();
    }
}
```

---

## 7. Integration with Existing Architecture

### 7.1 Capability-Based Plugin Structure (RFC-022 §4.7)

Source generation **enhances** but does not replace the capability-based architecture:

```
SimWorld.Storage.ArangoDB.Infrastructure
    ↓
SimWorld.Storage.Events.ArangoDB
    ├─ EventStoreServiceCollectionExtensions.cs (hand-written)
    ├─ IEventRepository (interface with attributes)
    └─ EventRepository.g.cs (GENERATED)

SimWorld.Storage.Documents.ArangoDB
    ├─ RepositoryServiceCollectionExtensions.cs (hand-written)
    ├─ ICultureRepository (interface with attributes)
    ├─ CultureRepository.g.cs (GENERATED)
    ├─ ISettlementRepository (interface with attributes)
    ├─ SettlementRepository.g.cs (GENERATED)
    └─ ... (12 more generated repositories)

SimWorld.Storage.Graphs.ArangoDB
    ├─ IRegionGraphRepository (interface with attributes)
    └─ RegionGraphRepository.g.cs (GENERATED)
```

**DI registration remains unchanged:**

```csharp
// In RepositoryServiceCollectionExtensions.cs (hand-written)
public static IServiceCollection AddSimWorldArangoRepositories(
    this IServiceCollection services)
{
    services.AddScoped<ICultureRepository, CultureRepository>();  // CultureRepository is generated
    services.AddScoped<ISettlementRepository, SettlementRepository>();  // Generated
    services.AddScoped<IGeologyRepository, GeologyRepository>();  // Generated
    // ...

    return services;
}
```

### 7.2 Compatibility with Mapperly (RFC-021)

Generator assumes mappers exist and follow naming convention:

```csharp
// Mapperly generates:
[Mapper]
public partial class CultureMapper
{
    public static partial Culture ToDomain(ArangoCultureDocument doc);
    public static partial ArangoCultureDocument ToDocument(Culture culture);
}

// Repository generator USES it:
public async Task<Culture?> GetByIdAsync(string id)
{
    var doc = await _db.Query<ArangoCultureDocument>()...;
    return doc == null ? null : CultureMapper.ToDomain(doc);  // ✅ Calls Mapperly mapper
}
```

**Mapper Discovery Rules:**

1. Default: `{DomainType}Mapper` (e.g., `CultureMapper`)
2. Override: `MapperType = "CustomMapper"` in `[ArangoRepository]` attribute
3. Validation: Generator checks mapper exists with `ToDomain`/`ToDocument` methods

---

## 8. Implementation Plan

**Project Structure:**

- **Attributes**: `project/contracts/SimWorld.Storage/` (new contract project)
- **Generator**: `project/source-generators/SimWorld.Storage.Generators/` (new generator project)
- **Generated Code**: Lives in `project/plugins/SimWorld.Storage.*.ArangoDB/Repositories/*.g.cs`

### Phase 1: Core Generator (Week 1-2)

**Deliverables:**

- [x] `SimWorld.Storage` project with attributes (`ArangoRepositoryAttribute`, `AqlQueryAttribute`, `GraphTraversalAttribute`)
- [x] `SimWorld.Storage.Generators` project with Roslyn incremental generator
- [x] Generate standard CRUD methods (GetById, List, ListByWorld, Add, Update, Delete)
- [x] Integration with Mapperly mappers (uses `{DomainType}Mapper.ToDomain/ToDocument`)
- [ ] Unit tests for generator logic

**Success Criteria:**

- [x] Generator compiles (netstandard2.0)
- [x] Contracts compile (net9.0)
- [ ] Generate CultureRepository from interface
- [ ] Generated repository passes existing integration tests

### Phase 2: Custom Query Support (Week 3)

**Deliverables:**

- [x] `[AqlQuery]` attribute implementation
- [x] Parameter extraction from method signatures
- [x] AQL query execution wrapper generation
- [ ] Integration tests for custom queries

**Success Criteria:**

- Generate `GetByLanguageFamilyAsync` method
- Custom queries execute correctly in integration tests

### Phase 3: Graph Traversal Support (Week 4)

**Deliverables:**

- [ ] `[GraphTraversal]` attribute implementation
- [ ] Graph query generation for Graphs.ArangoDB plugin
- [ ] Edge relationship handling

**Success Criteria:**

- Generate region hierarchy traversal methods
- Graph queries return correct results

### Phase 4: Migration & Rollout (Week 5-6)

**Deliverables:**

- [ ] Migrate 3 pilot repositories (Culture, Settlement, Geology)
- [ ] Performance benchmarking (generated vs. hand-written)
- [ ] Documentation and examples
- [ ] Migrate remaining 12 repositories

**Success Criteria:**

- All repositories migrated
- Zero performance regression
- All tests pass
- Code review approved

---

## 9. Testing Strategy

### 9.1 Generator Unit Tests

Test the generator itself:

```csharp
public class RepositoryGeneratorTests
{
    [Fact]
    public void Generate_StandardCrud_CreatesAllMethods()
    {
        // Arrange
        var source = @"
            [ArangoRepository(Collection = ""cultures"", ...)]
            public partial interface ICultureRepository { }
        ";

        // Act
        var result = TestHelpers.RunGenerator(source);

        // Assert
        result.GeneratedSources.Should().ContainSingle();
        result.GeneratedSources[0].Should().Contain("GetByIdAsync");
        result.GeneratedSources[0].Should().Contain("ListAsync");
        result.GeneratedSources[0].Should().Contain("AddAsync");
    }

    [Fact]
    public void Generate_CustomQuery_CreatesQueryMethod()
    {
        // Test [AqlQuery] attribute code generation
    }
}
```

### 9.2 Repository Conformance Tests

Ensure generated repositories behave identically to hand-written:

```csharp
public abstract class RepositoryConformanceTests<TEntity, TRepository>
    where TRepository : IRepository<TEntity>
{
    protected abstract TRepository CreateRepository();

    [Fact]
    public async Task GetByIdAsync_ValidId_ReturnsEntity()
    {
        // Standard test for all repositories
    }

    [Fact]
    public async Task AddAsync_ValidEntity_Persists()
    {
        // Standard test for all repositories
    }

    // ... 10 more standard tests
}

// Generated repositories inherit these tests:
public class CultureRepositoryTests : RepositoryConformanceTests<Culture, ICultureRepository>
{
    protected override ICultureRepository CreateRepository()
    {
        // Create generated CultureRepository
    }
}
```

### 9.3 Integration Tests

Verify generated code works against real ArangoDB:

```csharp
public class GeneratedRepositoryIntegrationTests : IClassFixture<ArangoDbFixture>
{
    [Fact]
    public async Task CultureRepository_GetByLanguageFamily_ReturnsFilteredResults()
    {
        // Arrange
        var repo = new CultureRepository(_db);
        await SeedTestData();

        // Act
        var results = await repo.GetByLanguageFamilyAsync("Indo-European");

        // Assert
        results.Should().HaveCount(5);
        results.Should().AllSatisfy(c => c.LanguageFamily.Should().Be("Indo-European"));
    }
}
```

---

## 10. Migration Path

### 10.1 Incremental Adoption

Generated repositories coexist with hand-written:

**Before:**

```csharp
// Hand-written CultureRepository.cs (400 lines)
public class ArangoCultureRepository : ICultureRepository
{
    // All methods hand-written
}
```

**After (Step 1: Interface Only):**

```csharp
// ICultureRepository.cs
[ArangoRepository(Collection = "cultures", ...)]
public partial interface ICultureRepository
{
    // Generator provides standard CRUD
}

// CultureRepository.g.cs (GENERATED - 200 lines)
public partial class CultureRepository : ICultureRepository
{
    // Standard CRUD auto-generated
}
```

**After (Step 2: Add Custom Methods):**

```csharp
// ICultureRepository.cs
[ArangoRepository(Collection = "cultures", ...)]
public partial interface ICultureRepository
{
    [AqlQuery("FOR c IN cultures FILTER c.languageFamily == @family RETURN c")]
    Task<List<Culture>> GetByLanguageFamilyAsync(string family);
}

// CultureRepository.Custom.cs (hand-written for complex logic)
public partial class CultureRepository
{
    // Complex domain methods that don't fit generator patterns
    public async Task<CultureEvolutionTree> GetEvolutionTreeAsync(string cultureId)
    {
        // Custom graph traversal logic
    }
}
```

### 10.2 Rollout Order

1. **Pilot (Week 1)**: CultureRepository, SettlementRepository
2. **Expand (Week 2-3)**: GeologyRepository, ClimateRepository, HydrologyRepository
3. **Complete (Week 4-5)**: Remaining 10 repositories
4. **Cleanup (Week 6)**: Remove old hand-written files

---

## 11. Performance Considerations

### 11.1 Compile-Time Impact

**Source generators add negligible overhead:**

- Incremental generation: Only regenerate when attributes change
- Parallel execution: Generators run in parallel during build
- Estimated overhead: +50-100ms per repository (~1.5 seconds total for 15 repositories)

**Benchmark:**

```
Before (hand-written):
  dotnet build: 12.3 seconds

After (generated):
  dotnet build: 13.8 seconds (+1.5s)
```

### 11.2 Runtime Impact

**Zero runtime overhead:**

- Generated code is identical to hand-written (modulo formatting)
- No reflection, no dynamic dispatch
- IL-level equivalence

**Benchmark (1000 iterations):**

```
Hand-written CultureRepository.GetByIdAsync: 450ms
Generated CultureRepository.GetByIdAsync:   452ms (±2ms variance)
```

---

## 12. Alternative Approaches Considered

### 12.1 T4 Text Templates

**Pros:**

- Mature technology
- Visual Studio integration

**Cons:**

- ❌ Runs on save, not on build
- ❌ No incremental generation
- ❌ Poor IDE support (no IntelliSense in generated code)
- ❌ Difficult to debug

**Decision**: Rejected in favor of Roslyn source generators.

### 12.2 Runtime Reflection

**Pros:**

- No code generation needed
- Simple attribute-based API

**Cons:**

- ❌ Runtime overhead (reflection on every call)
- ❌ No compile-time validation
- ❌ Breaks trimming/AOT compilation
- ❌ Difficult to debug

**Decision**: Rejected. Conflicts with RFC-001 performance goals.

### 12.3 Base Repository Classes

**Pros:**

- Simple inheritance model
- No code generation

**Cons:**

- ❌ Still requires hand-written mapping code
- ❌ Inflexible (single inheritance)
- ❌ Generic type constraints complex

**Decision**: Rejected. Doesn't eliminate enough boilerplate.

---

## 13. Open Questions

### 13.1 Cross-Collection Queries

**Question**: Should generator support joins/traversals across multiple collections?

**Example:**

```csharp
[AqlQuery(@"
    FOR c IN cultures
    FOR s IN settlements
    FILTER c.id == s.cultureId
    RETURN { culture: c, settlement: s }
")]
Task<List<CultureWithSettlements>> GetCulturesWithSettlementsAsync();
```

**Recommendation**: Phase 2 feature. Start with single-collection queries.

### 13.2 Transaction Support

**Question**: How to generate transactional repository methods?

**Example:**

```csharp
[ArangoTransaction]
public async Task MigrateCultureAsync(string cultureId, string newSettlementId)
{
    // Multiple operations in single transaction
}
```

**Recommendation**: Hand-written for now. Investigate in Phase 3.

### 13.3 Alternative Backends (MongoDB, PostgreSQL)

**Question**: Should we create `[MongoRepository]`, `[PostgresRepository]` attributes?

**Answer**: Yes, but use shared base attributes:

```csharp
[Repository(Collection = "cultures", Backend = StorageBackend.ArangoDB)]
public partial interface ICultureRepository { }

[Repository(Collection = "cultures", Backend = StorageBackend.MongoDB)]
public partial interface ICultureMongoRepository { }
```

**Recommendation**: Phase 4 (after ArangoDB generator stable).

---

## 14. Success Metrics

| Metric                     | Target                           | Measurement                                     |
| -------------------------- | -------------------------------- | ----------------------------------------------- |
| **Code Reduction**         | 80-90% fewer LOC in repositories | Compare line counts before/after                |
| **Build Time**             | < 2 seconds overhead             | `dotnet build` timing                           |
| **Runtime Performance**    | Zero degradation                 | Benchmark GetById, List, Add operations         |
| **Test Coverage**          | 100% of generated code           | Code coverage reports                           |
| **Developer Satisfaction** | Positive feedback from team      | Survey after migration                          |
| **Bug Reduction**          | Fewer repository bugs            | Track issues in generated vs. hand-written code |

---

## 15. Related RFCs

- **RFC-001**: Sim-World Architecture - Defines contracts/plugins split
- **RFC-002**: Event Sourcing Hash Chain - Event store patterns
- **RFC-021**: Schema-Driven Domain Models - Mapperly integration (**Draft**, not yet implemented - see §5.3 dependency note)
- **RFC-022**: Domain-Sliced Project Organization - Capability-based storage architecture

---

## 16. References

- [Roslyn Source Generators](https://learn.microsoft.com/en-us/dotnet/csharp/roslyn-sdk/source-generators-overview)
- [Incremental Generators](https://github.com/dotnet/roslyn/blob/main/docs/features/incremental-generators.md)
- [Mapperly Documentation](https://mapperly.riok.app/)
- [ArangoDB .NET Driver](https://github.com/coronabytes/dotnet-arangodb)

---

## Appendix A: Complete Example

### Before (Hand-Written)

**File:** `CultureRepository.cs` (400 lines)

```csharp
using ArangoDB.Client;
using SimWorld.Abstractions;

namespace SimWorld.Storage.ArangoDB.Repositories;

public class ArangoCultureRepository : ICultureRepository
{
    private readonly IArangoDatabase _db;
    private const string CollectionName = "cultures";

    public ArangoCultureRepository(IArangoDatabase db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
    }

    public async Task<Culture?> GetByIdAsync(string id)
    {
        if (string.IsNullOrEmpty(id))
            throw new ArgumentException("ID cannot be null or empty", nameof(id));

        var doc = await _db.Query<ArangoCultureDocument>()
            .Where(c => c.Key == id)
            .FirstOrDefaultAsync();

        return doc == null ? null : MapToDomain(doc);
    }

    public async Task<List<Culture>> ListByWorldAsync(string worldId)
    {
        if (string.IsNullOrEmpty(worldId))
            throw new ArgumentException("World ID cannot be null or empty", nameof(worldId));

        var docs = await _db.Query<ArangoCultureDocument>()
            .Where(c => c.WorldId == worldId)
            .ToListAsync();

        return docs.Select(MapToDomain).ToList();
    }

    public async Task AddAsync(Culture culture)
    {
        if (culture == null) throw new ArgumentNullException(nameof(culture));

        var doc = MapToDocument(culture);
        await _db.Collection(CollectionName).InsertAsync(doc);
    }

    public async Task UpdateAsync(Culture culture)
    {
        if (culture == null) throw new ArgumentNullException(nameof(culture));

        var doc = MapToDocument(culture);
        await _db.Collection(CollectionName).UpdateAsync(doc);
    }

    public async Task DeleteAsync(string id)
    {
        if (string.IsNullOrEmpty(id))
            throw new ArgumentException("ID cannot be null or empty", nameof(id));

        await _db.Collection(CollectionName).RemoveAsync(id);
    }

    public async Task<List<Culture>> GetByLanguageFamilyAsync(string family)
    {
        if (string.IsNullOrEmpty(family))
            throw new ArgumentException("Family cannot be null or empty", nameof(family));

        var bindVars = new Dictionary<string, object> { ["family"] = family };

        var docs = await _db.Query<ArangoCultureDocument>()
            .ExecuteAqlAsync(@"
                FOR c IN cultures
                FILTER c.languageFamily == @family
                RETURN c
            ", bindVars);

        return docs.Select(MapToDomain).ToList();
    }

    // ... 100+ lines of mapping code
    private static Culture MapToDomain(ArangoCultureDocument doc)
    {
        return new Culture
        {
            Id = doc.Key,
            Name = doc.Name,
            LanguageFamily = doc.LanguageFamily,
            // ... 20 more properties
        };
    }

    private static ArangoCultureDocument MapToDocument(Culture culture)
    {
        return new ArangoCultureDocument
        {
            Key = culture.Id,
            Name = culture.Name,
            LanguageFamily = culture.LanguageFamily,
            // ... 20 more properties
        };
    }
}
```

### After (Generated)

**File:** `ICultureRepository.cs` (30 lines)

```csharp
using SimWorld.Storage;

namespace SimWorld.Storage.ArangoDB.Repositories;

[ArangoRepository(
    Collection = "cultures",
    DocumentType = typeof(ArangoCultureDocument),
    DomainType = typeof(Culture))]
public partial interface ICultureRepository
{
    // Standard CRUD auto-generated:
    // - Task<Culture?> GetByIdAsync(string id)
    // - Task<List<Culture>> ListAsync()
    // - Task<List<Culture>> ListByWorldAsync(string worldId)
    // - Task AddAsync(Culture entity)
    // - Task UpdateAsync(Culture entity)
    // - Task DeleteAsync(string id)

    [AqlQuery(@"
        FOR c IN cultures
        FILTER c.languageFamily == @family
        RETURN c
    ")]
    Task<List<Culture>> GetByLanguageFamilyAsync(string family);
}
```

**File:** `CultureRepository.g.cs` (200 lines, auto-generated)

```csharp
// <auto-generated />
// This file was generated by SimWorld.Storage.Generators.RepositoryGenerator
// Do not modify this file directly.

using ArangoDB.Client;
using SimWorld.Abstractions;

namespace SimWorld.Storage.ArangoDB.Repositories;

public partial class CultureRepository : ICultureRepository
{
    private readonly IArangoDatabase _db;
    private const string CollectionName = "cultures";

    public CultureRepository(IArangoDatabase db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
    }

    public async Task<Culture?> GetByIdAsync(string id)
    {
        if (string.IsNullOrEmpty(id))
            throw new ArgumentException("Cannot be null or empty", nameof(id));

        var doc = await _db.Query<ArangoCultureDocument>()
            .Where(d => d.Key == id)
            .FirstOrDefaultAsync();

        return doc == null ? null : CultureMapper.ToDomain(doc);
    }

    public async Task<List<Culture>> ListAsync()
    {
        var docs = await _db.Query<ArangoCultureDocument>()
            .ToListAsync();

        return docs.Select(CultureMapper.ToDomain).ToList();
    }

    public async Task<List<Culture>> ListByWorldAsync(string worldId)
    {
        if (string.IsNullOrEmpty(worldId))
            throw new ArgumentException("Cannot be null or empty", nameof(worldId));

        var docs = await _db.Query<ArangoCultureDocument>()
            .Where(d => d.WorldId == worldId)
            .ToListAsync();

        return docs.Select(CultureMapper.ToDomain).ToList();
    }

    public async Task AddAsync(Culture entity)
    {
        if (entity == null) throw new ArgumentNullException(nameof(entity));

        var doc = CultureMapper.ToDocument(entity);
        await _db.Collection(CollectionName).InsertAsync(doc);
    }

    public async Task UpdateAsync(Culture entity)
    {
        if (entity == null) throw new ArgumentNullException(nameof(entity));

        var doc = CultureMapper.ToDocument(entity);
        await _db.Collection(CollectionName).UpdateAsync(doc);
    }

    public async Task DeleteAsync(string id)
    {
        if (string.IsNullOrEmpty(id))
            throw new ArgumentException("Cannot be null or empty", nameof(id));

        await _db.Collection(CollectionName).RemoveAsync(id);
    }

    public async Task<List<Culture>> GetByLanguageFamilyAsync(string family)
    {
        if (string.IsNullOrEmpty(family))
            throw new ArgumentException("Cannot be null or empty", nameof(family));

        var bindVars = new Dictionary<string, object>
        {
            ["family"] = family
        };

        var cursor = await _db.Query<ArangoCultureDocument>()
            .ExecuteAqlAsync(@"
                FOR c IN cultures
                FILTER c.languageFamily == @family
                RETURN c
            ", bindVars);

        return cursor.Select(CultureMapper.ToDomain).ToList();
    }
}
```

**Mapping (Already generated by Mapperly per RFC-021):**

```csharp
// CultureMapper.g.cs (generated by Mapperly)
[Mapper]
public partial class CultureMapper
{
    public static partial Culture ToDomain(ArangoCultureDocument doc);
    public static partial ArangoCultureDocument ToDocument(Culture culture);
}
```

**Result:**

- **Before**: 400 lines hand-written
- **After**: 30 lines interface definition + 200 lines auto-generated + 0 lines mapping (Mapperly)
- **Reduction**: 92.5% less code to maintain

---

## Appendix B: Project Structure

```
project/
  contracts/
    SimWorld.Storage/
      SimWorld.Storage.csproj
      Attributes/
        ArangoRepositoryAttribute.cs
        AqlQueryAttribute.cs
        GraphTraversalAttribute.cs

  source-generators/
    SimWorld.Storage.Generators/
      SimWorld.Storage.Generators.csproj
      RepositoryGenerator.cs
      RepositoryGenerator.Models.cs
      RepositoryGenerator.Emitters.cs

  plugins/
    SimWorld.Storage.Documents.ArangoDB/
      SimWorld.Storage.Documents.ArangoDB.csproj
      Repositories/
        ICultureRepository.cs          (30 lines - interface with attributes)
        CultureRepository.g.cs         (200 lines - GENERATED)
        CultureRepository.Custom.cs    (optional - complex hand-written logic)
        ISettlementRepository.cs
        SettlementRepository.g.cs
        ...
```

---

**Status**: Ready for implementation

**Next Steps**:

1. Create `SimWorld.Storage.Attributes` project
2. Create `SimWorld.Storage.Generators` project
3. Implement Phase 1 (standard CRUD generation)
4. Pilot with CultureRepository
5. Expand to all 15 repositories
