using System;

namespace SimWorld.EventSourcing.Migration;

/// <summary>
/// Exception thrown when event migration fails.
/// </summary>
public sealed class MigrationException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MigrationException"/> class.
    /// </summary>
    /// <param name="message">The error message.</param>
    public MigrationException(string message) : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MigrationException"/> class.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The inner exception.</param>
    public MigrationException(string message, Exception innerException) : base(message, innerException)
    {
    }

    /// <summary>
    /// Gets or sets the event type that failed to migrate.
    /// </summary>
    public string? EventType { get; init; }

    /// <summary>
    /// Gets or sets the source version.
    /// </summary>
    public int? FromVersion { get; init; }

    /// <summary>
    /// Gets or sets the target version.
    /// </summary>
    public int? ToVersion { get; init; }
}
