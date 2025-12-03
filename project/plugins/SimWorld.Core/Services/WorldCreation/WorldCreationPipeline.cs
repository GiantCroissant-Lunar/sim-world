using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.WorldCreation;
using SimWorld.Abstractions.Space;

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
        var stageResults = new Dictionary<string, StageResult>();
        var warnings = new List<string>();
        var errors = new List<string>();

        try
        {
            // Stage 1: Genesis
            var genesisStage = await ExecuteStageAsync(
                "Genesis",
                async () =>
                {
                    var worldId = await _genesisEmitter.EmitGenesisAsync(config, ct);
                    return (WorldId: worldId, EventsEmitted: 1);
                },
                true, // Required stage
                ct);

            stageResults.Add("Genesis", genesisStage);
            var worldId = genesisStage.WorldId;

            // Stage 2: Spatial Bootstrap
            var spatialStage = await ExecuteStageAsync(
                "Spatial Bootstrap",
                async () =>
                {
                    var result = await _spatialBootstrapper.BootstrapAsync(worldId, config, ct);
                    return (WorldId: worldId, EventsEmitted: result.RegionCount + result.EdgeCount);
                },
                true, // Required stage
                ct);

            stageResults.Add("Spatial Bootstrap", spatialStage);

            // Stage 3: Physical Bootstrap
            var regions = await _regionRepository.GetAllAsync(worldId, ct);
            var physicalStage = await ExecuteStageAsync(
                "Physical Bootstrap",
                async () =>
                {
                    var result = await _physicalBootstrapper.BootstrapAsync(worldId, config, regions, ct);
                    return (WorldId: worldId, EventsEmitted: 1); // TerrainSourceSet event
                },
                true, // Required stage
                ct);

            stageResults.Add("Physical Bootstrap", physicalStage);

            // Stage 4: Primordial Bootstrap
            var primordialStage = await ExecuteStageAsync(
                "Primordial Bootstrap",
                async () =>
                {
                    var result = await _primordialBootstrapper.BootstrapAsync(worldId, config, ct);
                    return (WorldId: worldId, EventsEmitted: 1); // PrimordialVocabularyCreated event
                },
                true, // Required stage
                ct);

            stageResults.Add("Primordial Bootstrap", primordialStage);

            // Stage 5: Species Seeding (Optional)
            var speciesStage = await ExecuteStageAsync(
                "Species Seeding",
                async () =>
                {
                    var result = await _speciesSeeder.SeedInitialSpeciesAsync(worldId, config, ct);
                    return (WorldId: worldId, EventsEmitted: result.SpeciesCount * 2); // Speciation events
                },
                false, // Optional stage
                ct);

            stageResults.Add("Species Seeding", speciesStage);

            // Stage 6: Culture Seeding (Optional)
            var cultureStage = await ExecuteStageAsync(
                "Culture Seeding",
                async () =>
                {
                    var result = await _cultureSeeder.SeedInitialCulturesAsync(worldId, config, ct);
                    return (WorldId: worldId, EventsEmitted: result.CultureCount * 2); // CultureFounded + SettlementFounded events
                },
                false, // Optional stage
                ct);

            stageResults.Add("Culture Seeding", cultureStage);

            // Stage 7: Validation
            var validationStage = await ExecuteStageAsync(
                "Validation",
                async () =>
                {
                    var result = await _worldValidator.ValidateAsync(worldId, ct);
                    if (!result.IsValid)
                    {
                        errors.AddRange(result.Errors);
                        warnings.AddRange(result.Warnings);
                    }
                    return (WorldId: worldId, EventsEmitted: result.IsValid ? 1 : 0); // WorldReady event if valid
                },
                true, // Required stage
                ct);

            stageResults.Add("Validation", validationStage);

            // Calculate total events
            var totalEvents = stageResults.Sum(s => s.Value.EventsEmitted);

            return new WorldCreationResult
            {
                WorldId = worldId,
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
        string stageName,
        Func<Task<(string WorldId, int EventsEmitted)>> stageAction,
        bool isRequired,
        CancellationToken ct)
    {
        var stageStopwatch = Stopwatch.StartNew();
        var warnings = new List<string>();
        var errors = new List<string>();
        int eventsEmitted = 0;
        string worldId = "";

        try
        {
            var result = await stageAction();
            worldId = result.WorldId;
            eventsEmitted = result.EventsEmitted;

            return new StageResult
            {
                StageName = stageName,
                Success = true,
                Duration = stageStopwatch.Elapsed,
                EventsEmitted = eventsEmitted,
                Warnings = warnings,
                Errors = errors
            };
        }
        catch (Exception ex)
        {
            errors.Add($"Stage '{stageName}' failed: {ex.Message}");

            if (isRequired)
            {
                return new StageResult
                {
                    StageName = stageName,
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
                    StageName = stageName,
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
