using System.Security.Cryptography;
using System.Text;

namespace SimWorld.Text;

/// <summary>
/// Deterministic seed for reproducible grammar expansion.
/// </summary>
/// <remarks>
/// <para>
/// Seed components are combined via SHA256 to produce an expansion seed.
/// Same seed always produces identical expansion, enabling:
/// </para>
/// <list type="bullet">
/// <item><description>Reproducibility - regenerate same text from seed</description></item>
/// <item><description>Verifiability - can re-expand to verify stored text</description></item>
/// <item><description>Consistency - same event describes the same way</description></item>
/// </list>
/// </remarks>
public readonly record struct TracerySeed
{
    /// <summary>
    /// The world this expansion belongs to.
    /// </summary>
    public required string WorldId { get; init; }

    /// <summary>
    /// The entity being described (event ID, terrain ID, etc.).
    /// </summary>
    public required string EntityId { get; init; }

    /// <summary>
    /// Canonical tick for temporal context.
    /// </summary>
    public required long Tick { get; init; }

    /// <summary>
    /// Optional culture ID for culture-specific expansions.
    /// </summary>
    public string? CultureId { get; init; }

    /// <summary>
    /// Additional salt for differentiating multiple expansions of same entity.
    /// </summary>
    public string? AdditionalSalt { get; init; }

    /// <summary>
    /// Compute the integer seed for Random from components.
    /// </summary>
    /// <returns>A deterministic integer seed.</returns>
    public int ComputeIntegerSeed()
    {
        var canonical = $"{WorldId}|{EntityId}|{Tick}|{CultureId ?? ""}|{AdditionalSalt ?? ""}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(canonical));
        return BitConverter.ToInt32(hash, 0);
    }

    /// <summary>
    /// Compute a SHA256 hash of the seed for storage/comparison.
    /// </summary>
    /// <returns>Hex-encoded hash string.</returns>
    public string ComputeHash()
    {
        var canonical = $"{WorldId}|{EntityId}|{Tick}|{CultureId ?? ""}|{AdditionalSalt ?? ""}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(canonical));
        return Convert.ToHexStringLower(hash);
    }
}

/// <summary>
/// Factory methods for creating TracerySeed instances with proper conventions.
/// </summary>
public static class TracerySeedFactory
{
    /// <summary>
    /// Create seed for primordial name (exists at genesis).
    /// </summary>
    public static TracerySeed ForPrimordialName(string worldId, string entityId) => new()
    {
        WorldId = worldId,
        EntityId = entityId,
        Tick = 0,
        CultureId = null,
        AdditionalSalt = "primordial"
    };

    /// <summary>
    /// Create seed for event narrative.
    /// </summary>
    public static TracerySeed ForEvent(string worldId, Guid eventId, long tick, string? observerCultureId = null) => new()
    {
        WorldId = worldId,
        EntityId = eventId.ToString("N"),
        Tick = tick,
        CultureId = observerCultureId,
        AdditionalSalt = "narrative"
    };

    /// <summary>
    /// Create seed for cultural name derivation.
    /// </summary>
    public static TracerySeed ForCulturalName(
        string worldId,
        string primordialName,
        string cultureId,
        long namingTick) => new()
    {
        WorldId = worldId,
        EntityId = $"{primordialName}:{cultureId}",
        Tick = namingTick,
        CultureId = cultureId,
        AdditionalSalt = "cultural_name"
    };

    /// <summary>
    /// Create seed for terrain feature naming.
    /// </summary>
    public static TracerySeed ForTerrainName(string worldId, string terrainId, long formedTick) => new()
    {
        WorldId = worldId,
        EntityId = terrainId,
        Tick = formedTick,
        CultureId = null,
        AdditionalSalt = "terrain"
    };

    /// <summary>
    /// Create seed for species naming.
    /// </summary>
    public static TracerySeed ForSpeciesName(string worldId, string speciesId, long evolvedTick) => new()
    {
        WorldId = worldId,
        EntityId = speciesId,
        Tick = evolvedTick,
        CultureId = null,
        AdditionalSalt = "species"
    };

    /// <summary>
    /// Create seed for causal chain narrative.
    /// </summary>
    public static TracerySeed ForCausalChain(string worldId, string chainId, long finalTick, string? observerCultureId = null) => new()
    {
        WorldId = worldId,
        EntityId = chainId,
        Tick = finalTick,
        CultureId = observerCultureId,
        AdditionalSalt = "causal_chain"
    };
}
