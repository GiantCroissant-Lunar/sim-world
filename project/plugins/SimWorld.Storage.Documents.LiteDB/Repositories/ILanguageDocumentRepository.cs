using System.Collections.Generic;
using System.Threading;
using UnifyStorage.Attributes;

namespace SimWorld.Storage.Documents.LiteDB.Repositories;

[Repository(
    Collection = "languages",
    DocumentType = typeof(LiteDbLanguageDocument),
    DomainType = typeof(LanguageModel),
    MapperType = "LiteDbLanguageMapper",
    IncludeWorldFilter = false)]
internal partial interface ILanguageDocumentRepository
{
    [Query(Filter = "doc.Family == @family")]
    IAsyncEnumerable<LanguageModel> ListByFamilyAsync(string family, CancellationToken cancellationToken = default);
}
