using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Geology.Abstractions;
using SimWorld.Spatial.Abstractions;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.WorldCreation;

/// <summary>
/// Orchestrates world creation from configuration to simulation-ready state.
/// Contracts only – implementation lives in plugins.
/// </summary>
public interface IWorldCreationPipeline
{
    Task<WorldCreationResult> CreateWorldAsync(
        WorldCreationConfig config,
        CancellationToken ct = default);

    Task<WorldValidationResult> ValidateWorldAsync(
        string worldId,
        CancellationToken ct = default);
}

public enum PipelineErrorBehavior
{
    FailFast,
    CollectAll,
    SkipOptional
}

public enum WorldCreationStage
{
    Configuration,
    Genesis,
    SpatialBootstrap,
    PhysicalBootstrap,
    PrimordialBootstrap,
    SpeciesSeeds,
    CultureSeeds,
    Validation
}

/// <summary>
/// Complete configuration for world creation (RFC-020).
/// </summary>
public sealed record WorldCreationConfig
{
    // Identity
    public required string Name { get; init; }
    public string? Description { get; init; }
    public required long Seed { get; init; }

    // Scale & spatial
    public CanonicalScale Scale { get; init; } = WorldScalePresets.EarthLike;
    public int PlateCount { get; init; } = 8;
    public int RealmsPerPlate { get; init; } = 10;

    // Terrain source
    public required TerrainConfig Terrain { get; init; }

    // Primordial language
    public int PrimordialLexemeCount { get; init; } = 500;

    // Simulation bootstrap
    public SimulationPhase InitialPhase { get; init; } = SimulationPhase.Geological;
    public bool RunGeologicalBootstrap { get; init; } = true;
    public long GeologicalBootstrapTicks { get; init; } = 1000;
}

public sealed record StageResult
{
    public required WorldCreationStage Stage { get; init; }
    public required bool Success { get; init; }
    public required TimeSpan Duration { get; init; }
    public int EventsEmitted { get; init; }
    public IReadOnlyList<string> Warnings { get; init; }
        = Array.Empty<string>();
    public IReadOnlyList<string> Errors { get; init; }
        = Array.Empty<string>();
}

public sealed record WorldCreationResult
{
    public required string WorldId { get; init; }
    public required bool Success { get; init; }
    public required long GenesisEventCount { get; init; }
    public required long TotalEventCount { get; init; }
    public required TimeSpan Duration { get; init; }

    public IReadOnlyList<string> Warnings { get; init; }
        = Array.Empty<string>();
    public IReadOnlyList<string> Errors { get; init; }
        = Array.Empty<string>();

    public IReadOnlyDictionary<WorldCreationStage, StageResult> StageResults { get; init; }
        = new Dictionary<WorldCreationStage, StageResult>();
}

public sealed record WorldValidationResult
{
    public required string WorldId { get; init; }
    public required bool IsReady { get; init; }
    public IReadOnlyList<string> Warnings { get; init; }
        = Array.Empty<string>();
    public IReadOnlyList<string> Errors { get; init; }
        = Array.Empty<string>();
}
