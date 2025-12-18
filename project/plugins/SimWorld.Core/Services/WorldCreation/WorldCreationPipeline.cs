using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.WorldCreation;
using SimWorld.Spatial.Abstractions;

namespace SimWorld.Core.Services.WorldCreation;

/// <summary>
/// Main implementation of the World Creation Pipeline.
/// Orchestrates all stages from genesis to validation.
/// </summary>
public class WorldCreationPipeline : IWorldCreationPipeline
{
    private readonly GenesisEmitter _genesisEmitter;
    private readonly SpatialBootstrapper _spatialBootstrapper;
    private readonly PhysicalBootstrapper _physicalBootstrapper;
    private readonly PrimordialBootstrapper _primordialBootstrapper;
    private readonly SpeciesSeeder _speciesSeeder;
    private readonly CultureSeeder _cultureSeeder;
    private readonly WorldValidator _worldValidator;
    private readonly IRegionRepository _regionRepository;

    public WorldCreationPipeline(
        GenesisEmitter genesisEmitter,
        SpatialBootstrapper spatialBootstrapper,
        PhysicalBootstrapper physicalBootstrapper,
        PrimordialBootstrapper primordialBootstrapper,
        SpeciesSeeder speciesSeeder,
        CultureSeeder cultureSeeder,
        WorldValidator worldValidator,
        IRegionRepository regionRepository)
    {
        _genesisEmitter = genesisEmitter;
        _spatialBootstrapper = spatialBootstrapper;
        _physicalBootstrapper = physicalBootstrapper;
        _primordialBootstrapper = primordialBootstrapper;
        _speciesSeeder = speciesSeeder;
        _cultureSeeder = cultureSeeder;
        _worldValidator = worldValidator;
        _regionRepository = regionRepository;
    }

    public async Task<WorldCreationResult> CreateWorldAsync(
        WorldCreationConfig config,
        CancellationToken ct = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var stageResults = new Dictionary<WorldCreationStage, StageResult>();
        var warnings = new List<string>();
        var errors = new List<string>();

        try
        {
            string? worldId = null;

            // Stage 1: Genesis
            var genesisStage = await ExecuteStageAsync(
                WorldCreationStage.Genesis,
                async () =>
                {
                    worldId = await _genesisEmitter.EmitGenesisAsync(config, ct);
                    System.Diagnostics.Debug.WriteLine($"Genesis emitter returned worldId: {worldId}");
                    return 1; // Genesis emits a single event
                },
                true, // Required stage
                ct);

            stageResults.Add(WorldCreationStage.Genesis, genesisStage);
            System.Diagnostics.Debug.WriteLine($"After Genesis stage: worldId={worldId}, stage.Success={genesisStage.Success}");

            if (string.IsNullOrEmpty(worldId))
            {
                errors.Add($"Genesis stage did not produce a valid world id. Stage success: {genesisStage.Success}, Errors: {string.Join("; ", genesisStage.Errors)}");

                return new WorldCreationResult
                {
                    WorldId = "failed",
                    Success = false,
                    GenesisEventCount = 0,
                    TotalEventCount = 0,
                    Duration = stopwatch.Elapsed,
                    Warnings = warnings,
                    Errors = errors,
                    StageResults = stageResults
                };
            }

            // Stage 2: Spatial Bootstrap
            var spatialStage = await ExecuteStageAsync(
                WorldCreationStage.SpatialBootstrap,
                async () =>
                {
                    var result = await _spatialBootstrapper.BootstrapAsync(worldId!, config, ct);
                    return result.RegionCount + result.EdgeCount;
                },
                true, // Required stage
                ct);

            stageResults.Add(WorldCreationStage.SpatialBootstrap, spatialStage);

            // Stage 3: Physical Bootstrap
            var regions = await _regionRepository.GetByWorldIdAsync(worldId!, ct);
            var physicalStage = await ExecuteStageAsync(
                WorldCreationStage.PhysicalBootstrap,
                async () =>
                {
                    var result = await _physicalBootstrapper.BootstrapAsync(worldId!, config, regions, ct);
                    return 1; // TerrainSourceSet event
                },
                true, // Required stage
                ct);

            stageResults.Add(WorldCreationStage.PhysicalBootstrap, physicalStage);

            // Stage 4: Primordial Bootstrap
            var primordialStage = await ExecuteStageAsync(
                WorldCreationStage.PrimordialBootstrap,
                async () =>
                {
                    var result = await _primordialBootstrapper.BootstrapAsync(worldId!, config, ct);
                    return 1; // PrimordialVocabularyCreated event
                },
                true, // Required stage
                ct);

            stageResults.Add(WorldCreationStage.PrimordialBootstrap, primordialStage);

            // Stage 5: Species Seeding (Optional)
            var speciesStage = await ExecuteStageAsync(
                WorldCreationStage.SpeciesSeeds,
                async () =>
                {
                    var result = await _speciesSeeder.SeedInitialSpeciesAsync(worldId!, config, ct);
                    return result.SpeciesCount * 2; // Speciation events
                },
                false, // Optional stage
                ct);

            stageResults.Add(WorldCreationStage.SpeciesSeeds, speciesStage);

            // Stage 6: Culture Seeding (Optional)
            var cultureStage = await ExecuteStageAsync(
                WorldCreationStage.CultureSeeds,
                async () =>
                {
                    var result = await _cultureSeeder.SeedInitialCulturesAsync(worldId!, config, ct);
                    return result.CultureCount * 2; // CultureFounded + SettlementFounded events
                },
                false, // Optional stage
                ct);

            stageResults.Add(WorldCreationStage.CultureSeeds, cultureStage);

            // Stage 7: Validation
            var validationStage = await ExecuteStageAsync(
                WorldCreationStage.Validation,
                async () =>
                {
                    var result = await _worldValidator.ValidateAsync(worldId!, ct);
                    if (!result.IsReady)
                    {
                        errors.AddRange(result.Errors);
                        warnings.AddRange(result.Warnings);
                    }
                    return result.IsReady ? 1 : 0; // WorldReady event if valid
                },
                true, // Required stage
                ct);

            stageResults.Add(WorldCreationStage.Validation, validationStage);

            // Calculate total events
            var totalEvents = stageResults.Sum(s => s.Value.EventsEmitted);

            return new WorldCreationResult
            {
                WorldId = worldId!,
                Success = errors.Count == 0,
                GenesisEventCount = 1,
                TotalEventCount = totalEvents,
                Duration = stopwatch.Elapsed,
                Warnings = warnings,
                Errors = errors,
                StageResults = stageResults
            };
        }
        catch (Exception ex)
        {
            errors.Add($"Pipeline failed: {ex.Message}");
            return new WorldCreationResult
            {
                WorldId = "failed",
                Success = false,
                GenesisEventCount = 0,
                TotalEventCount = 0,
                Duration = stopwatch.Elapsed,
                Warnings = warnings,
                Errors = errors,
                StageResults = stageResults
            };
        }
    }

    public async Task<WorldValidationResult> ValidateWorldAsync(
        string worldId,
        CancellationToken ct = default)
    {
        return await _worldValidator.ValidateAsync(worldId, ct);
    }

    private async Task<StageResult> ExecuteStageAsync(
        WorldCreationStage stage,
        Func<Task<int>> stageAction,
        bool isRequired,
        CancellationToken ct)
    {
        var stageStopwatch = Stopwatch.StartNew();
        var warnings = new List<string>();
        var errors = new List<string>();
        int eventsEmitted = 0;

        try
        {
            eventsEmitted = await stageAction();

            return new StageResult
            {
                Stage = stage,
                Success = true,
                Duration = stageStopwatch.Elapsed,
                EventsEmitted = eventsEmitted,
                Warnings = warnings,
                Errors = errors
            };
        }
        catch (Exception ex)
        {
            var stageName = stage.ToString();
            errors.Add($"Stage '{stageName}' failed: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"Stage {stageName} exception: {ex}");

            if (isRequired)
            {
                return new StageResult
                {
                    Stage = stage,
                    Success = false,
                    Duration = stageStopwatch.Elapsed,
                    EventsEmitted = eventsEmitted,
                    Warnings = warnings,
                    Errors = errors
                };
            }
            else
            {
                // Optional stage - log warning but continue
                warnings.Add($"Optional stage '{stageName}' failed: {ex.Message}");
                return new StageResult
                {
                    Stage = stage,
                    Success = true, // Continue pipeline
                    Duration = stageStopwatch.Elapsed,
                    EventsEmitted = eventsEmitted,
                    Warnings = warnings,
                    Errors = errors
                };
            }
        }
    }
}
