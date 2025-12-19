using System;
using Plate.TimeDete.Time.Primitives;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Events.Materialization;
using SimWorld.Events.Materialization.Models;
using SimWorld.Time;

namespace SimWorld.Infrastructure.Materialization;

/// <summary>
/// Helper for running world state reconstruction with diagnostics about which
/// snapshot was used and how many events were replayed.
/// </summary>
public sealed class ReconstructionDiagnosticsTool
{
    private readonly IWorldStateReconstructor _reconstructor;
    private readonly ISnapshotStore _snapshotStore;

    public ReconstructionDiagnosticsTool(
        IWorldStateReconstructor reconstructor,
        ISnapshotStore snapshotStore)
    {
        _reconstructor = reconstructor ?? throw new ArgumentNullException(nameof(reconstructor));
        _snapshotStore = snapshotStore ?? throw new ArgumentNullException(nameof(snapshotStore));
    }

    /// <summary>
    /// Reconstructs world state at the specified tick and returns both the
    /// reconstructed world and diagnostics describing which snapshot was used
    /// and how many events were replayed.
    /// </summary>
    public async Task<(ReconstructedWorld World, ReconstructionDiagnostics Diagnostics)> ReconstructWithDiagnosticsAsync(
        string worldId,
        CanonicalTick targetTick,
        ReconstructionOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        if (worldId is null) throw new ArgumentNullException(nameof(worldId));

        cancellationToken.ThrowIfCancellationRequested();

        var snapshot = await _snapshotStore
            .GetNearestSnapshotAsync(worldId, targetTick, cancellationToken)
            .ConfigureAwait(false);

        var world = await _reconstructor
            .ReconstructAtTickAsync(worldId, targetTick, options, cancellationToken)
            .ConfigureAwait(false);

        var diagnostics = new ReconstructionDiagnostics
        {
            WorldId = worldId,
            TargetTick = targetTick,
            SnapshotSourceTick = world.SnapshotSourceTick,
            SnapshotId = snapshot?.Id,
            EventsReplayed = world.EventsReplayed
        };

        return (world, diagnostics);
    }

    /// <summary>
    /// Convenience helper that runs reconstruction and prints diagnostics to the
    /// specified <see cref="TextWriter"/> (or <see cref="Console.Out"/> by
    /// default).
    /// </summary>
    public async Task PrintDiagnosticsAsync(
        string worldId,
        CanonicalTick targetTick,
        ReconstructionOptions? options = null,
        TextWriter? output = null,
        CancellationToken cancellationToken = default)
    {
        var (world, diagnostics) = await ReconstructWithDiagnosticsAsync(
            worldId,
            targetTick,
            options,
            cancellationToken).ConfigureAwait(false);

        var writer = output ?? Console.Out;

        await writer.WriteLineAsync($"World: {diagnostics.WorldId}").ConfigureAwait(false);
        await writer.WriteLineAsync($"Target tick: {diagnostics.TargetTick.Value}").ConfigureAwait(false);
        await writer.WriteLineAsync($"Snapshot source tick: {diagnostics.SnapshotSourceTick.Value}").ConfigureAwait(false);
        await writer.WriteLineAsync($"Snapshot id: {diagnostics.SnapshotId ?? "(none)"}").ConfigureAwait(false);
        await writer.WriteLineAsync($"Events replayed after snapshot: {diagnostics.EventsReplayed}").ConfigureAwait(false);
        await writer.WriteLineAsync($"Reconstruction time (ms): {world.ReconstructionTime.TotalMilliseconds:F2}").ConfigureAwait(false);
    }
}
