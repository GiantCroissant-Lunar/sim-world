// RFC-023 Pilot: Source-generated repository interface
// This demonstrates the repository source generator pattern.
// Once validated, this pattern can be applied to other repositories.

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Storage.Attributes;

namespace SimWorld.Storage.ArangoDB.Repositories.Generated;

/// <summary>
/// Pilot interface for testing RFC-023 repository source generation.
/// This interface uses [ArangoRepository] attribute to generate standard CRUD operations.
/// </summary>
/// <remarks>
/// <para>
/// The source generator will create a partial class implementation with:
/// <list type="bullet">
///   <item><description>GetByIdAsync - Query by key, map to domain</description></item>
///   <item><description>ListAsync - Query all, map to domain list</description></item>
///   <item><description>ListByWorldAsync - Query by WorldId (if IncludeWorldFilter=true)</description></item>
///   <item><description>AddAsync - Map to document, insert</description></item>
///   <item><description>UpdateAsync - Map to document, update</description></item>
///   <item><description>DeleteAsync - Remove by key</description></item>
/// </list>
/// </para>
/// </remarks>
[ArangoRepository(
    Collection = "worlds",
    DocumentType = typeof(ArangoWorldDocument),
    DomainType = typeof(World),
    MapperType = "WorldMapper",
    IncludeWorldFilter = false)]
public partial interface IGeneratedWorldRepository
{
    // Standard CRUD methods are generated automatically:
    // - Task<World?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    // - Task<List<World>> ListAsync(CancellationToken cancellationToken = default)
    // - Task AddAsync(World entity, CancellationToken cancellationToken = default)
    // - Task UpdateAsync(World entity, CancellationToken cancellationToken = default)
    // - Task DeleteAsync(string id, CancellationToken cancellationToken = default)

    // Custom queries can be added here using [AqlQuery] attribute:
    // [AqlQuery("FOR w IN worlds FILTER w.seed == @seed RETURN w")]
    // Task<List<World>> GetBySeedAsync(int seed, CancellationToken cancellationToken = default);
}
