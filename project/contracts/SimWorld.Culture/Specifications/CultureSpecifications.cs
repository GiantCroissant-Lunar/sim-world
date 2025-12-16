using System.Linq.Expressions;
using SimWorld.Abstractions.Storage;
using SimWorld.Culture.Abstractions;

namespace SimWorld.Culture.Specifications;

/// <summary>
/// Specification for active cultures (not ended).
/// </summary>
public sealed class ActiveCulturesSpec : Specification<Culture>
{
    /// <inheritdoc />
    public override Func<Culture, bool> IsSatisfiedBy =>
        c => c.EndTick == null;

    /// <inheritdoc />
    public override object? ToProviderQuery(IQueryCompiler compiler)
    {
        Expression<Func<Culture, bool>> expr = c => c.EndTick == null;
        return compiler.CompileExpression(expr);
    }
}

/// <summary>
/// Specification for extinct cultures (ended).
/// </summary>
public sealed class ExtinctCulturesSpec : Specification<Culture>
{
    /// <inheritdoc />
    public override Func<Culture, bool> IsSatisfiedBy =>
        c => c.EndTick != null;

    /// <inheritdoc />
    public override object? ToProviderQuery(IQueryCompiler compiler)
    {
        Expression<Func<Culture, bool>> expr = c => c.EndTick != null;
        return compiler.CompileExpression(expr);
    }
}

/// <summary>
/// Specification for cultures present in a specific region.
/// </summary>
public sealed class CultureByRegionSpec : Specification<Culture>
{
    private readonly string _regionId;

    /// <summary>
    /// Creates a new region filter specification.
    /// </summary>
    /// <param name="regionId">The region ID to filter by.</param>
    public CultureByRegionSpec(string regionId)
    {
        _regionId = regionId ?? throw new ArgumentNullException(nameof(regionId));
    }

    /// <inheritdoc />
    public override Func<Culture, bool> IsSatisfiedBy =>
        c => c.PresentRegionIds.Contains(_regionId);

    /// <inheritdoc />
    public override object? ToProviderQuery(IQueryCompiler compiler)
    {
        // This uses array containment which may need provider-specific handling
        Expression<Func<Culture, bool>> expr = c => c.PresentRegionIds.Contains(_regionId);
        return compiler.CompileExpression(expr);
    }
}

/// <summary>
/// Specification for cultures with a specific trait.
/// </summary>
public sealed class CultureByTraitSpec : Specification<Culture>
{
    private readonly string _traitId;

    /// <summary>
    /// Creates a new trait filter specification.
    /// </summary>
    /// <param name="traitId">The trait ID to filter by.</param>
    public CultureByTraitSpec(string traitId)
    {
        _traitId = traitId ?? throw new ArgumentNullException(nameof(traitId));
    }

    /// <inheritdoc />
    public override Func<Culture, bool> IsSatisfiedBy =>
        c => c.Traits.Any(t => t.Id == _traitId);

    /// <inheritdoc />
    public override object? ToProviderQuery(IQueryCompiler compiler)
    {
        // This uses complex LINQ which may need provider-specific handling
        Expression<Func<Culture, bool>> expr = c => c.Traits.Any(t => t.Id == _traitId);
        return compiler.CompileExpression(expr);
    }
}

/// <summary>
/// Specification for cultures with a specific primary language.
/// </summary>
public sealed class CultureByLanguageSpec : Specification<Culture>
{
    private readonly string _languageId;

    /// <summary>
    /// Creates a new language filter specification.
    /// </summary>
    /// <param name="languageId">The language ID to filter by.</param>
    public CultureByLanguageSpec(string languageId)
    {
        _languageId = languageId ?? throw new ArgumentNullException(nameof(languageId));
    }

    /// <inheritdoc />
    public override Func<Culture, bool> IsSatisfiedBy =>
        c => c.LanguageId == _languageId;

    /// <inheritdoc />
    public override object? ToProviderQuery(IQueryCompiler compiler)
    {
        Expression<Func<Culture, bool>> expr = c => c.LanguageId == _languageId;
        return compiler.CompileExpression(expr);
    }
}
