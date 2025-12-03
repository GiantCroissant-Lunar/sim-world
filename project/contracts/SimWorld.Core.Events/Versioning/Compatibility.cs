namespace SimWorld.Core.Events.Versioning;

/// <summary>
/// Indicates the compatibility level of a world with the current Sim-World version.
/// </summary>
public enum Compatibility
{
    /// <summary>
    /// World is fully compatible with the current version. No migration needed.
    /// </summary>
    FullyCompatible,

    /// <summary>
    /// World requires migration to be loaded. Migrations are available and can be applied.
    /// </summary>
    MigrationRequired,

    /// <summary>
    /// World is incompatible with the current version. Cannot be loaded even with migration.
    /// </summary>
    Incompatible
}
