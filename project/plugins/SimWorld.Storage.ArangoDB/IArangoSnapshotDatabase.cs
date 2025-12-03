using System;
using System.Linq;

namespace SimWorld.Storage.ArangoDB;

/// <summary>
/// Minimal abstraction over the underlying ArangoDB client used by
/// <see cref="Repositories.ArangoSnapshotStore"/>. This allows the
/// snapshot store logic to be tested without depending on the entire
/// <see cref="ArangoDB.Client.IArangoDatabase"/> surface.
/// </summary>
public interface IArangoSnapshotDatabase
{
    /// <summary>
    /// Returns a queryable source of snapshot documents.
    /// </summary>
    IQueryable<ArangoWorldSnapshotDocument> QuerySnapshots();

    /// <summary>
    /// Inserts a new snapshot document.
    /// </summary>
    /// <param name="document">Snapshot document to insert.</param>
    void InsertSnapshot(ArangoWorldSnapshotDocument document);
}
