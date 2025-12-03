using System;
using System.Collections.Generic;

namespace SimWorld.Abstractions.WorldCreation;

/// <summary>
/// Result of world creation.
/// </summary>
public record WorldCreationResult
{
    public required string WorldId { get; init; }
    public required bool Success { get; init; }
    public required long GenesisEventCount { get; init; }
    public required long TotalEventCount { get; init; }
    public required TimeSpan Duration { get; init; }
    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Per-stage results for debugging/logging.
    /// </summary>
    public IReadOnlyDictionary<string, StageResult> StageResults { get; init; }
        = new Dictionary<string, StageResult>();

    public WorldCreationResult()
    {
        StageResults = new Dictionary<string, StageResult>();
    }
}

/// <summary>
/// Result of a single pipeline stage.
/// </summary>
public record StageResult
{
    public required string StageName { get; init; }
    public required bool Success { get; init; }
    public required TimeSpan Duration { get; init; }
    public int EventsEmitted { get; init; }
    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();
}

/// <summary>
/// Result of world validation.
/// </summary>
public record WorldValidationResult
{
    public required bool IsValid { get; init; }
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}
