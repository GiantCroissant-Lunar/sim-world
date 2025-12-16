using System.Linq.Expressions;
using SimWorld.Abstractions.Storage;

namespace SimWorld.Settlement.Specifications;

/// <summary>
/// Specification for settlements that are currently active (not ended).
/// </summary>
public sealed class ActiveSettlementSpec : Specification<SettlementSummary>
{
    /// <inheritdoc />
    public override Func<SettlementSummary, bool> IsSatisfiedBy =>
        s => s.EndTick == null;

    /// <inheritdoc />
    public override object? ToProviderQuery(IQueryCompiler compiler)
    {
        Expression<Func<SettlementSummary, bool>> expr = s => s.EndTick == null;
        return compiler.CompileExpression(expr);
    }
}

/// <summary>
/// Specification for settlements that have ended (abandoned/destroyed).
/// </summary>
public sealed class EndedSettlementSpec : Specification<SettlementSummary>
{
    /// <inheritdoc />
    public override Func<SettlementSummary, bool> IsSatisfiedBy =>
        s => s.EndTick != null;

    /// <inheritdoc />
    public override object? ToProviderQuery(IQueryCompiler compiler)
    {
        Expression<Func<SettlementSummary, bool>> expr = s => s.EndTick != null;
        return compiler.CompileExpression(expr);
    }
}

/// <summary>
/// Specification for settlements in a specific region.
/// </summary>
public sealed class SettlementByRegionSpec : Specification<SettlementSummary>
{
    private readonly string _regionId;

    /// <summary>
    /// Creates a new region filter specification.
    /// </summary>
    /// <param name="regionId">The region ID to filter by.</param>
    public SettlementByRegionSpec(string regionId)
    {
        _regionId = regionId ?? throw new ArgumentNullException(nameof(regionId));
    }

    /// <inheritdoc />
    public override Func<SettlementSummary, bool> IsSatisfiedBy =>
        s => s.RegionId == _regionId;

    /// <inheritdoc />
    public override object? ToProviderQuery(IQueryCompiler compiler)
    {
        Expression<Func<SettlementSummary, bool>> expr = s => s.RegionId == _regionId;
        return compiler.CompileExpression(expr);
    }
}

/// <summary>
/// Specification for settlements with a specific dominant culture.
/// </summary>
public sealed class SettlementByCultureSpec : Specification<SettlementSummary>
{
    private readonly string _cultureId;

    /// <summary>
    /// Creates a new culture filter specification.
    /// </summary>
    /// <param name="cultureId">The culture ID to filter by.</param>
    public SettlementByCultureSpec(string cultureId)
    {
        _cultureId = cultureId ?? throw new ArgumentNullException(nameof(cultureId));
    }

    /// <inheritdoc />
    public override Func<SettlementSummary, bool> IsSatisfiedBy =>
        s => s.DominantCultureId == _cultureId;

    /// <inheritdoc />
    public override object? ToProviderQuery(IQueryCompiler compiler)
    {
        Expression<Func<SettlementSummary, bool>> expr = s => s.DominantCultureId == _cultureId;
        return compiler.CompileExpression(expr);
    }
}

/// <summary>
/// Specification for settlements controlled by a specific state.
/// </summary>
public sealed class SettlementByStateSpec : Specification<SettlementSummary>
{
    private readonly string _stateId;

    /// <summary>
    /// Creates a new state filter specification.
    /// </summary>
    /// <param name="stateId">The state ID to filter by.</param>
    public SettlementByStateSpec(string stateId)
    {
        _stateId = stateId ?? throw new ArgumentNullException(nameof(stateId));
    }

    /// <inheritdoc />
    public override Func<SettlementSummary, bool> IsSatisfiedBy =>
        s => s.ControllingStateId == _stateId;

    /// <inheritdoc />
    public override object? ToProviderQuery(IQueryCompiler compiler)
    {
        Expression<Func<SettlementSummary, bool>> expr = s => s.ControllingStateId == _stateId;
        return compiler.CompileExpression(expr);
    }
}

/// <summary>
/// Specification for settlements of a specific type.
/// </summary>
public sealed class SettlementByTypeSpec : Specification<SettlementSummary>
{
    private readonly SettlementType _type;

    /// <summary>
    /// Creates a new type filter specification.
    /// </summary>
    /// <param name="type">The settlement type to filter by.</param>
    public SettlementByTypeSpec(SettlementType type)
    {
        _type = type;
    }

    /// <inheritdoc />
    public override Func<SettlementSummary, bool> IsSatisfiedBy =>
        s => s.Type == _type;

    /// <inheritdoc />
    public override object? ToProviderQuery(IQueryCompiler compiler)
    {
        Expression<Func<SettlementSummary, bool>> expr = s => s.Type == _type;
        return compiler.CompileExpression(expr);
    }
}

/// <summary>
/// Specification for capital settlements.
/// </summary>
public sealed class CapitalSettlementSpec : Specification<SettlementSummary>
{
    /// <inheritdoc />
    public override Func<SettlementSummary, bool> IsSatisfiedBy =>
        s => s.IsCapital;

    /// <inheritdoc />
    public override object? ToProviderQuery(IQueryCompiler compiler)
    {
        Expression<Func<SettlementSummary, bool>> expr = s => s.IsCapital;
        return compiler.CompileExpression(expr);
    }
}

/// <summary>
/// Specification for settlements with population above a minimum threshold.
/// </summary>
public sealed class MinPopulationSpec : Specification<SettlementSummary>
{
    private readonly long _minPopulation;

    /// <summary>
    /// Creates a new minimum population specification.
    /// </summary>
    /// <param name="minPopulation">The minimum population threshold.</param>
    public MinPopulationSpec(long minPopulation)
    {
        _minPopulation = minPopulation;
    }

    /// <inheritdoc />
    public override Func<SettlementSummary, bool> IsSatisfiedBy =>
        s => s.Population >= _minPopulation;

    /// <inheritdoc />
    public override object? ToProviderQuery(IQueryCompiler compiler)
    {
        Expression<Func<SettlementSummary, bool>> expr = s => s.Population >= _minPopulation;
        return compiler.CompileExpression(expr);
    }
}
