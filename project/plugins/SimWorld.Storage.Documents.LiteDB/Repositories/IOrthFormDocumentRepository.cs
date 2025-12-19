using System.Collections.Generic;
using System.Threading;
using SimWorld.Language.Abstractions.Models;
using UnifyStorage.Attributes;

namespace SimWorld.Storage.Documents.LiteDB.Repositories;

[Repository(
    Collection = "orth_forms",
    DocumentType = typeof(LiteDbOrthFormDocument),
    DomainType = typeof(OrthForm),
    MapperType = "LiteDbOrthFormMapper",
    IncludeWorldFilter = false)]
internal partial interface IOrthFormDocumentRepository
{
    [Query(Filter = "doc.LexemeId == @lexemeId")]
    IAsyncEnumerable<OrthForm> ListByLexemeIdAsync(string lexemeId, CancellationToken cancellationToken = default);
}
