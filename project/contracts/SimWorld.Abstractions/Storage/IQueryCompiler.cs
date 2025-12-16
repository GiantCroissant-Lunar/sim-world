using System.Linq.Expressions;

namespace SimWorld.Abstractions.Storage;

/// <summary>
/// Provider-specific query compiler.
/// Each storage provider implements this to translate specifications to native queries.
/// </summary>
public interface IQueryCompiler
{
    /// <summary>
    /// Provider identifier (e.g., "ArangoDB", "LiteDB", "InMemory").
    /// </summary>
    string ProviderId { get; }

    /// <summary>
    /// Compile an expression to a provider-specific query.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="expression">The LINQ expression to compile.</param>
    /// <returns>Provider-specific query object, or null if not supported.</returns>
    object? CompileExpression<T>(Expression<Func<T, bool>> expression);

    /// <summary>
    /// Compile a specification to a provider-specific query.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="specification">The specification to compile.</param>
    /// <returns>Provider-specific query object, or null if not supported.</returns>
    object? CompileSpecification<T>(ISpecification<T> specification);
}
