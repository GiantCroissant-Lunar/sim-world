using System;
using System.Linq.Expressions;
using SimWorld.Abstractions.Storage;

namespace SimWorld.Storage.InMemory;

/// <summary>
/// Query compiler for InMemory provider.
/// Since InMemory executes predicates directly, this just returns the expressions as-is.
/// </summary>
public sealed class InMemoryQueryCompiler : IQueryCompiler
{
    /// <inheritdoc />
    public string ProviderId => "InMemory";

    /// <inheritdoc />
    public object? CompileExpression<T>(Expression<Func<T, bool>> expression)
    {
        // InMemory can use expressions directly - no compilation needed
        return expression;
    }

    /// <inheritdoc />
    public object? CompileSpecification<T>(ISpecification<T> specification)
    {
        // InMemory uses the IsSatisfiedBy predicate directly - no optimization needed
        return null;
    }
}
