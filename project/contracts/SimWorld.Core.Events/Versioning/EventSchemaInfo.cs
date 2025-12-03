using System;

namespace SimWorld.Core.Events.Versioning;

/// <summary>
/// Metadata about a specific version of an event schema.
/// </summary>
public sealed record EventSchemaInfo
{
    /// <summary>
    /// The event type this schema describes (e.g., "Speciation", "Extinction").
    /// </summary>
    public required string EventType { get; init; }

    /// <summary>
    /// Integer schema version (1, 2, 3, ...).
    /// </summary>
    public required int Version { get; init; }

    /// <summary>
    /// Semantic version string (e.g., "2.1.0").
    /// </summary>
    public required string SemanticVersion { get; init; }

    /// <summary>
    /// CLR type of the payload for this schema version.
    /// </summary>
    public required Type PayloadType { get; init; }

    /// <summary>
    /// When this schema version was released.
    /// </summary>
    public required DateTimeOffset ReleasedAt { get; init; }

    /// <summary>
    /// Severity of changes in this version compared to the previous version.
    /// </summary>
    public required SchemaChangeSeverity Severity { get; init; }

    /// <summary>
    /// Optional deprecation message if this schema version is deprecated.
    /// </summary>
    public string? DeprecationMessage { get; init; }

    /// <summary>
    /// If deprecated, the version that replaces this one.
    /// </summary>
    public int? SuccessorVersion { get; init; }
}
