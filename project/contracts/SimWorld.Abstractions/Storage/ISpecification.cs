namespace SimWorld.Abstractions.Storage;

/// <summary>
/// Represents a query specification that can be satisfied by entities.
/// Providers can optimize specifications to native queries.
/// </summary>
/// <typeparam name="T">The entity type.</typeparam>
public interface ISpecification<T>
{
    /// <summary>
    /// In-memory predicate for specification satisfaction.
    /// Used for fallback filtering or testing.
    /// </summary>
    Func<T, bool> IsSatisfiedBy { get; }

    /// <summary>
    /// Convert this specification to a provider-specific query.
    /// Returns null if the provider doesn't support optimization.
    /// </summary>
    /// <param name="compiler">The query compiler for the target provider.</param>
    /// <returns>Provider-specific query object, or null if not supported.</returns>
    object? ToProviderQuery(IQueryCompiler compiler);
}
