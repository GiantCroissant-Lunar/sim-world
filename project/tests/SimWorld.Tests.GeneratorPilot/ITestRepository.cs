// RFC-023 Generator Pilot Test
// Test interface with [Repository] attribute (provider-agnostic)

using SimWorld.Storage.Attributes;

namespace SimWorld.Tests.GeneratorPilot;

/// <summary>
/// Test repository interface to verify source generator.
/// </summary>
[Repository(
    Collection = "test_items",
    DocumentType = typeof(TestDocument),
    DomainType = typeof(TestEntity),
    MapperType = "TestEntityMapper",
    IncludeWorldFilter = true)]
public interface ITestRepository
{
    // Standard CRUD methods should be generated:
    // - GetByIdAsync
    // - ListAsync
    // - ListByWorldAsync
    // - AddAsync
    // - UpdateAsync
    // - DeleteAsync
}
