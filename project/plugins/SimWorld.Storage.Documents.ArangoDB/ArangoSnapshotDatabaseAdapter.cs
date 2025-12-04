using System;
using System.Linq;
using ArangoDB.Client;

namespace SimWorld.Storage.ArangoDB;

/// <summary>
/// Default implementation of <see cref="IArangoSnapshotDatabase"/> that
/// delegates to an underlying <see cref="IArangoDatabase"/> instance.
/// </summary>
internal sealed class ArangoSnapshotDatabaseAdapter : IArangoSnapshotDatabase
{
    private readonly IArangoDatabase _database;

    public ArangoSnapshotDatabaseAdapter(IArangoDatabase database)
    {
        _database = database ?? throw new ArgumentNullException(nameof(database));
    }

    /// <inheritdoc />
    public IQueryable<ArangoWorldSnapshotDocument> QuerySnapshots()
    {
        return _database.Query<ArangoWorldSnapshotDocument>();
    }

    /// <inheritdoc />
    public void InsertSnapshot(ArangoWorldSnapshotDocument document)
    {
        if (document is null)
        {
            throw new ArgumentNullException(nameof(document));
        }

        _database.Insert<ArangoWorldSnapshotDocument>(document);
    }
}
