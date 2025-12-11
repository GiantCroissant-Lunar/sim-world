# Climate & World-Creation Wiring Changes (Host + Contracts)

**Date:** 2025-12-11
**Scope:** SimWorld climate services, world-creation pipeline, and Avalonia host wiring

This document records the structural changes made to wire climate services via PluginArchi, fix ECS interface ambiguities, and integrate the world-creation pipeline into the Avalonia host (both ArangoDB and InMemory modes).

---

## 1. Hydrology ECS interface disambiguation

**Goal:** Ensure the Hydrology ECS system and DI registrations consistently use the hydrology-domain abstraction, avoiding ambiguity with types in `SimWorld.Abstractions`.

**Changes**

- **File:** `plugins/SimWorld.Hydrology/Ecs/Systems/HydrologySystem.cs`

  - Before: `public class HydrologySystem : IHydrologySystem`
  - After:
    - `public class HydrologySystem : SimWorld.Hydrology.Abstractions.IHydrologySystem`
  - Rationale: Both `SimWorld.Abstractions` and `SimWorld.Hydrology.Abstractions` define `IHydrologySystem`. The ECS system is conceptually owned by the hydrology domain, so it now explicitly implements the hydrology-domain interface.

- **File:** `plugins/SimWorld.Hydrology/Ecs/HydrologyEcsServiceCollectionExtensions.cs`
  - Before:
    - `services.AddSingleton<IHydrologySystem, HydrologySystem>();`
  - After:
    - `services.AddSingleton<SimWorld.Hydrology.Abstractions.IHydrologySystem, HydrologySystem>();`
  - Rationale: Align DI registration with the implementation type and avoid ambiguous interface resolution.

**Impact**

- Hydrology ECS and DI wiring now consistently reference `SimWorld.Hydrology.Abstractions.IHydrologySystem`.
- Reduces ambiguity when consuming hydrology systems from other layers.

---

## 2. PluginArchi project reference fixes (Contracts)

**Goal:** Ensure all contracts projects that rely on PluginArchi use the correct relative path to the sibling `plugin-archi` repository.

**Affected projects**

All of the following previously referenced:

```xml
<ProjectReference Include="..\..\..\plugin-archi\src\PluginArchi.Contracts\PluginArchi.Contracts.csproj" />
```

and were updated to:

```xml
<ProjectReference Include="..\..\..\..\plugin-archi\src\PluginArchi.Contracts\PluginArchi.Contracts.csproj" />
```

**Files updated**

- `contracts/SimWorld.Hydrology/SimWorld.Hydrology.Contracts.csproj`
- `contracts/SimWorld.Culture/SimWorld.Culture.Contracts.csproj`
- `contracts/SimWorld.Geology/SimWorld.Geology.Contracts.csproj`
- `contracts/SimWorld.Language/SimWorld.Language.Contracts.csproj`
- `contracts/SimWorld.WorldCreation/SimWorld.WorldCreation.csproj`
- `contracts/SimWorld.Climate/SimWorld.Climate.csproj`

**Impact**

- All contracts projects can now resolve `PluginArchi.Contracts` correctly from the sibling `plugin-archi` repo.
- Unblocks climate/world-creation proxy generator usage and DI extensions that depend on PluginArchi.

---

## 3. Climate service proxy & PluginArchi integration

**Goal:** Replace stubbed `NotSupportedException` behavior in the climate service proxy with a real delegation to implementations resolved from PluginArchi's `IRegistry`.

### 3.1 Proxy service definition

- **File:** `contracts/SimWorld.Climate/Services/ProxyService.cs`

  ```csharp
  using PluginArchi.Contracts;
  using PluginArchi.Contracts.Attributes;

  namespace SimWorld.Climate.Services;

  [RealizeService(typeof(IService))]
  public partial class ProxyService
  {
      private readonly IRegistry _registry;

      public ProxyService(IRegistry registry)
      {
          _registry = registry ?? throw new ArgumentNullException(nameof(registry));
      }
  }
  ```

- Attributes:
  - `[RealizeService(typeof(IService))]` marks this as a proxy for `SimWorld.Climate.Services.IService`.
  - The source generator in `plugin-archi` requires a private `IRegistry _registry` field, which is present.

### 3.2 Proxy implementation (runtime delegation)

- **File:** `contracts/SimWorld.Climate/Services/ProxyService.Implementation.cs`

  - Before: Each method threw `NotSupportedException`.
  - After: Methods forward to an inner `IService` resolved from `IRegistry`:

  ```csharp
  namespace SimWorld.Climate.Services;

  public partial class ProxyService : IService
  {
      private IService Inner => _registry.Get<IService>();

      public Task<SimWorld.Abstractions.Ecs.ClimateData?> GetClimateForRegionAsync(
          string regionId,
          long tick,
          CancellationToken ct = default)
      {
          return Inner.GetClimateForRegionAsync(regionId, tick, ct);
      }

      public Task<IReadOnlyList<string>> GetRegionsInDroughtAsync(
          long tick,
          CancellationToken ct = default)
      {
          return Inner.GetRegionsInDroughtAsync(tick, ct);
      }

      public Task<IReadOnlyList<string>> GetRegionsWithExtremeTempsAsync(
          long tick,
          double? minTemp,
          double? maxTemp,
          CancellationToken ct = default)
      {
          return Inner.GetRegionsWithExtremeTempsAsync(tick, minTemp, maxTemp, ct);
      }
  }
  ```

- Resolution strategy:
  - Uses `IRegistry.Get<IService>()` (PluginArchi default selection) to obtain a concrete climate service implementation at runtime.

### 3.3 DI extension for the climate proxy

- **File:** `contracts/SimWorld.Climate/Services/ServiceCollectionExtensions.cs`

  ```csharp
  using Microsoft.Extensions.DependencyInjection;
  using PluginArchi.Contracts;

  namespace SimWorld.Climate.Services.Extensions;

  public static class ServiceCollectionExtensions
  {
      public static IServiceCollection AddServicesServiceProxy(
          this IServiceCollection services,
          SelectionMode mode = SelectionMode.HighestPriority)
      {
          if (services is null) throw new ArgumentNullException(nameof(services));

          services.AddSingleton<SimWorld.Climate.Services.IService>(sp =>
          {
              var registry = sp.GetRequiredService<IRegistry>();
              return new SimWorld.Climate.Services.ProxyService(registry);
          });

          return services;
      }
  }
  ```

**Impact**

- Callers that resolve `SimWorld.Climate.Services.IService` now receive a `ProxyService` instance which, in turn, delegates to whatever concrete `IService` PluginArchi's `IRegistry` returns.
- No more `NotSupportedException` stubs in the climate proxy path.

**Runtime requirement**

- At least one concrete `IService` implementation must be registered in the PluginArchi registry for climate features to function. Otherwise, `_registry.Get<IService>()` will fail at runtime.

---

## 4. Avalonia host: climate & world-creation DI wiring

**Goal:** Wire both climate proxies and the world-creation pipeline into the Avalonia host for:

- ArangoDB-backed worlds.
- InMemory worlds (with world creation available in the host UI).

### 4.1 Namespaces and project references

**File:** `hosts/SimWorld.Window.Avalonia/App.axaml.cs`

Added `using` directives:

- `using SimWorld.Climate.Services.Extensions;`
- `using SimWorld.Geology.Ecs;`
- `using SimWorld.Core.Services;`
- `using SimWorld.Core.Services.WorldCreation;`
- `using SimWorld.Core.Services.RegionSplitters;`
- `using SimWorld.Abstractions.Space;`
- `using SimWorld.WorldCreation;`

**File:** `hosts/SimWorld.Window.Avalonia/SimWorld.Window.Avalonia.csproj`

- Added plugin project reference so the host can see `SimWorld.Geology.Ecs` extensions:

  ```xml
  <ProjectReference Include="..\..\plugins\SimWorld.Geology\SimWorld.Geology.csproj" />
  ```

### 4.2 Plugin system + climate proxy registration

In `App.axaml.cs`:

```csharp
var pluginHost = PluginEnvironment.PluginHost;
if (pluginHost is not null)
{
    services.AddPluginSystem(pluginHost.Registry);
    services.AddServicesServiceProxy();
}
```

- `AddPluginSystem(pluginHost.Registry)` registers `IRegistry` into DI.
- `AddServicesServiceProxy()` wires the climate proxy described above.

### 4.3 ArangoDB provider: world-creation pipeline

In the provider switch for `WorldStateReader:Provider`:

- **Branch:** `"arangodb"`

  ```csharp
  case "arangodb":
      // RFC-014 Phase 2: Connect to ArangoDB for production data
      services.AddArangoWorldStateReader(_configuration!);

      // Wire real world-creation pipeline for Arango-backed worlds
      services.AddGeologyServices();
      services.AddPrimordialNamingServices();
      services.AddWorldCreationPipeline();
      break;
  ```

- `AddGeologyServices()` comes from `SimWorld.Geology.Ecs.GeologyServiceCollectionExtensions`.
- `AddPrimordialNamingServices()` and `AddWorldCreationPipeline()` come from `SimWorld.Core.Services.*`.

### 4.4 InMemory provider: world-creation pipeline

- **Branch:** `"inmemory"` / default

  ```csharp
  case "inmemory":
  default:
      // RFC-014 Phase 1: In-memory projected world state reader with sample data
      services.AddInMemoryProjectedWorldStateReader(seedSampleData: false);

      // Wire world-creation pipeline for in-memory mode
      services.AddSingleton<IHierarchicalVoronoiSubdivider, SpadeVoronoiSubdivider>();
      services.AddGeologyServices();
      services.AddPrimordialNamingServices();
      services.AddWorldCreationPipeline();
      break;
  ```

Key points:

- `seedSampleData` switched from `true` to `false`.
- World creation pipeline is now wired even for InMemory mode, using a `SpadeVoronoiSubdivider` as the `IHierarchicalVoronoiSubdivider` implementation.

---

## 5. World creation callbacks and MainWindow wiring

**Goal:** Integrate the world-creation pipeline with the world map view, so newly created worlds can be loaded into the UI without relying on the old data seeder.

### 5.1 Removal of legacy seeding path

In `App.axaml.cs`, previously there was logic to seed sample data for InMemory mode:

```csharp
// Seed sample data on startup (only for InMemory provider)
if (provider.Equals("InMemory", StringComparison.OrdinalIgnoreCase))
{
    var seeder = _serviceProvider.GetService<IDataSeeder>();
    if (seeder is not null)
    {
        Task.Run(async () => await seeder.SeedAsync()).GetAwaiter().GetResult();
    }
}
```

This block has been removed, in favor of explicit world creation triggered via UI and the world-creation pipeline.

### 5.2 ViewModel and pipeline injection

In `OnFrameworkInitializationCompleted`:

- ViewModels resolved:

  ```csharp
  var vm = _serviceProvider.GetRequiredService<MainWindowViewModel>();
  var worldMapVm = _serviceProvider.GetRequiredService<WorldMapViewModel>();
  ```

- Optional world-creation pipeline resolved:

  ```csharp
  var worldCreationPipeline = _serviceProvider.GetService<IWorldCreationPipeline>();
  ```

### 5.3 World-created callback

Defined in `App.axaml.cs`:

```csharp
Action<string> onWorldCreated = worldId =>
{
    global::Avalonia.Threading.Dispatcher.UIThread.Post(async () =>
    {
        await worldMapVm.LoadWorldAsync(worldId);
    });
};
```

- `worldId` is the identifier of the newly created world.
- The callback schedules an async reload of the world map using `WorldMapViewModel.LoadWorldAsync` on the UI thread.

### 5.4 Main window injection

`MainWindow.InjectServices` signature was extended (in MainWindow code) to accept the world-creation pipeline and callback:

```csharp
mainWindow.InjectServices(
    themeService,
    shortcutService,
    settingsService,
    worldCreationPipeline,
    onWorldCreated);
```

- `worldCreationPipeline` is allowed to be `null` if dependencies are missing; the MainWindow can gate world-creation UI features accordingly.

**Impact**

- World creation is now an explicit, pipeline-driven flow.
- The world map UI can refresh itself when a new world is created, without relying on startup seeding.

---

## 6. Post-change verification

After the above changes:

- From `project/`:
  - `dotnet build -v:minimal`
    - **Status:** Succeeds (warnings only from analyzers / complexity rules).
  - `dotnet test`
    - **Status:** Succeeds.
    - All existing tests (unit + integration) pass.

This satisfies the SimWorld .NET verification rule: build and tests must pass after any .NET code changes.

---

## 7. Open questions / follow-ups

- **Climate service implementations:**
  - Ensure at least one concrete `SimWorld.Climate.Services.IService` implementation is registered with the PluginArchi registry, so `ProxyService` has something to delegate to.
- **Selection strategies:**
  - If multiple climate services are registered, consider decorating `ProxyService` with a `SelectionStrategyAttribute` to control how `IRegistry` selects implementations (e.g., `HighestPriority`, `One`, `All`).
- **Analyzer warnings:**
  - Several CA10xx / CA15xx warnings in Avalonia views and ViewModels remain; they do not currently block builds but may be worth addressing in a separate hardening pass.
