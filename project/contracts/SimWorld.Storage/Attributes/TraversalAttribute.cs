namespace SimWorld.Storage.Attributes;

/// <summary>
/// Provider-agnostic graph traversal attribute.
/// The source generator will create backend-specific traversal implementations.
/// </summary>
/// <remarks>
/// <para>
/// For ArangoDB: Uses native graph traversal
/// For RocksDB: Uses N:/E:/O:/I: key schema traversal
/// For LiteDB: Not supported (will emit compile-time warning)
/// </para>
/// </remarks>
/// <example>
/// <code>
/// [Traversal(EdgeCollection = "culture_hierarchy", Direction = TraversalDirection.Outbound)]
/// Task&lt;List&lt;Culture&gt;&gt; GetAncestorsAsync(string cultureId, int maxDepth = 10);
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
public sealed class TraversalAttribute : Attribute
{
    /// <summary>
    /// The edge collection/type to traverse.
    /// </summary>
    public required string EdgeCollection { get; init; }

    /// <summary>
    /// The direction of traversal. Default: Outbound.
    /// </summary>
    public TraversalDirection Direction { get; init; } = TraversalDirection.Outbound;

    /// <summary>
    /// The name of the ArangoDB graph (only used for ArangoDB backend).
    /// If null, uses edge collection directly.
    /// </summary>
    public string? Graph { get; init; }

    /// <summary>
    /// Minimum traversal depth. Default: 1.
    /// </summary>
    public int MinDepth { get; init; } = 1;

    /// <summary>
    /// Maximum traversal depth. Default: 1.
    /// </summary>
    public int MaxDepth { get; init; } = 1;

    /// <summary>
    /// Whether to map results using the domain mapper. Default: true.
    /// </summary>
    public bool MapResults { get; init; } = true;
}
