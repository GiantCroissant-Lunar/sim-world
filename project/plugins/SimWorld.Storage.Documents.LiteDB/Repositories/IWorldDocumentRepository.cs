using UnifyStorage.Attributes;

namespace SimWorld.Storage.Documents.LiteDB.Repositories;

[Repository(
    Collection = "worlds",
    DocumentType = typeof(LiteDbWorldDocument),
    DomainType = typeof(SimWorld.Abstractions.World),
    MapperType = "LiteDbWorldMapper",
    IncludeWorldFilter = false)]
internal partial interface IWorldDocumentRepository
{
}
