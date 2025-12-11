// RFC-023 Generator Pilot Test
// Static mapper for generated repository

namespace SimWorld.Tests.GeneratorPilot;

/// <summary>
/// Static mapper for TestEntity domain model.
/// </summary>
internal static class TestEntityMapper
{
    public static TestEntity ToDomain(TestDocument document)
    {
        if (document is null)
            throw new ArgumentNullException(nameof(document));

        return new TestEntity
        {
            Id = document.Id,
            Name = document.Name
        };
    }

    public static TestDocument ToDocument(TestEntity entity)
    {
        if (entity is null)
            throw new ArgumentNullException(nameof(entity));

        return new TestDocument
        {
            Key = entity.Id,
            Id = entity.Id,
            Name = entity.Name
        };
    }
}
