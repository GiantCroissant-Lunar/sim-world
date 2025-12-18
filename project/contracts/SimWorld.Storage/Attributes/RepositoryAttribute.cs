namespace SimWorld.Storage.Attributes;

/// <summary>
/// Provider-agnostic repository attribute for code generation.
/// This is the preferred attribute for new repositories - it supports multiple storage backends.
/// </summary>
/// <remarks>
/// <para>
/// The source generator will create implementations for the configured backend(s).
/// Backend selection is controlled via MSBuild property: &lt;SimWorldStorageBackend&gt;ArangoDB|LiteDB|RocksDB|InMemory&lt;/SimWorldStorageBackend&gt;
/// </para>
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
/// </remarks>
/// <example>
/// <code>
/// [Repository(
///     Collection = "cultures",
///     DocumentType = typeof(CultureDocument),
///     DomainType = typeof(Culture))]
/// public partial interface ICultureRepository
/// {
///     // Standard CRUD methods are generated automatically
///
///     [Query(Filter = "doc.LanguageFamily == @family")]
///     Task&lt;List&lt;Culture&gt;&gt; GetByLanguageFamilyAsync(string family);
/// }
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Interface | AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class RepositoryAttribute : Attribute
{
    /// <summary>
    /// Collection/table name in the storage backend.
    /// </summary>
    public required string Collection { get; init; }

    /// <summary>
    /// Document DTO type used for storage serialization.
    /// This type should have properties that map to the storage document fields.
    /// </summary>
    public required Type DocumentType { get; init; }

    /// <summary>
    /// Domain entity type returned by repository methods.
    /// </summary>
    public required Type DomainType { get; init; }

    /// <summary>
    /// Optional mapper class name. Defaults to "{DomainType}Mapper".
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

    /// <summary>
    /// Preferred storage backend for this repository.
    /// Default: use the project-wide configured backend.
    /// </summary>
    public StorageBackend PreferredBackend { get; init; } = StorageBackend.Default;
}

/// <summary>
/// Supported storage backends for code generation.
/// </summary>
public enum StorageBackend
{
    /// <summary>
    /// Use project-wide default backend (from MSBuild property).
    /// </summary>
    Default = 0,

    /// <summary>
    /// ArangoDB multi-model database.
    /// </summary>
    ArangoDB = 1,

    /// <summary>
    /// LiteDB embedded document database.
    /// </summary>
    LiteDB = 2,

    /// <summary>
    /// RocksDB embedded key-value/graph store.
    /// </summary>
    RocksDB = 3,

    /// <summary>
    /// In-memory store for testing.
    /// </summary>
    InMemory = 4,
}
