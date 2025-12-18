# Domain Extraction Handover - Phase 1 & 2

**Date:** 2025-12-17
**Status:** Phase 1 Complete ✅ | Phase 2 Complete ✅

## Session Overview

Executing the domain extraction plan from SimWorld.Abstractions to create domain-specific contract projects following RFC-022's architecture pattern.

---

## ✅ Phase 1: SimWorld.Spatial - COMPLETED

### What Was Done

**1. Created SimWorld.Spatial Project**

- Location: `project/contracts/SimWorld.Spatial/`
- Structure: `Abstractions/`, `Events/`, `Services/`
- Assembly Name: `SimWorld.Spatial.Contracts`
- Dependencies: Only `SimWorld.Time.Primitives` (clean, no circular deps)

**2. Moved ~30 Spatial Files**

**Moved to SimWorld.Spatial:**

- Core Types: `Region.cs`, `RegionBoundary.cs`, `RegionId`, `RegionType`, `Point2`
- Canonical Units: `CanonicalLength.cs`, `CanonicalArea.cs`, `CanonicalExtent.cs`, `CanonicalScale.cs`
- Services: `ISpatialRegionService.cs`, `IRegionRepository.cs`, `IRegionFactory.cs`, `IRegionSplitter.cs`, `IRegionMerger.cs`
- Utilities: `RegionPolygonValidator.cs`, `RegionGeoJsonConverter.cs`, `RegionCompositor.cs`, `VertexStitcher.cs`
- Events: `Rfc008EventTypes.cs` (RegionFormed, RegionSplit, RegionMerge, etc.)
- Defaults: `EarthDefaults.cs`, `WorldScalePresets.cs`

**Kept in SimWorld.Abstractions/Space/ (for Phase 3):**

- `KoppenThresholds.cs` - Climate thresholds (will move to SimWorld.Climate)
- `TectonicsConstants.cs` - Geology constants (will move to SimWorld.Geology)
- `CanonicalTimeConversions.cs` - Temporal conversions (depends on SimulationPhase)

**3. Updated All References**

- Changed: `using SimWorld.Abstractions.Space;` → `using SimWorld.Spatial.Abstractions;`
- Updated projects (added SimWorld.Spatial reference):
  - SimWorld.Abstractions
  - SimWorld.Geology
  - SimWorld.Host.Abstractions
  - SimWorld.Events
  - SimWorld.WorldCreation
  - SimWorld.Core (plugin)
  - SimWorld.Tests.Unit

**4. Namespace Updates**

- All copied files: `namespace SimWorld.Abstractions.Space;` → `namespace SimWorld.Spatial.Abstractions;`
- Events: `namespace SimWorld.Abstractions.Events;` → `namespace SimWorld.Spatial.Events;`
- Specifications moved to Abstractions (not Spatial due to storage dependencies)

### Build & Test Results

- ✅ **Build:** `0 errors`, warnings only
- ✅ **Tests:** `864 tests passed, 0 failed`
  - SimWorld.Tests.Unit: 780 passed
  - SimWorld.Tests.Integration: 67 passed
  - SimWorld.Tests.Oracle: 13 passed
  - SimWorld.Climate.Tests: 3 passed
  - SimWorld.Ecs.Tests: 1 passed

### Key Architecture Decisions

**Circular Dependency Avoidance:**

```
SimWorld.Time.Primitives
  ↓
SimWorld.Spatial (pure spatial types, no storage deps)
  ↓
SimWorld.Abstractions (storage abstractions: ISpecification, IQueryCompiler)
  ↓
Domain Contracts (Geology, Climate, etc.)
```

**Why This Works:**

- `RegionSpecifications.cs` stayed in `SimWorld.Abstractions` because it depends on `ISpecification<T>` from storage abstractions
- SimWorld.Spatial has NO dependency on SimWorld.Abstractions
- Pure spatial primitives are now isolated and reusable

---

## ✅ Phase 2: SimWorld.Language.Primordial - COMPLETED

### What Was Done

**1. Created SimWorld.Language.Primordial Project** ✅

- Location: `project/contracts/SimWorld.Language.Primordial/`
- Structure: `Abstractions/`, `Services/`
- Assembly Name: `SimWorld.Language.Primordial.Contracts`
- Dependencies: `SimWorld.Spatial` (for CanonicalLength, Point2 used in primordial naming)

**2. Copied 5 Primordial Files** ✅

- `PrimordialPhonology.cs` - Pre-cultural phoneme system
- `PrimordialLexeme.cs` - Root vocabulary (350+ semantic fields)
- `IPrimordialLexemeRepository.cs` - Primordial lexeme storage
- `IPrimordialNameGenerator.cs` - Generate primordial place names
- `IPrimordialTrueNameService.cs` - Generate "true names" for world features

**3. Namespace Updates** ✅

- Changed: `namespace SimWorld.Abstractions.Primordial;` → `namespace SimWorld.Language.Primordial;`
- Updated using statements in copied files

**4. Reference Updates** ✅

- ✅ Updated all code to use `SimWorld.Language.Primordial`
- ✅ Removed legacy `project/contracts/SimWorld.Abstractions/Primordial/` files

### Build & Test Results

- ✅ **Build:** `dotnet build SimWorld.sln` (0 errors)
- ✅ **Tests:** `dotnet test --no-build` (0 failed)

---

## 📝 Commands for Next Session

### Start Phase 4 (System Interfaces)

```bash
cd D:\lunar-snake\personal-work\plate-projects\sim-world\project
rg -n "interface I(Climate|Language|Species)System\\b" -S --glob "*.cs" .
dotnet build SimWorld.sln
dotnet test --no-build
```

---

## 🎯 Phase 3-5 Plan (In Progress)

### Phase 3: Move Domain-Specific Constants

- ✅ Move `KoppenThresholds.cs` from `SimWorld.Abstractions.Space/` → `SimWorld.Climate/Abstractions/`
- ✅ Move `TectonicsConstants.cs` from `SimWorld.Abstractions.Space/` → `SimWorld.Geology/Abstractions/`
- ✅ Update all references

### Phase 4: System Interface Evaluation

- Evaluate `IClimateSystem`, `ILanguageSystem`, `ISpeciesSystem`
- Decision: Keep in Abstractions OR move to respective domains?
- If moved: Update DI registrations in hosts

### Phase 5: Documentation

- Update RFC-022 with extraction decisions
- Create migration guide for plugin developers
- Update `.agent/rules/` with new project structure

---

## 🔍 Verification Checklist

Before considering Phase 2 complete:

- [x] All files updated: `rg "SimWorld\\.Abstractions\\.Primordial"` returns nothing
- [x] Build succeeds: `dotnet build SimWorld.sln` → `0 errors`
- [x] Tests pass: `dotnet test --no-build` → `0 failed`
- [x] Original files deleted: `SimWorld.Abstractions/Primordial/` removed
- [ ] Git status clean: No unexpected file changes

---

## 📂 File Locations

**New Projects:**

- `project/contracts/SimWorld.Spatial/` ✅ COMPLETE
- `project/contracts/SimWorld.Language.Primordial/` ✅ COMPLETE

**Modified Projects:**

- `project/contracts/SimWorld.Abstractions/` - Space/ folder partially emptied
- `project/plugins/SimWorld.Core/` - Added Primordial reference
- `project/contracts/SimWorld.Text/` - Added Primordial reference

**Files to Delete (After Phase 3):**

- `project/contracts/SimWorld.Abstractions/Space/KoppenThresholds.cs` (moved)
- `project/contracts/SimWorld.Abstractions/Space/TectonicsConstants.cs` (moved)

---

## 🐛 Known Gotchas

1. **Circular Dependencies:** Do NOT make SimWorld.Spatial depend on SimWorld.Abstractions
2. **RegionSpecifications:** Stays in Abstractions (needs ISpecification<T>)
3. **CanonicalTimeConversions:** Stays in Abstractions root (needs SimulationPhase enum)
4. **Build Timeouts:** Build incrementally, not full solution at once
5. **Sed Timeouts:** Don't use global recursive sed, target specific files/directories

---

## 📊 Progress Summary

| Phase                                 | Status         | Files Moved | Build       | Tests         | Cleanup     |
| ------------------------------------- | -------------- | ----------- | ----------- | ------------- | ----------- |
| Phase 1: SimWorld.Spatial             | ✅ DONE        | 30 files    | ✅ 0 errors | ✅ 864 passed | ✅ Complete |
| Phase 2: SimWorld.Language.Primordial | ✅ DONE        | 5 files     | ✅ 0 errors | ✅ Pass       | ✅ Complete |
| Phase 3: Constants Migration          | ✅ DONE        | 2 files     | ✅ 0 errors | ✅ Pass       | ✅ Complete |
| Phase 4: System Interfaces            | ⏸️ NOT STARTED | -           | -           | -             | -           |
| Phase 5: Documentation                | ⏸️ NOT STARTED | -           | -           | -             | -           |

---

## 🚀 Quick Start for Next Session

```bash
# Navigate to project
cd D:\lunar-snake\personal-work\plate-projects\sim-world\project

# Verify current state
dotnet build SimWorld.sln
dotnet test --no-build
```

---

**Last Updated:** 2025-12-17
**Agent Session:** Completed Phase 2 & 3
**Next Session Goal:** Start Phase 4 (system interfaces)
