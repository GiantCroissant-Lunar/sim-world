using System.Collections.Generic;
using SimWorld.Abstractions.Geology;
using SimWorld.Abstractions.Space;
using SimWorld.Abstractions.Time;

namespace SimWorld.Abstractions.WorldCreation;

/// <summary>
/// Complete configuration for world creation.
/// </summary>
public record WorldCreationConfig
{
    // ─────────────────────────────────────────────────────────
    // IDENTITY
    // ─────────────────────────────────────────────────────────

    /// <summary>
    /// Human-readable world name.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// World description/notes.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Random seed for deterministic generation.
    /// </summary>
    public required long Seed { get; init; }

    // ─────────────────────────────────────────────────────────
    // SCALE & SPATIAL
    // ─────────────────────────────────────────────────────────

    /// <summary>
    /// Canonical scale configuration (defaults to Earth-like).
    /// </summary>
    public CanonicalScale Scale { get; init; } = WorldScalePresets.EarthLike;

    /// <summary>
    /// Number of L0 regions (tectonic plates).
    /// </summary>
    public int PlateCount { get; init; } = 8;

    /// <summary>
    /// L1 subdivision count per plate.
    /// </summary>
    public int RealmsPerPlate { get; init; } = 10;

    // ─────────────────────────────────────────────────────────
    // TERRAIN
    // ─────────────────────────────────────────────────────────

    /// <summary>
    /// Terrain source configuration.
    /// </summary>
    public required TerrainConfig Terrain { get; init; }

    // ─────────────────────────────────────────────────────────
    // PRIMORDIAL LANGUAGE
    // ─────────────────────────────────────────────────────────

    /// <summary>
    /// Number of primordial lexemes to generate.
    /// </summary>
    public int PrimordialLexemeCount { get; init; } = 500;

    // ─────────────────────────────────────────────────────────
    // SIMULATION
    // ─────────────────────────────────────────────────────────

    /// <summary>
    /// Initial simulation phase.
    /// </summary>
    public SimulationPhase InitialPhase { get; init; } = SimulationPhase.Geological;

    /// <summary>
    /// Whether to run geological simulation during creation.
    /// </summary>
    public bool RunGeologicalBootstrap { get; init; } = true;

    /// <summary>
    /// Ticks to run geological simulation (if RunGeologicalBootstrap).
    /// </summary>
    public long GeologicalBootstrapTicks { get; init; } = 1000;
}

/// <summary>
/// Error handling strategy for the world creation pipeline.
/// </summary>
public enum PipelineErrorBehavior
{
    /// <summary>Stop on first error, rollback partial state.</summary>
    FailFast,

    /// <summary>Continue through all stages, collect all errors.</summary>
    CollectAll,

    /// <summary>Skip failed optional stages, fail on required stages.</summary>
    SkipOptional
}
