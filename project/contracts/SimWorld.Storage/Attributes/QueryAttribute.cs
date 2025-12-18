namespace SimWorld.Storage.Attributes;

/// <summary>
/// Provider-agnostic query attribute for custom query methods.
/// The source generator will create backend-specific query implementations.
/// </summary>
/// <remarks>
/// <para>
/// For ArangoDB: Translates to AQL query
/// For LiteDB: Translates to LINQ expression or BsonExpression
/// For RocksDB: Translates to prefix scan with in-memory filter
/// </para>
/// <para>
/// Parameters in the filter are specified using @paramName syntax and are
/// automatically bound from method parameters with matching names.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// [Query(Filter = "doc.LanguageFamily == @family")]
/// Task&lt;List&lt;Culture&gt;&gt; GetByLanguageFamilyAsync(string family);
///
/// [Query(Filter = "doc.Population >= @minPop", MapResults = false)]
/// Task&lt;long&gt; CountByMinimumPopulationAsync(int minPop);
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
public sealed class QueryAttribute : Attribute
{
    /// <summary>
    /// Provider-agnostic filter expression.
    /// Uses a simple DSL: "doc.PropertyName == @parameterName"
    /// The generator translates this to backend-specific queries.
    /// </summary>
    /// <example>
    /// Filter = "doc.Status == @status"
    /// Filter = "doc.Name.Contains(@search) &amp;&amp; doc.Active == true"
    /// </example>
    public string? Filter { get; init; }

    /// <summary>
    /// Raw AQL query for ArangoDB backend (escape hatch).
    /// If specified, this takes precedence over Filter for ArangoDB.
    /// Other backends will use the Filter property.
    /// </summary>
    public string? AqlQuery { get; init; }

    /// <summary>
    /// Whether to map results using the domain mapper. Default: true.
    /// Set to false for count queries or when returning raw document types.
    /// </summary>
    public bool MapResults { get; init; } = true;

    /// <summary>
    /// Optional sort expression.
    /// Example: "doc.CreatedAt DESC"
    /// </summary>
    public string? OrderBy { get; init; }

    /// <summary>
    /// Maximum number of results to return.
    /// 0 means no limit.
    /// </summary>
    public int Limit { get; init; } = 0;

    /// <summary>
    /// Number of results to skip (for pagination).
    /// </summary>
    public int Skip { get; init; } = 0;
}
