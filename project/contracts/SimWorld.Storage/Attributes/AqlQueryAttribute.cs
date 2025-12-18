namespace SimWorld.Storage.Attributes;

/// <summary>
/// Marks a method as a custom AQL query. The source generator will create
/// an implementation that executes the specified query and maps results.
/// </summary>
/// <remarks>
/// <para>
/// Parameters in the query are specified using @paramName syntax and are
/// automatically bound from method parameters with matching names.
/// </para>
/// <para>
/// The return type determines how results are processed:
/// <list type="bullet">
///   <item><description>Task&lt;T?&gt; - Single result (FirstOrDefault)</description></item>
///   <item><description>Task&lt;List&lt;T&gt;&gt; - Multiple results</description></item>
///   <item><description>Task&lt;int&gt; or Task&lt;long&gt; - Count queries</description></item>
/// </list>
/// </para>
/// </remarks>
/// <example>
/// <code>
/// [AqlQuery(@"
///     FOR c IN cultures
///     FILTER c.languageFamily == @family
///     SORT c.name ASC
///     RETURN c
/// ")]
/// Task&lt;List&lt;Culture&gt;&gt; GetByLanguageFamilyAsync(string family);
///
/// [AqlQuery(@"
///     FOR c IN cultures
///     FILTER c.population &gt;= @minPop
///     COLLECT WITH COUNT INTO count
///     RETURN count
/// ", MapResults = false)]
/// Task&lt;long&gt; CountByMinimumPopulationAsync(int minPop);
/// </code>
/// </example>
[Obsolete("Use QueryAttribute instead for provider-agnostic storage. AqlQueryAttribute will be removed in v2.0.")]
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
public sealed class AqlQueryAttribute : Attribute
{
    /// <summary>
    /// The AQL query string. Use @paramName for parameters that will be bound
    /// from method arguments.
    /// </summary>
    public string Query { get; }

    /// <summary>
    /// Whether to map results using the domain mapper. Default: true.
    /// Set to false for count queries or when returning raw document types.
    /// </summary>
    public bool MapResults { get; init; } = true;

    /// <summary>
    /// Creates a new AQL query attribute with the specified query.
    /// </summary>
    /// <param name="query">The AQL query string.</param>
    public AqlQueryAttribute(string query)
    {
        Query = query ?? throw new ArgumentNullException(nameof(query));
    }
}
