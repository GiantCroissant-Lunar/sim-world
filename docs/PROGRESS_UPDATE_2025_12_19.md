# Progress Update - December 19, 2025

## Summary

Completed **UnifyStorage adoption Phase 4** for the SimWorld Language domain storage surfaces.

This phase migrated the remaining language/lexeme-related repositories to the **UnifyStorage + LiteDB** pattern, integrated the LiteDB documents plugin into the `SimWorld.sln` build graph, and retired the legacy in-repo storage source generator projects from the solution.

The solution builds and tests cleanly after the changes.

## Completed Items

### 1. LiteDB Documents Plugin Integrated into Solution Build Graph

- Added the `SimWorld.Storage.Documents.LiteDB` plugin project into `project/SimWorld.sln` so it is part of the standard build/test graph.
- Ensures LiteDB-backed repositories do not silently rot outside CI.

### 2. Migrated Language-Domain Repositories to UnifyStorage + LiteDB

The following domain repositories were migrated to the UnifyStorage + LiteDB pattern:

- `ILanguageRepository`
- `ILexemeRepository`
- `IOrthFormRepository`
- `IGlyphRepository`

Implementation approach:

- **Documents**: Added LiteDB document DTOs for each aggregate.
- **Mapping**: Added JSON-based mappers between domain models and LiteDB documents.
- **Generated repo interfaces**: Added UnifyStorage repository interfaces annotated with `UnifyStorage.Attributes`.
- **Adapters**: Implemented thin adapters that preserve the existing domain repository APIs by delegating to the generated document repositories.
- **DI**: Registered new repositories in the LiteDB plugin’s service collection extensions.

Key added files (LiteDB plugin):

- **Documents**
  - `plugins/SimWorld.Storage.Documents.LiteDB/Repositories/LiteDbLanguageDocument.cs`
  - `plugins/SimWorld.Storage.Documents.LiteDB/Repositories/LiteDbLexemeDocument.cs`
  - `plugins/SimWorld.Storage.Documents.LiteDB/Repositories/LiteDbOrthFormDocument.cs`
  - `plugins/SimWorld.Storage.Documents.LiteDB/Repositories/LiteDbGlyphDocument.cs`
- **Mappers**
  - `plugins/SimWorld.Storage.Documents.LiteDB/Repositories/LiteDbLanguageMapper.cs`
  - `plugins/SimWorld.Storage.Documents.LiteDB/Repositories/LiteDbLexemeMapper.cs`
  - `plugins/SimWorld.Storage.Documents.LiteDB/Repositories/LiteDbOrthFormMapper.cs`
  - `plugins/SimWorld.Storage.Documents.LiteDB/Repositories/LiteDbGlyphMapper.cs`
- **UnifyStorage repository interfaces (generated-impl targets)**
  - `plugins/SimWorld.Storage.Documents.LiteDB/Repositories/ILanguageDocumentRepository.cs`
  - `plugins/SimWorld.Storage.Documents.LiteDB/Repositories/ILexemeDocumentRepository.cs`
  - `plugins/SimWorld.Storage.Documents.LiteDB/Repositories/IOrthFormDocumentRepository.cs`
  - `plugins/SimWorld.Storage.Documents.LiteDB/Repositories/IGlyphDocumentRepository.cs`
- **Adapters (domain repository implementations)**
  - `plugins/SimWorld.Storage.Documents.LiteDB/Repositories/LiteDbLanguageRepository.cs`
  - `plugins/SimWorld.Storage.Documents.LiteDB/Repositories/LiteDbLexemeRepository.cs`
  - `plugins/SimWorld.Storage.Documents.LiteDB/Repositories/LiteDbOrthFormRepository.cs`
  - `plugins/SimWorld.Storage.Documents.LiteDB/Repositories/LiteDbGlyphRepository.cs`

### 3. Resolved UnifyStorage Query Return Type Mismatch

During migration, the generator contract required UnifyStorage `[Query]` methods to return `IAsyncEnumerable<T>` (rather than `Task<List<T>>`).

Changes:

- Updated LiteDB UnifyStorage repository interfaces to use `IAsyncEnumerable<T>`.
- Updated adapters to **materialize** the async stream into lists where the domain interfaces still return lists.

This ensured the UnifyStorage generator output and consumer contracts were aligned, while keeping the existing domain APIs stable.

### 4. Cleanup / Retirement of Legacy Storage Generator Projects

To reduce build graph complexity and avoid accidental coupling to the legacy approach:

- Removed legacy projects from `SimWorld.sln`:
  - `SimWorld.Storage.Generators`
  - `SimWorld.Tests.GeneratorPilot`

Source was retained in-tree (no deletion), but the solution/build no longer depends on these projects.

### 5. Option B: Quarantined Legacy `SimWorld.Storage.Attributes`

The legacy in-repo attributes under `contracts/SimWorld.Storage/Attributes/` were retained (for reference/back-compat), but remaining compiled usages outside the contract surface were removed.

- Removed the remaining `SimWorld.Storage.Attributes` usage from:
  - `plugins/SimWorld.Storage.Documents.ArangoDB/Repositories/Generated/IGeneratedWorldRepository.cs`

This leaves the legacy attribute types isolated to the contract surface (and legacy generator source) without active consumption in the plugin implementations.

## Verification

From `project/`:

- `dotnet build SimWorld.sln -c Release` — OK
- `dotnet test SimWorld.sln -c Release` — OK

## Follow-ups

- Consider whether `contracts/SimWorld.Storage/Attributes/` should eventually be:
  - fully replaced with `UnifyStorage.Attributes` usage in SimWorld-owned code, or
  - moved to a clearly marked legacy package/folder to reduce accidental adoption.
- Optional: reduce analyzer warnings in `SimWorld.Storage.Documents.ArangoDB` (non-blocking).
