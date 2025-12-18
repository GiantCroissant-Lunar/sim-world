using System.Linq.Expressions;
using SimWorld.Abstractions.Storage;
using SimWorld.Species.Abstractions;

namespace SimWorld.Species.Specifications;

/// <summary>
/// Specification for species in a specific habitat.
/// </summary>
public sealed class SpeciesByHabitatSpec : Specification<Abstractions.Species>
{
    private readonly string _habitat;

    /// <summary>
    /// Creates a new habitat filter specification.
    /// </summary>
    /// <param name="habitat">The habitat to filter by.</param>
    public SpeciesByHabitatSpec(string habitat)
    {
        _habitat = habitat ?? throw new ArgumentNullException(nameof(habitat));
    }

    /// <inheritdoc />
    public override Func<Abstractions.Species, bool> IsSatisfiedBy =>
        s => s.PreferredHabitats.Contains(_habitat);

    /// <inheritdoc />
    public override object? ToProviderQuery(IQueryCompiler compiler)
    {
        // This uses array containment which may need provider-specific handling
        Expression<Func<Abstractions.Species, bool>> expr = s => s.PreferredHabitats.Contains(_habitat);
        return compiler.CompileExpression(expr);
    }
}

/// <summary>
/// Specification for intelligent species.
/// </summary>
public sealed class IntelligentSpeciesSpec : Specification<Abstractions.Species>
{
    /// <inheritdoc />
    public override Func<Abstractions.Species, bool> IsSatisfiedBy =>
        s => s.IsIntelligent;

    /// <inheritdoc />
    public override object? ToProviderQuery(IQueryCompiler compiler)
    {
        Expression<Func<Abstractions.Species, bool>> expr = s => s.IsIntelligent;
        return compiler.CompileExpression(expr);
    }
}
