namespace SimWorld.Storage.Attributes;

/// <summary>
/// Marks a method as a graph traversal query. The source generator will create
/// an implementation that executes a graph traversal using the specified parameters.
/// </summary>
/// <remarks>
/// <para>
/// This attribute is used for methods that need to traverse ArangoDB graph relationships,
/// such as finding ancestors, descendants, or related entities.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// [GraphTraversal(Graph = "culture_hierarchy", Direction = TraversalDirection.Outbound)]
/// Task&lt;List&lt;Culture&gt;&gt; GetAncestorsAsync(string cultureId, int maxDepth = 10);
/// </code>
/// </example>
[Obsolete("Use TraversalAttribute instead for provider-agnostic storage. GraphTraversalAttribute will be removed in v2.0.")]
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
public sealed class GraphTraversalAttribute : Attribute
{
    /// <summary>
    /// The name of the ArangoDB graph to traverse.
    /// </summary>
    public required string Graph { get; init; }

    /// <summary>
    /// The direction of traversal. Default: Outbound.
    /// </summary>
    public TraversalDirection Direction { get; init; } = TraversalDirection.Outbound;

    /// <summary>
    /// The edge collection to traverse. If null, uses all edges in the graph.
    /// </summary>
    public string? EdgeCollection { get; init; }
}

/// <summary>
/// Specifies the direction of graph traversal.
/// </summary>
public enum TraversalDirection
{
    /// <summary>
    /// Traverse outgoing edges (from start vertex to connected vertices).
    /// </summary>
    Outbound,

    /// <summary>
    /// Traverse incoming edges (from connected vertices to start vertex).
    /// </summary>
    Inbound,

    /// <summary>
    /// Traverse edges in both directions.
    /// </summary>
    Any
}
