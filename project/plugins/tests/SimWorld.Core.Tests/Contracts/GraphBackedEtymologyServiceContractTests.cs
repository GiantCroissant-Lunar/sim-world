using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions.Storage;
using SimWorld.Core.Services;
using SimWorld.Language.Abstractions;
using SimWorld.Language.Abstractions.Models;
using SimWorld.Storage.InMemory;

namespace SimWorld.Core.Tests.Contracts;

/// <summary>
/// Runs the etymology service contract tests against GraphBackedEtymologyService
/// with InMemory storage backends.
/// </summary>
public sealed class GraphBackedEtymologyServiceContractTests : EtymologyServiceContractTests
{
    private InMemoryDocumentStore? _documentStore;
    private InMemoryGraphStore? _graphStore;

    protected override (IEtymologyService service, ISetupContext context) CreateEtymologyService()
    {
        _documentStore = new InMemoryDocumentStore();
        _graphStore = new InMemoryGraphStore(_documentStore);
        var service = new GraphBackedEtymologyService(_graphStore, _documentStore);
        var context = new SetupContext(_documentStore, _graphStore);
        return (service, context);
    }

    private sealed class SetupContext : ISetupContext
    {
        private const string LexemeCollection = "lexemes";
        private const string DerivedFromEdge = "derived_from";

        private readonly InMemoryDocumentStore _documentStore;
        private readonly InMemoryGraphStore _graphStore;

        public SetupContext(InMemoryDocumentStore documentStore, InMemoryGraphStore graphStore)
        {
            _documentStore = documentStore;
            _graphStore = graphStore;
        }

        public async Task UpsertLexemeAsync(Lexeme lexeme, CancellationToken ct = default)
        {
            await _documentStore.UpsertAsync(LexemeCollection, lexeme.Id, lexeme, ct);
        }

        public async Task CreateEtymologyEdgeAsync(string childId, string parentId, CancellationToken ct = default)
        {
            var fromVertex = $"{LexemeCollection}/{childId}";
            var toVertex = $"{LexemeCollection}/{parentId}";
            await _graphStore.CreateEdgeAsync(DerivedFromEdge, fromVertex, toVertex, null, ct);
        }
    }
}
