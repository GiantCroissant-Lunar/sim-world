namespace SimWorld.Core.Events.Versioning;

/// <summary>
/// Indicates the severity of a schema change and whether migration is required.
/// </summary>
public enum SchemaChangeSeverity
{
    /// <summary>
    /// Additive change only (new optional fields). No migration needed.
    /// </summary>
    NonBreaking,

    /// <summary>
    /// Migration recommended for best experience but old schema still works.
    /// </summary>
    MigrationRecommended,

    /// <summary>
    /// Migration required - old schema cannot be processed without upgrade.
    /// </summary>
    MigrationRequired
}
