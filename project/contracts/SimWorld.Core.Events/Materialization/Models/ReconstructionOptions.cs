using System.Collections.Generic;

namespace SimWorld.Core.Events.Materialization.Models;

/// <summary>
/// Options controlling how world state reconstruction is performed.
/// </summary>
public sealed record ReconstructionOptions
{
    /// <summary>
    /// Optional set of domain layers to reconstruct. When <c>null</c>, all
    /// layers are reconstructed.
    /// </summary>
    public HashSet<string>? Layers { get; init; }

    /// <summary>
    /// Indicates whether reconstructed state should be persisted.
    /// </summary>
    public bool Persist { get; init; } = false;

    /// <summary>
    /// Indicates whether collection hashes should be verified during
    /// reconstruction.
    /// </summary>
    public bool VerifyHashes { get; init; } = true;
}
