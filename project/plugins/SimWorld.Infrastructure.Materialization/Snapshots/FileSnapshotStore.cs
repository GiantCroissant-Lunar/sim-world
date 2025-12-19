using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Events.Materialization;
using SimWorld.Events.Materialization.Models;
using SimWorld.Time;

namespace SimWorld.Infrastructure.Materialization.Snapshots;

/// <summary>
/// File system-based implementation of <see cref="ISnapshotStore"/>.
/// Stores compressed snapshot payloads and metadata in a structured
/// directory layout under a configurable root.
/// </summary>
public sealed class FileSnapshotStore : ISnapshotStore
{
    private const string SnapshotFileName = "snapshot.bin.br";
    private const string ManifestFileName = "snapshots.json";

    private readonly string _rootDirectory;
    private readonly Func<DateTimeOffset> _clock;
    private readonly string _simWorldVersion;

    private static readonly JsonSerializerOptions SnapshotSerializerOptions = CreateSnapshotSerializerOptions();

    /// <summary>
    /// Initializes a new instance of the <see cref="FileSnapshotStore"/> class.
    /// </summary>
    /// <param name="rootDirectory">Root directory where snapshots will be stored.</param>
    /// <param name="clock">Clock used for <see cref="WorldSnapshot.CreatedAt"/> timestamps.</param>
    /// <param name="simWorldVersion">Version string to record in snapshot metadata.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="rootDirectory"/> is null or whitespace.</exception>
    public FileSnapshotStore(
        string rootDirectory,
        Func<DateTimeOffset>? clock = null,
        string simWorldVersion = "0.0.0")
    {
        if (string.IsNullOrWhiteSpace(rootDirectory))
        {
            throw new ArgumentException("Root directory must not be null or whitespace.", nameof(rootDirectory));
        }

        _rootDirectory = rootDirectory;
        _clock = clock ?? (() => DateTimeOffset.UtcNow);
        _simWorldVersion = simWorldVersion;
    }

    /// <inheritdoc />
    public async Task SaveSnapshotAsync(
        string worldId,
        CanonicalTick tick,
        Stream compressedState,
        CancellationToken cancellationToken = default)
    {
        if (worldId is null) throw new ArgumentNullException(nameof(worldId));
        if (compressedState is null) throw new ArgumentNullException(nameof(compressedState));

        cancellationToken.ThrowIfCancellationRequested();

        var worldDirectory = GetWorldDirectory(worldId);
        var snapshotDirectory = GetSnapshotDirectory(worldId, tick);
        Directory.CreateDirectory(snapshotDirectory);

        var snapshotFilePath = Path.Combine(snapshotDirectory, SnapshotFileName);
        var tempFilePath = snapshotFilePath + ".tmp_" + Guid.NewGuid().ToString("N");

        await using (var fileStream = File.Create(tempFilePath))
        {
            await compressedState.CopyToAsync(fileStream, cancellationToken).ConfigureAwait(false);
        }

        // Atomic-ish write: move temp file into place after fully written.
        if (File.Exists(snapshotFilePath))
        {
            File.Delete(snapshotFilePath);
        }

        File.Move(tempFilePath, snapshotFilePath);

        var fileInfo = new FileInfo(snapshotFilePath);

        var snapshotId = BuildSnapshotId(worldId, tick);

        var snapshot = new WorldSnapshot
        {
            Id = snapshotId,
            WorldId = worldId,
            Tick = tick,
            CreatedAt = _clock(),
            LastEventHash = string.Empty,
            EventCount = 0,
            CollectionHashes = new Dictionary<string, string>(),
            Type = SnapshotType.Full,
            CompressedSizeBytes = fileInfo.Length,
            SimWorldVersion = _simWorldVersion,
            CollectionSchemaVersions = new Dictionary<string, int>()
        };

        await UpdateManifestAsync(worldDirectory, snapshot, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<WorldSnapshot?> GetNearestSnapshotAsync(
        string worldId,
        CanonicalTick targetTick,
        CancellationToken cancellationToken = default)
    {
        if (worldId is null) throw new ArgumentNullException(nameof(worldId));

        cancellationToken.ThrowIfCancellationRequested();

        var worldDirectory = GetWorldDirectory(worldId);
        var snapshots = await LoadManifestAsync(worldDirectory, cancellationToken).ConfigureAwait(false);

        return snapshots
            .Where(s => s.Tick.Value <= targetTick.Value)
            .OrderByDescending(s => s.Tick.Value)
            .FirstOrDefault();
    }

    /// <inheritdoc />
    public Task<Stream> LoadSnapshotAsync(
        string snapshotId,
        CancellationToken cancellationToken = default)
    {
        if (snapshotId is null) throw new ArgumentNullException(nameof(snapshotId));

        cancellationToken.ThrowIfCancellationRequested();

        if (!TryParseSnapshotId(snapshotId, out var worldId, out var tickValue))
        {
            throw new ArgumentException($"Snapshot identifier '{snapshotId}' is not in the expected format.", nameof(snapshotId));
        }

        var snapshotDirectory = GetSnapshotDirectory(worldId, CanonicalTick.FromLong(tickValue));
        var snapshotFilePath = Path.Combine(snapshotDirectory, SnapshotFileName);

        if (!File.Exists(snapshotFilePath))
        {
            throw new FileNotFoundException($"Snapshot payload not found for id '{snapshotId}'.", snapshotFilePath);
        }

        // Caller is responsible for disposing the returned stream.
        Stream stream = File.OpenRead(snapshotFilePath);
        return Task.FromResult(stream);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<WorldSnapshot>> ListSnapshotsAsync(
        string worldId,
        CancellationToken cancellationToken = default)
    {
        if (worldId is null) throw new ArgumentNullException(nameof(worldId));

        cancellationToken.ThrowIfCancellationRequested();

        var worldDirectory = GetWorldDirectory(worldId);
        var snapshots = await LoadManifestAsync(worldDirectory, cancellationToken).ConfigureAwait(false);

        return snapshots
            .OrderBy(s => s.Tick.Value)
            .ToList()
            .AsReadOnly();
    }

    private string GetWorldDirectory(string worldId)
        => Path.Combine(_rootDirectory, worldId);

    private static string GetSnapshotDirectory(string worldId, CanonicalTick tick)
        => Path.Combine(worldId, tick.Value.ToString("D20", CultureInfo.InvariantCulture));

    private static string BuildSnapshotId(string worldId, CanonicalTick tick)
        => $"snapshot_{worldId}_{tick.Value}";

    private static bool TryParseSnapshotId(string snapshotId, out string worldId, out long tickValue)
    {
        const string prefix = "snapshot_";

        worldId = string.Empty;
        tickValue = 0;

        if (!snapshotId.StartsWith(prefix, StringComparison.Ordinal))
        {
            return false;
        }

        var lastUnderscore = snapshotId.LastIndexOf('_');
        if (lastUnderscore <= prefix.Length || lastUnderscore == snapshotId.Length - 1)
        {
            return false;
        }

        var tickPart = snapshotId[(lastUnderscore + 1)..];
        if (!long.TryParse(tickPart, out tickValue))
        {
            return false;
        }

        worldId = snapshotId[prefix.Length..lastUnderscore];
        return true;
    }

    private static string GetManifestPath(string worldDirectory)
        => Path.Combine(worldDirectory, ManifestFileName);

    private static JsonSerializerOptions CreateSnapshotSerializerOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        options.Converters.Add(new CanonicalTickJsonConverter());

        return options;
    }

    private static async Task<IReadOnlyList<WorldSnapshot>> LoadManifestAsync(
        string worldDirectory,
        CancellationToken cancellationToken)
    {
        var manifestPath = GetManifestPath(worldDirectory);
        if (!File.Exists(manifestPath))
        {
            return Array.Empty<WorldSnapshot>();
        }

        await using var stream = File.OpenRead(manifestPath);
        var snapshots = await JsonSerializer.DeserializeAsync<List<WorldSnapshot>>(stream, SnapshotSerializerOptions, cancellationToken)
                         .ConfigureAwait(false);

        if (snapshots is null)
        {
            return new List<WorldSnapshot>();
        }

        return snapshots;
    }

    private static async Task UpdateManifestAsync(
        string worldDirectory,
        WorldSnapshot snapshot,
        CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(worldDirectory);

        var manifestPath = GetManifestPath(worldDirectory);
        List<WorldSnapshot> snapshots;

        if (File.Exists(manifestPath))
        {
            await using var existing = File.OpenRead(manifestPath);
            snapshots = (await JsonSerializer.DeserializeAsync<List<WorldSnapshot>>(existing, SnapshotSerializerOptions, cancellationToken)
                         .ConfigureAwait(false))
                       ?? new List<WorldSnapshot>();
        }
        else
        {
            snapshots = new List<WorldSnapshot>();
        }

        // Replace any existing snapshot with the same Id.
        snapshots.RemoveAll(s => string.Equals(s.Id, snapshot.Id, StringComparison.Ordinal));
        snapshots.Add(snapshot);

        snapshots.Sort((a, b) => a.Tick.Value.CompareTo(b.Tick.Value));

        var tempPath = manifestPath + ".tmp_" + Guid.NewGuid().ToString("N");

        await using (var stream = File.Create(tempPath))
        {
            await JsonSerializer.SerializeAsync(stream, snapshots, SnapshotSerializerOptions, cancellationToken).ConfigureAwait(false);
        }

        if (File.Exists(manifestPath))
        {
            File.Delete(manifestPath);
        }

        File.Move(tempPath, manifestPath);
    }

    private sealed class CanonicalTickJsonConverter : JsonConverter<CanonicalTick>
    {
        public override CanonicalTick Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.Number)
            {
                throw new JsonException($"Expected number for CanonicalTick but got {reader.TokenType}.");
            }

            var value = reader.GetInt64();
            return CanonicalTick.FromLong(value);
        }

        public override void Write(Utf8JsonWriter writer, CanonicalTick value, JsonSerializerOptions options)
        {
            writer.WriteNumberValue(value.Value);
        }
    }
}
