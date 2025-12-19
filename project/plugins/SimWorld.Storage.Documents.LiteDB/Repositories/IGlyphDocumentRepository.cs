using System.Collections.Generic;
using System.Threading;
using SimWorld.Language.Abstractions.Models;
using UnifyStorage.Attributes;

namespace SimWorld.Storage.Documents.LiteDB.Repositories;

[Repository(
    Collection = "glyphs",
    DocumentType = typeof(LiteDbGlyphDocument),
    DomainType = typeof(Glyph),
    MapperType = "LiteDbGlyphMapper",
    IncludeWorldFilter = false)]
internal partial interface IGlyphDocumentRepository
{
    [Query(Filter = "doc.LexemeId == @lexemeId")]
    IAsyncEnumerable<Glyph> ListByLexemeIdAsync(string lexemeId, CancellationToken cancellationToken = default);

    [Query(Filter = "doc.ScriptId == @scriptId")]
    IAsyncEnumerable<Glyph> ListByScriptIdAsync(string scriptId, CancellationToken cancellationToken = default);
}
