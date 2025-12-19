using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions.Storage;
using SimWorld.Core.Services;
using SimWorld.Language.Abstractions;
using SimWorld.Language.Abstractions.Models;
using Plate.TimeDete.Time.Primitives;
using Xunit;

namespace SimWorld.Core.Tests.Contracts;

/// <summary>
/// Contract tests for IEtymologyService implementations.
/// These tests verify behavioral parity across providers.
/// Run against: GraphBackedEtymologyService (InMemory), ArangoEtymologyService (when available).
/// </summary>
public abstract class EtymologyServiceContractTests : IAsyncLifetime
{
    protected IEtymologyService EtymologyService { get; private set; } = null!;

    /// <summary>
    /// Creates the etymology service implementation to test.
    /// </summary>
    protected abstract (IEtymologyService service, ISetupContext context) CreateEtymologyService();

    /// <summary>
    /// Context for setting up test data.
    /// </summary>
    protected interface ISetupContext
    {
        Task UpsertLexemeAsync(Lexeme lexeme, CancellationToken ct = default);
        Task CreateEtymologyEdgeAsync(string childId, string parentId, CancellationToken ct = default);
    }

    private ISetupContext? _context;

    public Task InitializeAsync()
    {
        var (service, context) = CreateEtymologyService();
        EtymologyService = service;
        _context = context;
        return Task.CompletedTask;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    #region GetEtymologyChainAsync Tests

    [Fact]
    public async Task GetEtymologyChainAsync_SingleLexeme_ReturnsOnlyThatLexeme()
    {
        // Arrange
        var lexeme = CreateLexeme("lex_root", "lang_proto", null);
        await _context!.UpsertLexemeAsync(lexeme);

        // Act
        var chain = await EtymologyService.GetEtymologyChainAsync("lex_root");

        // Assert
        Assert.Single(chain);
        Assert.Equal("lex_root", chain[0].Id);
    }

    [Fact]
    public async Task GetEtymologyChainAsync_TwoLexemes_ReturnsChainInOrder()
    {
        // Arrange
        var parent = CreateLexeme("lex_parent", "lang_proto", null);
        var child = CreateLexeme("lex_child", "lang_modern", "lex_parent");
        await _context!.UpsertLexemeAsync(parent);
        await _context!.UpsertLexemeAsync(child);
        await _context!.CreateEtymologyEdgeAsync("lex_child", "lex_parent");

        // Act
        var chain = await EtymologyService.GetEtymologyChainAsync("lex_child");

        // Assert
        Assert.Equal(2, chain.Count);
        Assert.Equal("lex_child", chain[0].Id);
        Assert.Equal("lex_parent", chain[1].Id);
    }

    [Fact]
    public async Task GetEtymologyChainAsync_ThreeLexemes_ReturnsFullChain()
    {
        // Arrange
        var root = CreateLexeme("lex_root", "lang_proto", null);
        var middle = CreateLexeme("lex_middle", "lang_classical", "lex_root");
        var leaf = CreateLexeme("lex_leaf", "lang_modern", "lex_middle");
        await _context!.UpsertLexemeAsync(root);
        await _context!.UpsertLexemeAsync(middle);
        await _context!.UpsertLexemeAsync(leaf);
        await _context!.CreateEtymologyEdgeAsync("lex_leaf", "lex_middle");
        await _context!.CreateEtymologyEdgeAsync("lex_middle", "lex_root");

        // Act
        var chain = await EtymologyService.GetEtymologyChainAsync("lex_leaf");

        // Assert
        Assert.Equal(3, chain.Count);
        Assert.Equal("lex_leaf", chain[0].Id);
        Assert.Equal("lex_middle", chain[1].Id);
        Assert.Equal("lex_root", chain[2].Id);
    }

    [Fact]
    public async Task GetEtymologyChainAsync_NonexistentLexeme_ReturnsEmpty()
    {
        // Act
        var chain = await EtymologyService.GetEtymologyChainAsync("nonexistent");

        // Assert
        Assert.Empty(chain);
    }

    [Fact]
    public async Task GetEtymologyChainAsync_NullId_ThrowsArgumentException()
    {
        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(
            () => EtymologyService.GetEtymologyChainAsync(null!));
    }

    [Fact]
    public async Task GetEtymologyChainAsync_EmptyId_ThrowsArgumentException()
    {
        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(
            () => EtymologyService.GetEtymologyChainAsync(""));
    }

    #endregion

    #region FindCognatesAsync Tests

    [Fact]
    public async Task FindCognatesAsync_SingleChild_ReturnsChild()
    {
        // Arrange
        var proto = CreateLexeme("lex_proto", "lang_proto", null);
        var child = CreateLexeme("lex_child", "lang_a", "lex_proto");
        await _context!.UpsertLexemeAsync(proto);
        await _context!.UpsertLexemeAsync(child);
        await _context!.CreateEtymologyEdgeAsync("lex_child", "lex_proto");

        // Act
        var cognates = await EtymologyService.FindCognatesAsync("lex_proto");

        // Assert
        Assert.Single(cognates);
        Assert.Equal("lex_child", cognates[0].Id);
    }

    [Fact]
    public async Task FindCognatesAsync_MultipleChildren_ReturnsAllChildren()
    {
        // Arrange
        var proto = CreateLexeme("lex_proto", "lang_proto", null);
        var child1 = CreateLexeme("lex_child1", "lang_a", "lex_proto");
        var child2 = CreateLexeme("lex_child2", "lang_b", "lex_proto");
        await _context!.UpsertLexemeAsync(proto);
        await _context!.UpsertLexemeAsync(child1);
        await _context!.UpsertLexemeAsync(child2);
        await _context!.CreateEtymologyEdgeAsync("lex_child1", "lex_proto");
        await _context!.CreateEtymologyEdgeAsync("lex_child2", "lex_proto");

        // Act
        var cognates = await EtymologyService.FindCognatesAsync("lex_proto");

        // Assert
        Assert.Equal(2, cognates.Count);
        Assert.Contains(cognates, c => c.Id == "lex_child1");
        Assert.Contains(cognates, c => c.Id == "lex_child2");
    }

    [Fact]
    public async Task FindCognatesAsync_MultiLevelDescendants_ReturnsAllDescendants()
    {
        // Arrange
        var proto = CreateLexeme("lex_proto", "lang_proto", null);
        var child = CreateLexeme("lex_child", "lang_a", "lex_proto");
        var grandchild = CreateLexeme("lex_grandchild", "lang_b", "lex_child");
        await _context!.UpsertLexemeAsync(proto);
        await _context!.UpsertLexemeAsync(child);
        await _context!.UpsertLexemeAsync(grandchild);
        await _context!.CreateEtymologyEdgeAsync("lex_child", "lex_proto");
        await _context!.CreateEtymologyEdgeAsync("lex_grandchild", "lex_child");

        // Act
        var cognates = await EtymologyService.FindCognatesAsync("lex_proto");

        // Assert
        Assert.Equal(2, cognates.Count);
        Assert.Contains(cognates, c => c.Id == "lex_child");
        Assert.Contains(cognates, c => c.Id == "lex_grandchild");
    }

    [Fact]
    public async Task FindCognatesAsync_ExcludesProtoLexeme()
    {
        // Arrange
        var proto = CreateLexeme("lex_proto", "lang_proto", null);
        var child = CreateLexeme("lex_child", "lang_a", "lex_proto");
        await _context!.UpsertLexemeAsync(proto);
        await _context!.UpsertLexemeAsync(child);
        await _context!.CreateEtymologyEdgeAsync("lex_child", "lex_proto");

        // Act
        var cognates = await EtymologyService.FindCognatesAsync("lex_proto");

        // Assert
        Assert.DoesNotContain(cognates, c => c.Id == "lex_proto");
    }

    [Fact]
    public async Task FindCognatesAsync_NoDescendants_ReturnsEmpty()
    {
        // Arrange
        var proto = CreateLexeme("lex_proto", "lang_proto", null);
        await _context!.UpsertLexemeAsync(proto);

        // Act
        var cognates = await EtymologyService.FindCognatesAsync("lex_proto");

        // Assert
        Assert.Empty(cognates);
    }

    [Fact]
    public async Task FindCognatesAsync_NullId_ThrowsArgumentException()
    {
        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(
            () => EtymologyService.FindCognatesAsync(null!));
    }

    [Fact]
    public async Task FindCognatesAsync_EmptyId_ThrowsArgumentException()
    {
        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(
            () => EtymologyService.FindCognatesAsync(""));
    }

    #endregion

    #region Test Helpers

    protected static Lexeme CreateLexeme(string id, string languageId, string? etymologyId)
    {
        return new Lexeme
        {
            Id = id,
            LanguageId = languageId,
            Gloss = "test",
            SemanticField = SemanticField.Water,
            PartOfSpeech = PartOfSpeech.Noun,
            AbstractPhonology = "test",
            EtymologyId = etymologyId,
            CompoundComponents = null,
            CreatedTick = CanonicalTick.FromLong(0),
            DerivationHistory = Array.Empty<string>(),
            OrthFormIds = Array.Empty<string>(),
            GlyphIds = Array.Empty<string>()
        };
    }

    #endregion
}
