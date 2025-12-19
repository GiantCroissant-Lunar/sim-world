using System.Collections.Generic;
using System.Threading;
using SimWorld.Language.Abstractions.Models;
using UnifyStorage.Attributes;

namespace SimWorld.Storage.Documents.LiteDB.Repositories;

[Repository(
    Collection = "lexemes",
    DocumentType = typeof(LiteDbLexemeDocument),
    DomainType = typeof(Lexeme),
    MapperType = "LiteDbLexemeMapper",
    IncludeWorldFilter = false)]
internal partial interface ILexemeDocumentRepository
{
    [Query(Filter = "doc.LanguageId == @languageId")]
    IAsyncEnumerable<Lexeme> ListByLanguageIdAsync(string languageId, CancellationToken cancellationToken = default);
}
