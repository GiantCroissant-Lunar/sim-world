namespace SimWorld.Storage.Provider.RocksDb.Infrastructure;

/// <summary>
/// Low-level key-value store interface for embedded storage.
/// Used by graph and event stores for direct KV access.
/// </summary>
public interface IKeyValueStore : IDisposable
{
    /// <summary>
    /// Try to get a value by key.
    /// </summary>
    /// <param name="key">Key bytes.</param>
    /// <param name="value">Retrieved value, or default if not found.</param>
    /// <returns>True if key found.</returns>
    bool TryGet(ReadOnlySpan<byte> key, out byte[] value);

    /// <summary>
    /// Put a key-value pair.
    /// </summary>
    /// <param name="key">Key bytes.</param>
    /// <param name="value">Value bytes.</param>
    void Put(ReadOnlySpan<byte> key, ReadOnlySpan<byte> value);

    /// <summary>
    /// Delete a key.
    /// </summary>
    /// <param name="key">Key bytes.</param>
    /// <returns>True if key existed and was deleted.</returns>
    bool Delete(ReadOnlySpan<byte> key);

    /// <summary>
    /// Create an iterator for range scans.
    /// </summary>
    IKeyValueIterator CreateIterator();

    /// <summary>
    /// Create a write batch for atomic operations.
    /// </summary>
    IWriteBatch CreateWriteBatch();

    /// <summary>
    /// Execute a write batch atomically.
    /// </summary>
    /// <param name="batch">Batch to execute.</param>
    void Write(IWriteBatch batch);
}

/// <summary>
/// Iterator for scanning key ranges.
/// </summary>
public interface IKeyValueIterator : IDisposable
{
    /// <summary>
    /// Seek to the first key >= the given key.
    /// </summary>
    /// <param name="key">Key to seek to.</param>
    void Seek(ReadOnlySpan<byte> key);

    /// <summary>
    /// Returns true if positioned at a valid entry.
    /// </summary>
    bool Valid { get; }

    /// <summary>
    /// Move to the next key.
    /// </summary>
    void Next();

    /// <summary>
    /// Current key (only valid when Valid is true).
    /// </summary>
    ReadOnlySpan<byte> Key { get; }

    /// <summary>
    /// Current value (only valid when Valid is true).
    /// </summary>
    ReadOnlySpan<byte> Value { get; }
}

/// <summary>
/// Batch of write operations to be applied atomically.
/// </summary>
public interface IWriteBatch : IDisposable
{
    /// <summary>
    /// Add a put operation.
    /// </summary>
    /// <param name="key">Key bytes.</param>
    /// <param name="value">Value bytes.</param>
    void Put(ReadOnlySpan<byte> key, ReadOnlySpan<byte> value);

    /// <summary>
    /// Add a delete operation.
    /// </summary>
    /// <param name="key">Key bytes.</param>
    void Delete(ReadOnlySpan<byte> key);

    /// <summary>
    /// Clear all operations from the batch.
    /// </summary>
    void Clear();
}
