using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace SimWorld.Storage.Provider.RocksDb.Infrastructure;

/// <summary>
/// In-memory implementation of IKeyValueStore with sorted key support.
/// Used for development and testing. For production, use a real embedded DB.
///
/// NOTE: This is a placeholder implementation. Future work will integrate
/// a proper embedded database (RocksDB, LMDB, or similar) with Span-based APIs.
/// </summary>
public sealed class InMemoryKeyValueStore : IKeyValueStore
{
    private readonly SortedDictionary<ByteArrayKey, byte[]> _data = new();
    private readonly ReaderWriterLockSlim _lock = new();
    private readonly ILogger<InMemoryKeyValueStore>? _logger;
    private readonly string? _persistPath;
    private bool _disposed;

    /// <summary>
    /// Creates a new in-memory key-value store.
    /// </summary>
    /// <param name="persistPath">Optional path for persistence (future use).</param>
    /// <param name="mapSize">Ignored (for API compatibility).</param>
    /// <param name="logger">Optional logger.</param>
    public InMemoryKeyValueStore(string? persistPath = null, long mapSize = 0, ILogger<InMemoryKeyValueStore>? logger = null)
    {
        _persistPath = persistPath;
        _logger = logger;
        _logger?.LogInformation("In-memory KV store created (path hint: {Path})", persistPath ?? "none");
    }

    /// <inheritdoc />
    public bool TryGet(ReadOnlySpan<byte> key, out byte[] value)
    {
        ThrowIfDisposed();

        var keyWrapper = new ByteArrayKey(key.ToArray());
        _lock.EnterReadLock();
        try
        {
            if (_data.TryGetValue(keyWrapper, out var result))
            {
                value = result;
                return true;
            }
            value = Array.Empty<byte>();
            return false;
        }
        finally
        {
            _lock.ExitReadLock();
        }
    }

    /// <inheritdoc />
    public void Put(ReadOnlySpan<byte> key, ReadOnlySpan<byte> value)
    {
        ThrowIfDisposed();

        var keyWrapper = new ByteArrayKey(key.ToArray());
        _lock.EnterWriteLock();
        try
        {
            _data[keyWrapper] = value.ToArray();
        }
        finally
        {
            _lock.ExitWriteLock();
        }
    }

    /// <inheritdoc />
    public bool Delete(ReadOnlySpan<byte> key)
    {
        ThrowIfDisposed();

        var keyWrapper = new ByteArrayKey(key.ToArray());
        _lock.EnterWriteLock();
        try
        {
            return _data.Remove(keyWrapper);
        }
        finally
        {
            _lock.ExitWriteLock();
        }
    }

    /// <inheritdoc />
    public IKeyValueIterator CreateIterator()
    {
        ThrowIfDisposed();
        return new InMemoryIterator(this);
    }

    /// <inheritdoc />
    public IWriteBatch CreateWriteBatch()
    {
        ThrowIfDisposed();
        return new InMemoryWriteBatch();
    }

    /// <inheritdoc />
    public void Write(IWriteBatch batch)
    {
        ThrowIfDisposed();

        if (batch is not InMemoryWriteBatch memBatch)
        {
            throw new ArgumentException("Batch must be created by this store", nameof(batch));
        }

        _lock.EnterWriteLock();
        try
        {
            foreach (var op in memBatch.Operations)
            {
                var keyWrapper = new ByteArrayKey(op.Key);
                if (op.IsDelete)
                {
                    _data.Remove(keyWrapper);
                }
                else
                {
                    _data[keyWrapper] = op.Value;
                }
            }
        }
        finally
        {
            _lock.ExitWriteLock();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _lock.Dispose();
        _data.Clear();
        _logger?.LogInformation("In-memory KV store disposed");
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(InMemoryKeyValueStore));
        }
    }

    // Snapshot for iteration
    internal List<KeyValuePair<byte[], byte[]>> GetSnapshot()
    {
        _lock.EnterReadLock();
        try
        {
            return _data.Select(kv => new KeyValuePair<byte[], byte[]>(kv.Key.Data, kv.Value)).ToList();
        }
        finally
        {
            _lock.ExitReadLock();
        }
    }

    /// <summary>
    /// Wrapper for byte[] to use as dictionary key with proper comparison.
    /// </summary>
    private readonly struct ByteArrayKey : IComparable<ByteArrayKey>, IEquatable<ByteArrayKey>
    {
        public readonly byte[] Data;

        public ByteArrayKey(byte[] data) => Data = data;

        public int CompareTo(ByteArrayKey other)
        {
            var minLen = Math.Min(Data.Length, other.Data.Length);
            for (var i = 0; i < minLen; i++)
            {
                var cmp = Data[i].CompareTo(other.Data[i]);
                if (cmp != 0) return cmp;
            }
            return Data.Length.CompareTo(other.Data.Length);
        }

        public bool Equals(ByteArrayKey other)
        {
            return Data.AsSpan().SequenceEqual(other.Data);
        }

        public override bool Equals(object? obj) => obj is ByteArrayKey other && Equals(other);

        public override int GetHashCode()
        {
            // Simple hash for byte arrays
            var hash = new HashCode();
            foreach (var b in Data)
            {
                hash.Add(b);
            }
            return hash.ToHashCode();
        }
    }

    /// <summary>
    /// Iterator for in-memory store.
    /// </summary>
    private sealed class InMemoryIterator : IKeyValueIterator
    {
        private readonly List<KeyValuePair<byte[], byte[]>> _snapshot;
        private int _index = -1;
        private bool _disposed;

        public InMemoryIterator(InMemoryKeyValueStore store)
        {
            _snapshot = store.GetSnapshot();
        }

        public bool Valid => !_disposed && _index >= 0 && _index < _snapshot.Count;

        public ReadOnlySpan<byte> Key => Valid ? _snapshot[_index].Key : ReadOnlySpan<byte>.Empty;

        public ReadOnlySpan<byte> Value => Valid ? _snapshot[_index].Value : ReadOnlySpan<byte>.Empty;

        public void Seek(ReadOnlySpan<byte> key)
        {
            if (_disposed) return;

            var searchKey = key.ToArray();
            _index = _snapshot.FindIndex(kv =>
            {
                var cmp = CompareKeys(kv.Key, searchKey);
                return cmp >= 0;
            });
        }

        public void Next()
        {
            if (_disposed || !Valid) return;
            _index++;
        }

        public void Dispose()
        {
            _disposed = true;
        }

        private static int CompareKeys(byte[] a, byte[] b)
        {
            var minLen = Math.Min(a.Length, b.Length);
            for (var i = 0; i < minLen; i++)
            {
                var cmp = a[i].CompareTo(b[i]);
                if (cmp != 0) return cmp;
            }
            return a.Length.CompareTo(b.Length);
        }
    }

    /// <summary>
    /// Write batch for in-memory store.
    /// </summary>
    private sealed class InMemoryWriteBatch : IWriteBatch
    {
        private readonly List<BatchOperation> _operations = new();
        private bool _disposed;

        public IReadOnlyList<BatchOperation> Operations => _operations;

        public void Put(ReadOnlySpan<byte> key, ReadOnlySpan<byte> value)
        {
            if (_disposed) return;
            _operations.Add(new BatchOperation(key.ToArray(), value.ToArray(), false));
        }

        public void Delete(ReadOnlySpan<byte> key)
        {
            if (_disposed) return;
            _operations.Add(new BatchOperation(key.ToArray(), Array.Empty<byte>(), true));
        }

        public void Clear()
        {
            if (_disposed) return;
            _operations.Clear();
        }

        public void Dispose()
        {
            _disposed = true;
            _operations.Clear();
        }

        public readonly record struct BatchOperation(byte[] Key, byte[] Value, bool IsDelete);
    }
}
