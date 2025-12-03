using System;

namespace SimWorld.Core.Events.Versioning;

/// <summary>
/// Marks a schema element as deprecated in a specific version.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Class, AllowMultiple = false)]
public sealed class DeprecatedInVersionAttribute : Attribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DeprecatedInVersionAttribute"/> class.
    /// </summary>
    /// <param name="version">The version in which this element was deprecated.</param>
    /// <param name="replacement">Optional name of the replacement element.</param>
    /// <param name="notes">Optional migration notes.</param>
    public DeprecatedInVersionAttribute(
        string version,
        string? replacement = null,
        string? notes = null)
    {
        Version = version ?? throw new ArgumentNullException(nameof(version));
        Replacement = replacement;
        MigrationNotes = notes;
    }

    /// <summary>
    /// Gets the version string in which this element was deprecated.
    /// </summary>
    public string Version { get; }

    /// <summary>
    /// Gets the name of the replacement element, if any.
    /// </summary>
    public string? Replacement { get; }

    /// <summary>
    /// Gets migration notes for transitioning from this element.
    /// </summary>
    public string? MigrationNotes { get; }
}
