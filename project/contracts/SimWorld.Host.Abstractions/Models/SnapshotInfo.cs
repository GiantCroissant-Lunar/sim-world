using System;

namespace SimWorld.Host.Abstractions.Models;

public record SnapshotInfo(long Tick, string Description, DateTimeOffset CreatedAt);
