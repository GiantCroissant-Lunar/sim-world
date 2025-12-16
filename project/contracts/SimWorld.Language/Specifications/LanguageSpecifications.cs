using System.Linq.Expressions;
using SimWorld.Abstractions.Storage;
using SimWorld.Language.Abstractions.Models;

namespace SimWorld.Language.Specifications;

/// <summary>
/// Specification for living languages (Living or Endangered status).
/// </summary>
public sealed class LivingLanguagesSpec : Specification<Language>
{
    /// <inheritdoc />
    public override Func<Language, bool> IsSatisfiedBy =>
        l => l.Status == LanguageStatus.Living || l.Status == LanguageStatus.Endangered;

    /// <inheritdoc />
    public override object? ToProviderQuery(IQueryCompiler compiler)
    {
        Expression<Func<Language, bool>> expr =
            l => l.Status == LanguageStatus.Living || l.Status == LanguageStatus.Endangered;
        return compiler.CompileExpression(expr);
    }
}

/// <summary>
/// Specification for extinct languages.
/// </summary>
public sealed class ExtinctLanguagesSpec : Specification<Language>
{
    /// <inheritdoc />
    public override Func<Language, bool> IsSatisfiedBy =>
        l => l.Status == LanguageStatus.Extinct;

    /// <inheritdoc />
    public override object? ToProviderQuery(IQueryCompiler compiler)
    {
        Expression<Func<Language, bool>> expr = l => l.Status == LanguageStatus.Extinct;
        return compiler.CompileExpression(expr);
    }
}

/// <summary>
/// Specification for languages in a specific family.
/// </summary>
public sealed class LanguageByFamilySpec : Specification<Language>
{
    private readonly string _familyId;

    /// <summary>
    /// Creates a new family filter specification.
    /// </summary>
    /// <param name="familyId">The language family to filter by.</param>
    public LanguageByFamilySpec(string familyId)
    {
        _familyId = familyId ?? throw new ArgumentNullException(nameof(familyId));
    }

    /// <inheritdoc />
    public override Func<Language, bool> IsSatisfiedBy =>
        l => l.Family == _familyId;

    /// <inheritdoc />
    public override object? ToProviderQuery(IQueryCompiler compiler)
    {
        Expression<Func<Language, bool>> expr = l => l.Family == _familyId;
        return compiler.CompileExpression(expr);
    }
}
