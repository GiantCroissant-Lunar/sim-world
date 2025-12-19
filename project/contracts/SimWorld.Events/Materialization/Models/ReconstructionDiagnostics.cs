using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Events.Materialization.Models;

/// <summary>
/// Diagnostics information produced during world state reconstruction.
/// </summary>
public sealed record ReconstructionDiagnostics
{
    /// <summary>
    /// Identifier of the reconstructed world.
    /// </summary>
    public required string WorldId { get; init; }

    /// <summary>
    /// Target tick that was requested for reconstruction.
    /// </summary>
    public required CanonicalTick TargetTick { get; init; }

    /// <summary>
    /// Tick of the snapshot used as the reconstruction baseline, or zero when
    /// reconstruction started from genesis.
    /// </summary>
    public required CanonicalTick SnapshotSourceTick { get; init; }

    /// <summary>
    /// Identifier of the snapshot used as a baseline, when available.
    /// </summary>
    public string? SnapshotId { get; init; }

    /// <summary>
    /// Number of events replayed after hydrating from the snapshot baseline.
    /// </summary>
    public required int EventsReplayed { get; init; }
}
