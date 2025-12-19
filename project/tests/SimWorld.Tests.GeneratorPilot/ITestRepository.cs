// RFC-023 Generator Pilot Test
// Test interface with [Repository] attribute (provider-agnostic)

using System.Diagnostics.CodeAnalysis;
using UnifyStorage.Attributes;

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
[SuppressMessage(
    "Design",
    "CA1040:Avoid empty interfaces",
    Justification = "Marker interface for generator pilot; methods are generated at compile time.")]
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
