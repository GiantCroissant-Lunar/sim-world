# Handover: Embedded Storage (LiteDB DocStore) + Solution Restore Fixes

Date: 2025-12-16

## Goal

Implement embedded/local-first storage providers for SimWorld:

- Documents: LiteDB (`IDocumentStore`)
- Events: LiteDB (`IEventStore`)
- Graph: Lightning.NET / LMDB (`IGraphStore`)

Keep existing abstractions (`IDocumentStore`, `IEventStore`, `IGraphStore`) unchanged and wire providers via config (like existing `IEventStore` selection in `SimWorld.Api`).

## What was completed in this session

### 1) Central package versions

Updated:

- `project/Directory.Packages.props`
  - Added `LiteDB` = `5.0.21`
  - Added `LightningDB` = `0.8.1.52127`

### 2) New plugin project: LiteDB-backed `IDocumentStore`

Created new project folder:

- `project/plugins/SimWorld.Storage.Documents.LiteDB/`

Created files:

- `SimWorld.Storage.Documents.LiteDB.csproj`
- `LiteDbDocumentStoreOptions.cs`
- `LiteDbDocumentStore.cs`
- `LiteDbDocumentStoreServiceCollectionExtensions.cs`
- `Filter/LiteDbFilterCompiler.cs`

Notes:

- `LiteDbDocumentStore` implements `SimWorld.Abstractions.Storage.IDocumentStore`.
- Storage is a single LiteDB file by default: `Filename=simworld-documents.db;Connection=shared`.
- IDs:
  - Uses LiteDB `_id` = the provided `id` argument.
  - Also writes `Id` and `Key` fields into the stored document when absent.

Filter support scope (implemented as in-memory scan + predicate evaluation):

- Equality / inequality:
  - `doc.Prop == 'value'`
  - `doc.Prop != 'value'`
- Boolean:
  - `doc.Prop == true/false`
- Null checks:
  - `doc.Prop == null`
  - `doc.Prop != null`
- Numeric comparisons:
  - `doc.Prop >= 123`, `<=`, `<`, `>`
- Membership:
  - `'{value}' IN doc.SomeList`
  - Works with:
    - list of strings
    - list of embedded documents (matches embedded `Id` or `Name`)
- Dictionary key existence:
  - `HAS(doc.Languages, '{languageId}')`
- Composition:
  - `AND` / `OR` with a simple split strategy

Important implementation details:

- `CountAsync(collection, filter)` now uses **BsonDocument-based evaluation** (`CompileBson`) to avoid the earlier bug where using `object` would not match anything.

### 3) Fixed solution restore/build blockers

`dotnet build SimWorld.sln` initially failed due to duplicate/ambiguous project names.

Fix applied:

- In `project/SimWorld.sln`, contract projects were renamed in the solution to `*.Contracts` display names where they overlap with plugin project names.

Additionally, NuGet restore remained ambiguous until we ensured unique restore project names.
To resolve, we set unique `AssemblyName` in several contract projects:

- `contracts/SimWorld.Climate/SimWorld.Climate.csproj`
  - `AssemblyName = SimWorld.Climate.Contracts`
- `contracts/SimWorld.Culture/SimWorld.Culture.csproj`
  - `AssemblyName = SimWorld.Culture.Contracts`
- `contracts/SimWorld.Geology/SimWorld.Geology.csproj`
  - `AssemblyName = SimWorld.Geology.Contracts`
- `contracts/SimWorld.Hydrology/SimWorld.Hydrology.csproj`
  - `AssemblyName = SimWorld.Hydrology.Contracts`
- `contracts/SimWorld.Language/SimWorld.Language.csproj`
  - `AssemblyName = SimWorld.Language.Contracts`
- `contracts/SimWorld.Political/SimWorld.Political.csproj`
  - `AssemblyName = SimWorld.Political.Contracts`
- `contracts/SimWorld.Settlement/SimWorld.Settlement.csproj`
  - `AssemblyName = SimWorld.Settlement.Contracts`
- `contracts/SimWorld.Species/SimWorld.Species.csproj`
  - `AssemblyName = SimWorld.Species.Contracts`

### 4) Verification run

From `project/`:

- `dotnet build SimWorld.sln -c Release` -> OK (warnings only)
- `dotnet test SimWorld.sln -c Release --no-build` -> OK (860 tests passed)

## Known issues / risks

### A) LiteDB filter compiler robustness

The filter compiler is intentionally small and only supports the patterns observed in `Arango*Reader` classes. Any new filter string patterns will currently throw `NotSupportedException`.

### B) LiteDB plugin not yet wired

The LiteDB document store is implemented but NOT integrated into runtime yet:

- Not added to `SimWorld.sln`
- Not selected via config in `SimWorld.Api`

### C) AssemblyName changes

Contract `AssemblyName` changes were necessary to avoid NuGet restore ambiguity. This may affect:

- Any code or tooling that assumes assembly output names match project names.

## Next steps (recommended order)

### 1) Add LiteDB doc store project to solution

Add:

- `project/plugins/SimWorld.Storage.Documents.LiteDB/SimWorld.Storage.Documents.LiteDB.csproj`
  into `project/SimWorld.sln`.

### 2) Add provider selection wiring for `IDocumentStore`

In `hosts/SimWorld.Api/Program.cs` (mirroring existing `IEventStore` wiring pattern):

- Introduce config key (recommended): `SimWorld:DocumentStoreProvider`
- Options:
  - `inmemory` (if/when implemented)
  - `litedb` -> `services.AddLiteDbDocumentStore(...)`
  - `arangodb` -> (not currently exposed via `IDocumentStore`, so may require wrapper)

### 3) Add LiteDB projection context (IProjectionContext)

`LiveProjectionService` requires a `Func<string, CanonicalTick, IProjectionContext>`.
We will need a LiteDB implementation similar to `ArangoProjectionContext`.

### 4) Implement LiteDB `IEventStore`

Create `plugins/SimWorld.Storage.Events.LiteDB`.
Mirror semantics of `InMemoryEventStore` + Arango event store.

### 5) Implement LMDB `IGraphStore`

Create `plugins/SimWorld.Storage.Graphs.Lmdb`.
Design as eventual-consistency projection (edges updated from events/documents).

## Commands

Working directory: `project/`

- Build:
  - `dotnet build SimWorld.sln -c Release`
- Test:
  - `dotnet test SimWorld.sln -c Release --no-build`
