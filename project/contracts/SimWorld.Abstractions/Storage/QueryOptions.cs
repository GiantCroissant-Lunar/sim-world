namespace SimWorld.Abstractions.Storage;

/// <summary>
/// Query options for pagination, sorting, and other query modifiers.
/// </summary>
public sealed record QueryOptions
{
    /// <summary>
    /// Maximum number of results to return.
    /// </summary>
    public int? Limit { get; init; }

    /// <summary>
    /// Number of results to skip.
    /// </summary>
    public int? Offset { get; init; }

    /// <summary>
    /// Sort expressions.
    /// </summary>
    public IReadOnlyList<SortExpression>? SortBy { get; init; }
}

/// <summary>
/// Specifies a sort expression for ordering query results.
/// </summary>
public sealed record SortExpression
{
    /// <summary>
    /// The property name to sort by.
    /// </summary>
    public required string PropertyName { get; init; }

    /// <summary>
    /// The sort direction.
    /// </summary>
    public SortDirection Direction { get; init; } = SortDirection.Ascending;
}

/// <summary>
/// Sort direction for query results.
/// </summary>
public enum SortDirection
{
    /// <summary>
    /// Sort in ascending order.
    /// </summary>
    Ascending,

    /// <summary>
    /// Sort in descending order.
    /// </summary>
    Descending
}
