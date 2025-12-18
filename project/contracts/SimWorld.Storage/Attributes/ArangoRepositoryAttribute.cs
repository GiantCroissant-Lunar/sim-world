namespace SimWorld.Storage.Attributes;

/// <summary>
/// Marks an interface or partial class for ArangoDB repository code generation.
/// The source generator will create standard CRUD operations for the specified collection.
/// </summary>
/// <remarks>
/// <para>
/// Generated methods include:
/// <list type="bullet">
///   <item><description>GetByIdAsync(string id) - Retrieve entity by ID</description></item>
///   <item><description>ListAsync() - List all entities</description></item>
///   <item><description>ListByWorldAsync(string worldId) - List entities filtered by world (if IncludeWorldFilter=true)</description></item>
///   <item><description>AddAsync(TEntity entity) - Insert new entity</description></item>
///   <item><description>UpdateAsync(TEntity entity) - Update existing entity</description></item>
///   <item><description>DeleteAsync(string id) - Delete entity by ID</description></item>
/// </list>
/// </para>
/// <para>
/// Custom query methods can be added using <see cref="AqlQueryAttribute"/>.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// [ArangoRepository(
///     Collection = "cultures",
///     DocumentType = typeof(ArangoCultureDocument),
///     DomainType = typeof(Culture))]
/// public partial interface ICultureRepository
/// {
///     // Standard CRUD methods are generated automatically
///
///     [AqlQuery("FOR c IN cultures FILTER c.languageFamily == @family RETURN c")]
///     Task&lt;List&lt;Culture&gt;&gt; GetByLanguageFamilyAsync(string family);
/// }
/// </code>
/// </example>
[Obsolete("Use RepositoryAttribute instead for provider-agnostic storage. ArangoRepositoryAttribute will be removed in v2.0.")]
[AttributeUsage(AttributeTargets.Interface | AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class ArangoRepositoryAttribute : Attribute
{
    /// <summary>
    /// ArangoDB collection name (e.g., "cultures", "settlements").
    /// </summary>
    public required string Collection { get; init; }

    /// <summary>
    /// Document DTO type used for ArangoDB storage (e.g., typeof(ArangoCultureDocument)).
    /// This type should have properties that map to the ArangoDB document fields.
    /// </summary>
    public required Type DocumentType { get; init; }

    /// <summary>
    /// Domain entity type (e.g., typeof(Culture)).
    /// This is the type returned by repository methods.
    /// </summary>
    public required Type DomainType { get; init; }

    /// <summary>
    /// Optional mapper class name. Defaults to "{DomainType}Mapper" (e.g., "CultureMapper").
    /// The mapper must have static ToDomain and ToDocument methods.
    /// </summary>
    public string? MapperType { get; init; }

    /// <summary>
    /// Whether to generate ListByWorldAsync method. Default: true.
    /// Set to false for collections that don't have a WorldId field.
    /// </summary>
    public bool IncludeWorldFilter { get; init; } = true;

    /// <summary>
    /// The property name on the document that holds the primary key. Default: "Key".
    /// </summary>
    public string KeyProperty { get; init; } = "Key";

    /// <summary>
    /// The property name on the document that holds the world ID. Default: "WorldId".
    /// Only used if <see cref="IncludeWorldFilter"/> is true.
    /// </summary>
    public string WorldIdProperty { get; init; } = "WorldId";
}
