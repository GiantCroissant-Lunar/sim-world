using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SimWorld.Abstractions.Primordial;

namespace SimWorld.Core.Services;

public class EtymologyService
{
    private readonly IPrimordialLexemeRepository _primordialRepository;

    public EtymologyService(IPrimordialLexemeRepository primordialRepository)
    {
        _primordialRepository = primordialRepository ??
            throw new ArgumentNullException(nameof(primordialRepository));
    }

    public async Task<EtymologyChain> GetEtymologyChainAsync(
        string lexemeId,
        string currentLanguageId)
    {
        if (string.IsNullOrEmpty(lexemeId))
            throw new ArgumentException("Lexeme ID cannot be null or empty.", nameof(lexemeId));

        if (string.IsNullOrEmpty(currentLanguageId))
            throw new ArgumentException("Language ID cannot be null or empty.", nameof(currentLanguageId));

        var chain = new List<EtymologyNode>();

        var currentNode = new EtymologyNode
        {
            LexemeId = lexemeId,
            LanguageId = currentLanguageId,
            Form = "current_form",
            Meaning = "current_meaning",
            IsPrimordial = false,
            Depth = 0
        };

        chain.Add(currentNode);

        await TraceLanguageEvolutionAsync(chain, lexemeId, currentLanguageId);
        await FindPrimordialRootsAsync(chain);

        return new EtymologyChain
        {
            LexemeId = lexemeId,
            LanguageId = currentLanguageId,
            Nodes = chain.AsReadOnly(),
            HasPrimordialRoots = chain.Any(n => n.IsPrimordial),
            TotalDepth = chain.Count - 1,
            PrimordialRoots = chain.Where(n => n.IsPrimordial).ToList().AsReadOnly()
        };
    }

    public async Task<IReadOnlyList<Cognate>> FindCognatesViaPrimordialAsync(
        string primordialLexemeId)
    {
        if (string.IsNullOrEmpty(primordialLexemeId))
            throw new ArgumentException("Primordial lexeme ID cannot be null or empty.", nameof(primordialLexemeId));

        var primordialLexeme = await _primordialRepository.GetAsync(primordialLexemeId);
        if (primordialLexeme == null)
            throw new InvalidOperationException($"Primordial lexeme '{primordialLexemeId}' not found.");

        var cognates = new List<Cognate>
        {
            new Cognate
            {
                LanguageId = "proto_elvish",
                LexemeId = "proto_elvish_" + primordialLexeme.TrueForm,
                Form = SimulateCulturalEvolution(primordialLexeme.TrueForm, "proto_elvish"),
                Meaning = primordialLexeme.Meaning,
                PrimordialRootId = primordialLexemeId,
                DivergenceDepth = 1
            },
            new Cognate
            {
                LanguageId = "modern_elvish",
                LexemeId = "modern_elvish_" + primordialLexeme.TrueForm,
                Form = SimulateCulturalEvolution(primordialLexeme.TrueForm, "modern_elvish"),
                Meaning = primordialLexeme.Meaning,
                PrimordialRootId = primordialLexemeId,
                DivergenceDepth = 2
            },
            new Cognate
            {
                LanguageId = "proto_dwarven",
                LexemeId = "proto_dwarven_" + primordialLexeme.TrueForm,
                Form = SimulateCulturalEvolution(primordialLexeme.TrueForm, "proto_dwarven"),
                Meaning = primordialLexeme.Meaning,
                PrimordialRootId = primordialLexemeId,
                DivergenceDepth = 1
            }
        };

        return await Task.FromResult(cognates.AsReadOnly());
    }

    public async Task<IReadOnlyList<PrimordialLexeme>> GetPrimordialRootsByFieldAsync(
        SemanticField field)
    {
        return await _primordialRepository.GetBySemanticFieldAsync(field);
    }

    public async Task<EtymologyValidation> ValidateEtymologyChainAsync(
        EtymologyChain chain)
    {
        if (chain == null)
            throw new ArgumentNullException(nameof(chain));

        var issues = new List<string>();

        if (chain.Nodes.Count == 0)
        {
            issues.Add("Etymology chain has no nodes.");
            return new EtymologyValidation
            {
                IsValid = false,
                Issues = issues.AsReadOnly()
            };
        }

        var firstNode = chain.Nodes.First();
        if (firstNode.LexemeId != chain.LexemeId)
        {
            issues.Add($"Chain starts with wrong lexeme: {firstNode.LexemeId}, expected: {chain.LexemeId}");
        }

        for (int i = 0; i < chain.Nodes.Count; i++)
        {
            if (chain.Nodes[i].Depth != i)
            {
                issues.Add($"Node at position {i} has incorrect depth: {chain.Nodes[i].Depth}, expected: {i}");
            }
        }

        var terminalNodes = chain.Nodes.Where(n => n.Depth == chain.TotalDepth).ToList();
        foreach (var terminal in terminalNodes)
        {
            if (!terminal.IsPrimordial)
            {
                issues.Add($"Terminal node is not Primordial: {terminal.LexemeId}");
            }
        }

        var primordialNodes = chain.Nodes.Where(n => n.IsPrimordial).ToList();
        foreach (var primordial in primordialNodes)
        {
            var exists = await _primordialRepository.ExistsAsync(primordial.LexemeId);
            if (!exists)
            {
                issues.Add($"Primordial lexeme not found: {primordial.LexemeId}");
            }
        }

        return new EtymologyValidation
        {
            IsValid = issues.Count == 0,
            Issues = issues.AsReadOnly(),
            ChainLength = chain.Nodes.Count,
            PrimordialRootCount = primordialNodes.Count,
            MaxDepth = chain.TotalDepth
        };
    }

    private async Task TraceLanguageEvolutionAsync(
        List<EtymologyNode> chain,
        string lexemeId,
        string currentLanguageId)
    {
        var protoForm = SimulateCulturalEvolution("current_form", "proto_" + currentLanguageId);
        var ancientForm = SimulateCulturalEvolution(protoForm, "ancient");

        chain.Add(new EtymologyNode
        {
            LexemeId = $"proto_{lexemeId}",
            LanguageId = "proto_" + currentLanguageId,
            Form = protoForm,
            Meaning = "proto_meaning",
            IsPrimordial = false,
            Depth = 1
        });

        chain.Add(new EtymologyNode
        {
            LexemeId = $"ancient_{lexemeId}",
            LanguageId = "ancient",
            Form = ancientForm,
            Meaning = "ancient_meaning",
            IsPrimordial = false,
            Depth = 2
        });

        await Task.CompletedTask;
    }

    private async Task FindPrimordialRootsAsync(List<EtymologyNode> chain)
    {
        var allPrimordial = await _primordialRepository.GetAllAsync();
        if (allPrimordial.Count > 0)
        {
            var randomPrimordial = allPrimordial[chain.Count % allPrimordial.Count];

            chain.Add(new EtymologyNode
            {
                LexemeId = randomPrimordial.Id,
                LanguageId = "primordial",
                Form = randomPrimordial.TrueForm,
                Meaning = randomPrimordial.Meaning,
                IsPrimordial = true,
                Depth = chain.Count
            });
        }
    }

    private static string SimulateCulturalEvolution(string primordialForm, string languageId)
    {
        var form = primordialForm;
        var hash = languageId.GetHashCode();

        if (languageId.Contains("elvish"))
        {
            form = form.Replace('k', 'g').Replace('t', 'd');
            if (form.Contains('a') && hash % 2 == 0)
                form = form.Replace('a', 'â');
        }
        else if (languageId.Contains("dwarven"))
        {
            form = form.Replace('s', 'z').Replace('f', 'v');
            if (hash % 3 == 0)
                form += "kh";
        }
        else if (languageId.Contains("human"))
        {
            form = form.Replace("th", "t").Replace("sh", "s");
        }

        return form;
    }
}

public record EtymologyChain
{
    public required string LexemeId { get; init; }
    public required string LanguageId { get; init; }
    public required IReadOnlyList<EtymologyNode> Nodes { get; init; }
    public bool HasPrimordialRoots { get; init; }
    public int TotalDepth { get; init; }
    public required IReadOnlyList<EtymologyNode> PrimordialRoots { get; init; }
}

public record EtymologyNode
{
    public required string LexemeId { get; init; }
    public required string LanguageId { get; init; }
    public required string Form { get; init; }
    public required string Meaning { get; init; }
    public bool IsPrimordial { get; init; }
    public int Depth { get; init; }
}

public record Cognate
{
    public required string LanguageId { get; init; }
    public required string LexemeId { get; init; }
    public required string Form { get; init; }
    public required string Meaning { get; init; }
    public required string PrimordialRootId { get; init; }
    public int DivergenceDepth { get; init; }
}

public record EtymologyValidation
{
    public bool IsValid { get; init; }
    public required IReadOnlyList<string> Issues { get; init; }
    public int ChainLength { get; init; }
    public int PrimordialRootCount { get; init; }
    public int MaxDepth { get; init; }
}
