namespace SimWorld.Abstractions;

public sealed record WorldContext
{
    public required string WorldId { get; init; }

    public string? Era { get; init; }

    public double? AverageGlyphStrokes { get; init; }

    public double? LiteracyRate { get; init; }

    public double? SeparationKm { get; init; }

    public double? YearsSinceContact { get; init; }
}
