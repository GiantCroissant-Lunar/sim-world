using System.Linq.Expressions;
using SimWorld.Spatial.Abstractions;
using SimWorld.Abstractions.Storage;

namespace SimWorld.Abstractions.Specifications;

/// <summary>
/// Specification for active regions.
/// </summary>
public sealed class ActiveRegionsSpec : Specification<Region>
{
    /// <inheritdoc />
    public override Func<Region, bool> IsSatisfiedBy =>
        r => r.Status == RegionStatus.Active;

    /// <inheritdoc />
    public override object? ToProviderQuery(IQueryCompiler compiler)
    {
        Expression<Func<Region, bool>> expr = r => r.Status == RegionStatus.Active;
        return compiler.CompileExpression(expr);
    }
}

/// <summary>
/// Specification for regions of a specific type.
/// </summary>
public sealed class RegionByTypeSpec : Specification<Region>
{
    private readonly RegionType _type;

    /// <summary>
    /// Creates a new type filter specification.
    /// </summary>
    /// <param name="type">The region type to filter by.</param>
    public RegionByTypeSpec(RegionType type)
    {
        _type = type;
    }

    /// <inheritdoc />
    public override Func<Region, bool> IsSatisfiedBy =>
        r => r.Type == _type;

    /// <inheritdoc />
    public override object? ToProviderQuery(IQueryCompiler compiler)
    {
        Expression<Func<Region, bool>> expr = r => r.Type == _type;
        return compiler.CompileExpression(expr);
    }
}

/// <summary>
/// Specification for regions with a specific biome.
/// </summary>
public sealed class RegionByBiomeSpec : Specification<Region>
{
    private readonly string _biome;

    /// <summary>
    /// Creates a new biome filter specification.
    /// </summary>
    /// <param name="biome">The biome to filter by.</param>
    public RegionByBiomeSpec(string biome)
    {
        _biome = biome ?? throw new ArgumentNullException(nameof(biome));
    }

    /// <inheritdoc />
    public override Func<Region, bool> IsSatisfiedBy =>
        r => r.Biome == _biome;

    /// <inheritdoc />
    public override object? ToProviderQuery(IQueryCompiler compiler)
    {
        Expression<Func<Region, bool>> expr = r => r.Biome == _biome;
        return compiler.CompileExpression(expr);
    }
}
