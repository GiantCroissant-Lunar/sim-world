using System.Linq.Expressions;

namespace SimWorld.Abstractions.Storage;

/// <summary>
/// Base class for common specifications.
/// Provides operators for composing specifications with AND/OR/NOT.
/// </summary>
/// <typeparam name="T">The entity type.</typeparam>
#pragma warning disable CA1000
public abstract class Specification<T> : ISpecification<T>
{
    /// <inheritdoc />
    public abstract Func<T, bool> IsSatisfiedBy { get; }

    /// <inheritdoc />
    public virtual object? ToProviderQuery(IQueryCompiler compiler)
    {
        // Default: no optimization, use in-memory predicate
        return null;
    }

    /// <summary>
    /// Combines two specifications with AND logic.
    /// </summary>
    public static ISpecification<T> operator &(Specification<T> left, Specification<T> right)
        => new AndSpecification<T>(left, right);

    /// <summary>
    /// Combines two specifications with AND logic.
    /// </summary>
    public static ISpecification<T> BitwiseAnd(Specification<T> left, Specification<T> right)
        => new AndSpecification<T>(left, right);

    /// <summary>
    /// Combines two specifications with OR logic.
    /// </summary>
    public static ISpecification<T> operator |(Specification<T> left, Specification<T> right)
        => new OrSpecification<T>(left, right);

    /// <summary>
    /// Combines two specifications with OR logic.
    /// </summary>
    public static ISpecification<T> BitwiseOr(Specification<T> left, Specification<T> right)
        => new OrSpecification<T>(left, right);

    /// <summary>
    /// Negates a specification.
    /// </summary>
    public static ISpecification<T> operator !(Specification<T> spec)
        => new NotSpecification<T>(spec);

    /// <summary>
    /// Negates a specification.
    /// </summary>
    public static ISpecification<T> LogicalNot(Specification<T> spec)
        => new NotSpecification<T>(spec);
}
#pragma warning restore CA1000

/// <summary>
/// Specification that wraps a LINQ expression.
/// </summary>
/// <typeparam name="T">The entity type.</typeparam>
public sealed class ExpressionSpecification<T> : Specification<T>
{
    private readonly Expression<Func<T, bool>> _expression;
    private readonly Func<T, bool> _compiled;

    /// <summary>
    /// Creates a new expression specification.
    /// </summary>
    /// <param name="expression">The LINQ expression.</param>
    public ExpressionSpecification(Expression<Func<T, bool>> expression)
    {
        _expression = expression ?? throw new ArgumentNullException(nameof(expression));
        _compiled = expression.Compile();
    }

    /// <inheritdoc />
    public override Func<T, bool> IsSatisfiedBy => _compiled;

    /// <inheritdoc />
    public override object? ToProviderQuery(IQueryCompiler compiler)
        => compiler.CompileExpression(_expression);
}

/// <summary>
/// Combines specifications with AND logic.
/// </summary>
/// <typeparam name="T">The entity type.</typeparam>
public sealed class AndSpecification<T> : Specification<T>
{
    private readonly ISpecification<T> _left;
    private readonly ISpecification<T> _right;

    /// <summary>
    /// Creates a new AND specification.
    /// </summary>
    public AndSpecification(ISpecification<T> left, ISpecification<T> right)
    {
        _left = left ?? throw new ArgumentNullException(nameof(left));
        _right = right ?? throw new ArgumentNullException(nameof(right));
    }

    /// <summary>
    /// Gets the left specification.
    /// </summary>
    public ISpecification<T> Left => _left;

    /// <summary>
    /// Gets the right specification.
    /// </summary>
    public ISpecification<T> Right => _right;

    /// <inheritdoc />
    public override Func<T, bool> IsSatisfiedBy =>
        entity => _left.IsSatisfiedBy(entity) && _right.IsSatisfiedBy(entity);

    /// <inheritdoc />
    public override object? ToProviderQuery(IQueryCompiler compiler)
        => compiler.CompileSpecification(this);
}

/// <summary>
/// Combines specifications with OR logic.
/// </summary>
/// <typeparam name="T">The entity type.</typeparam>
public sealed class OrSpecification<T> : Specification<T>
{
    private readonly ISpecification<T> _left;
    private readonly ISpecification<T> _right;

    /// <summary>
    /// Creates a new OR specification.
    /// </summary>
    public OrSpecification(ISpecification<T> left, ISpecification<T> right)
    {
        _left = left ?? throw new ArgumentNullException(nameof(left));
        _right = right ?? throw new ArgumentNullException(nameof(right));
    }

    /// <summary>
    /// Gets the left specification.
    /// </summary>
    public ISpecification<T> Left => _left;

    /// <summary>
    /// Gets the right specification.
    /// </summary>
    public ISpecification<T> Right => _right;

    /// <inheritdoc />
    public override Func<T, bool> IsSatisfiedBy =>
        entity => _left.IsSatisfiedBy(entity) || _right.IsSatisfiedBy(entity);

    /// <inheritdoc />
    public override object? ToProviderQuery(IQueryCompiler compiler)
        => compiler.CompileSpecification(this);
}

/// <summary>
/// Negates a specification.
/// </summary>
/// <typeparam name="T">The entity type.</typeparam>
public sealed class NotSpecification<T> : Specification<T>
{
    private readonly ISpecification<T> _spec;

    /// <summary>
    /// Creates a new NOT specification.
    /// </summary>
    public NotSpecification(ISpecification<T> spec)
    {
        _spec = spec ?? throw new ArgumentNullException(nameof(spec));
    }

    /// <summary>
    /// Gets the inner specification.
    /// </summary>
    public ISpecification<T> Spec => _spec;

    /// <inheritdoc />
    public override Func<T, bool> IsSatisfiedBy =>
        entity => !_spec.IsSatisfiedBy(entity);

    /// <inheritdoc />
    public override object? ToProviderQuery(IQueryCompiler compiler)
        => compiler.CompileSpecification(this);
}
