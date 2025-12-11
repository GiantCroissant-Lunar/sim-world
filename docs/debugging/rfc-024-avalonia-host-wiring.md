# RFC-024 Implementation Status & Avalonia Host Fix

**Date:** 2025-12-11
**Author:** Agent (GitHub Copilot)
**Status:** Partial Implementation

## Executive Summary

RFC-024 (World Creation Pipeline Refactor) is **fully implemented at the core level** with all 7 smoke tests passing. The Avalonia host had a **startup hang issue** that has been fixed. However, **wiring the pipeline to the Avalonia host** requires additional stub implementations for the full dependency chain.

---

## RFC-024 Progress

### ✅ Completed Phases

| Phase   | Component                            | Status  | Tests                                               |
| ------- | ------------------------------------ | ------- | --------------------------------------------------- |
| Phase 0 | Contracts (`SimWorld.WorldCreation`) | ✅ Done | -                                                   |
| Phase 1 | `GenesisEmitter`                     | ✅ Done | `Genesis_Emits_WorldId_And_Event`                   |
| Phase 2 | `SpatialBootstrapper`                | ✅ Done | `Spatial_Bootstrap_Completes_With_Subdivider_Stub`  |
| Phase 3 | `PhysicalBootstrapper`               | ✅ Done | `Physical_Procedural_TerrainSourceSet_Emitted`      |
| Phase 4 | `PrimordialBootstrapper`             | ✅ Done | `Primordial_Bootstrap_Creates_Lexemes_And_Event`    |
| Phase 5 | `SpeciesSeeder`                      | ✅ Done | `Species_Seed_Creates_Species_And_SpeciationEvents` |
| Phase 6 | `CultureSeeder`                      | ✅ Done | `Culture_Seed_Creates_Cultures_And_Settlements`     |
| Phase 7 | `WorldValidator`                     | ✅ Done | -                                                   |
| Phase 8 | `WorldCreationPipeline`              | ✅ Done | `CreateWorldAsync_Should_ExecuteAllStages`          |

### Test Results

```
All 7 WorldCreation tests pass:
- Genesis_Emits_WorldId_And_Event [413 ms]
- Spatial_Bootstrap_Completes_With_Subdivider_Stub [381 ms]
- Physical_Procedural_TerrainSourceSet_Emitted [393 ms]
- Primordial_Bootstrap_Creates_Lexemes_And_Event [398 ms]
- Species_Seed_Creates_Species_And_SpeciationEvents [397 ms]
- Culture_Seed_Creates_Cultures_And_Settlements [471 ms]
- CreateWorldAsync_Should_ExecuteAllStages [429 ms]
```

---

## Avalonia Host Startup Issue

### Problem

The Avalonia window application (`SimWorld.Window.Avalonia`) would hang at startup without showing a window. The process would run but `MainWindowTitle` was empty.

### Root Cause

**Async/sync deadlock** in `OnFrameworkInitializationCompleted()` method.

The problematic code:

```csharp
// PROBLEM: Direct .GetAwaiter().GetResult() on UI thread
settingsService.LoadAsync().GetAwaiter().GetResult();
seeder?.SeedAsync().GetAwaiter().GetResult();
```

When calling `.GetAwaiter().GetResult()` on async methods that internally use `ConfigureAwait(false)`, a deadlock can occur because:

1. The UI thread blocks waiting for the task
2. The continuation tries to run but is blocked by the UI thread

Additionally, `WorldMapViewModel.LoadInitialWorldAsync()` modified an `ObservableCollection` after `ConfigureAwait(false)`, which can cause cross-thread issues.

### Fix Applied

**File: `App.axaml.cs`**

```csharp
// BEFORE (deadlock risk)
settingsService.LoadAsync().GetAwaiter().GetResult();
seeder?.SeedAsync().GetAwaiter().GetResult();

// AFTER (safe)
Task.Run(async () => await settingsService.LoadAsync()).GetAwaiter().GetResult();
Task.Run(async () => await seeder.SeedAsync()).GetAwaiter().GetResult();
```

**File: `WorldMapViewModel.cs`**

```csharp
// BEFORE (cross-thread issue)
var regions = await _worldReader.GetRegionsAsync(worldId, tick, cancellationToken)
    .ConfigureAwait(false);
Regions.Clear();  // ❌ May run on background thread
foreach (var region in regions)
    Regions.Add(region);

// AFTER (thread-safe)
var regions = await _worldReader.GetRegionsAsync(worldId, tick, cancellationToken)
    .ConfigureAwait(false);
await Dispatcher.UIThread.InvokeAsync(() =>  // ✅ Always on UI thread
{
    Regions.Clear();
    foreach (var region in regions)
        Regions.Add(region);
});
```

### Verification

After the fix:

```
Process ID: 52788
ProcessName: SimWorld.Window.Avalonia
MainWindowTitle: SimWorld Host - Dev Inspector  ✅
Responding: True
```

---

## Wiring Pipeline to Avalonia Host - Blocked

### Current State

The pipeline is **not yet wired** to the Avalonia host. The following TODO remains in `App.axaml.cs`:

```csharp
// TODO: RFC-024 world creation pipeline wiring requires stub implementations
// for the full dependency chain. Add back when stubs are complete:
// services.AddWorldCreationStubs();
// services.AddWorldCreationPipeline();
```

### Required Dependencies

The `WorldCreationPipeline` and its stage services require these interfaces to be implemented:

| Interface                        | Required By                            | Methods to Implement                                                                                                                                               |
| -------------------------------- | -------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| `IHeightfieldService`            | PhysicalBootstrapper                   | `CreateEmpty`, `ApplyPerlinNoise`, `FillRegion`, `ComputeChecksum`, `ExistsAsync`                                                                                  |
| `ITerrainKeyframeService`        | PhysicalBootstrapper                   | `RegisterKeyframeAsync`, `GetKeyframeAsync`, `GetKeyframesAsync`, `GetActiveInterval`, `GetAnchoringConfig`, `GetTimeline`, `GetCrossedKeyframes`                  |
| `IHierarchicalVoronoiSubdivider` | SpatialBootstrapper                    | `Subdivide`                                                                                                                                                        |
| `IPrimordialNameGenerator`       | SpeciesSeeder                          | `GenerateTrueName`, `GenerateTerrainName`, `GenerateSpeciesName`, `GenerateLexeme`                                                                                 |
| `IPrimordialLexemeRepository`    | PrimordialBootstrapper, WorldValidator | `CreateManyAsync`, `CountAsync`, `GetOrphanedCompoundsAsync`                                                                                                       |
| `ISpeciesRepository`             | SpeciesSeeder                          | `CreateAsync`, `GetAsync`, `GetByWorldAsync`, `GetByIntelligenceAsync`, `GetByHabitatAsync`                                                                        |
| `ICultureRepository`             | CultureSeeder                          | `CreateAsync`, `GetAsync`, `GetByRegionAsync`, `GetByLanguageAsync`, `GetAncestryAsync`, `UpdateAsync`, `GetAllAsync`                                              |
| `ISettlementRepository`          | CultureSeeder                          | `CreateAsync`, `GetAsync`, `GetByRegionAsync`, `GetByCultureAsync`, `GetByStateAsync`, `GetCapitalsAsync`, `GetByMinPopulationAsync`, `UpdateAsync`, `GetAllAsync` |
| `ILanguageRepository`            | CultureSeeder                          | `CreateAsync`, `GetAsync`, `GetByFamilyAsync`, `UpdateAsync`                                                                                                       |
| `IPrimordialFieldNamingService`  | PrimordialWorldNamingService           | `ComposeCanonicalPrimordialNameAsync`                                                                                                                              |
| `PrimordialWorldNamingService`   | WorldGenerationService                 | (concrete class)                                                                                                                                                   |
| `WorldGenerationService`         | SpeciesSeeder                          | (concrete class)                                                                                                                                                   |

### Next Steps

1. Create `WorldCreationStubs.cs` with complete stub implementations
2. Register stubs via `services.AddWorldCreationStubs()`
3. Register pipeline via `services.AddWorldCreationPipeline()`
4. Add UI elements to trigger world creation

---

## Files Modified

| File                                          | Change                                                             |
| --------------------------------------------- | ------------------------------------------------------------------ |
| `App.axaml.cs`                                | Fixed async deadlock, added TODO for pipeline wiring               |
| `WorldMapViewModel.cs`                        | Fixed ObservableCollection threading                               |
| `SimWorld.Core.csproj`                        | Added `WorldCreationServiceCollectionExtensions.cs` to compilation |
| `SimWorld.Window.Avalonia.csproj`             | Added references to `SimWorld.WorldCreation` and `SimWorld.Core`   |
| `WorldCreationServiceCollectionExtensions.cs` | Added `WorldGenerationService` registration                        |

---

## Test Coverage

**All 855 tests pass:**

- SimWorld.Climate.Tests: 3 tests
- SimWorld.Tests.Oracle: 13 tests
- SimWorld.Tests.Unit: 772 tests (includes 7 WorldCreation tests)
- SimWorld.Tests.Integration: 67 tests

---

## References

- **RFC-024**: World Creation Pipeline Refactor (`docs/rfcs/024-world-creation-pipeline-refactor.md`)
- **RFC-020**: World Creation Pipeline (original spec)
- **RFC-022**: WorldCreation Contracts slice

---

## Appendix: Debugging Async Deadlocks

### Pattern to Avoid

```csharp
// ❌ DANGEROUS on UI thread
await SomeAsyncMethod().GetAwaiter().GetResult();
```

### Safe Patterns

```csharp
// ✅ Option 1: Task.Run wrapper
Task.Run(async () => await SomeAsyncMethod()).GetAwaiter().GetResult();

// ✅ Option 2: Full async (preferred when possible)
await SomeAsyncMethod();

// ✅ Option 3: ConfigureAwait throughout
await SomeAsyncMethod().ConfigureAwait(false);
// But then dispatch back to UI thread for UI operations
await Dispatcher.UIThread.InvokeAsync(() => { /* UI work */ });
```

### Detecting the Issue

- Process runs but `MainWindowTitle` is empty
- No exceptions thrown
- Process responds to kill but never shows UI
- Works in Release mode but hangs in Debug (or vice versa) - timing-dependent
