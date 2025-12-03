using System.Collections.Generic;

namespace SimWorld.Core.Events.Materialization.Models;

/// <summary>
/// Summarizes consistency checks between events and materialized state.
/// </summary>
public sealed record ConsistencyReport
{
    /// <summary>
    /// Indicates whether all checks passed without errors.
    /// </summary>
    public bool IsConsistent => Errors.Count == 0;

    /// <summary>
    /// Collection of consistency errors.
    /// </summary>
    public IList<ConsistencyError> Errors { get; init; } = new List<ConsistencyError>();

    /// <summary>
    /// Collection of non-fatal consistency warnings.
    /// </summary>
    public IList<ConsistencyWarning> Warnings { get; init; } = new List<ConsistencyWarning>();
}

/// <summary>
/// Represents a single consistency error.
/// </summary>
public sealed record ConsistencyError(string Code, string Message);

/// <summary>
/// Represents a non-fatal consistency warning.
/// </summary>
public sealed record ConsistencyWarning(string Code, string Message);
