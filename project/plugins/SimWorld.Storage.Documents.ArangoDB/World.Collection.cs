using ArangoDB.Client;
using System.Diagnostics.CodeAnalysis;

namespace SimWorld.Storage.ArangoDB;

/// <summary>
/// Storage-specific DTO for persisting <see cref="SimWorld.Abstractions.World"/>
/// documents in the ArangoDB <c>worlds</c> collection.
/// </summary>
[CollectionProperty(CollectionName = "worlds")]
[SuppressMessage(
    "Performance",
    "CA1812:Avoid uninstantiated internal classes",
    Justification = "Instantiated by ArangoDB client via reflection/serialization.")]
internal sealed class ArangoWorldDocument
{
    /// <summary>
    /// ArangoDB document key. We mirror the domain world identifier here so
    /// that updates can be performed by key.
    /// </summary>
    [DocumentProperty(Identifier = IdentifierType.Key)]
    public string Key { get; set; } = string.Empty;

    public string Id { get; set; } = string.Empty;

    public int Seed { get; set; }

    public long CurrentTick { get; set; }

    public string CurrentPhase { get; set; } = string.Empty;

    public string GenesisHash { get; set; } = string.Empty;

    public string CurrentHash { get; set; } = string.Empty;

    public long CreatedAt { get; set; }

    public long UpdatedAt { get; set; }
}
