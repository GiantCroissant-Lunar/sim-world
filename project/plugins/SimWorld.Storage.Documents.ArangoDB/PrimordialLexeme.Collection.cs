using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using SimWorld.Language.Primordial;

namespace SimWorld.Storage.ArangoDB;

/// <summary>
/// ArangoDB document representation for primordial lexemes.
/// </summary>
public class ArangoPrimordialLexemeDocument
{
    /// <summary>
    /// Document key (ArangoDB _key).
    /// </summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// Document ID (ArangoDB _id).
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// The true form of the lexeme.
    /// </summary>
    public string TrueForm { get; set; } = string.Empty;

    /// <summary>
    /// The meaning of the lexeme.
    /// </summary>
    public string Meaning { get; set; } = string.Empty;

    /// <summary>
    /// The phonology representation.
    /// </summary>
    public string? Phonology { get; set; }

    /// <summary>
    /// The semantic fields this lexeme belongs to.
    /// </summary>
    public Collection<string> SemanticFields { get; set; } = new();

    /// <summary>
    /// Component IDs for compound lexemes.
    /// </summary>
    public Collection<string>? ComponentIds { get; set; }

    /// <summary>
    /// The canonical tick when this lexeme was created.
    /// </summary>
    public long? CreatedTick { get; set; }

    /// <summary>
    /// When the document was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// When the document was last updated.
    /// </summary>
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// ArangoDB collection configuration for primordial lexemes.
/// </summary>
internal static class PrimordialLexemeCollection
{
    /// <summary>
    /// Name of primordial lexemes collection.
    /// </summary>
    public const string CollectionName = "primordial_lexemes";

    /// <summary>
    /// Gets collection configuration.
    /// </summary>
    /// <returns>Collection configuration.</returns>
    public static object GetConfiguration()
    {
        // For now, return a simple configuration object
        // In a full implementation, this would create ArangoCollection with indexes
        return new
        {
            Name = CollectionName,
            Type = "Document"
        };
    }
}
