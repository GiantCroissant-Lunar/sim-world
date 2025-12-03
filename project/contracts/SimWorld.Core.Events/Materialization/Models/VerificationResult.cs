using System;
using System.Collections.Generic;

namespace SimWorld.Core.Events.Materialization.Models;

/// <summary>
/// Result of verifying materialized state against expected hashes or replayed events.
/// </summary>
public sealed record VerificationResult
{
    /// <summary>
    /// Indicates whether verification succeeded.
    /// </summary>
    public bool IsValid { get; init; }

    /// <summary>
    /// Collection of error messages describing any verification failures.
    /// </summary>
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();
}
