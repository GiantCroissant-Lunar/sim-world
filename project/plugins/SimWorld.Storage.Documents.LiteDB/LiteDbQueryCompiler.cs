using System;
using System.Linq.Expressions;
using LiteDB;
using SimWorld.Abstractions.Storage;

namespace SimWorld.Storage.Documents.LiteDB;

/// <summary>
/// Query compiler for LiteDB provider.
/// Converts LINQ expressions and specifications to LiteDB BsonExpression queries.
/// </summary>
public sealed class LiteDbQueryCompiler : IQueryCompiler
{
    /// <inheritdoc />
    public string ProviderId => "LiteDB";

    /// <inheritdoc />
    public object? CompileExpression<T>(Expression<Func<T, bool>> expression)
    {
        if (expression is null)
        {
            return null;
        }

        // Try to convert the expression to BsonExpression
        var bsonExpr = LiteDbExpressionVisitor.TryConvert(expression);
        return bsonExpr;
    }

    /// <inheritdoc />
    public object? CompileSpecification<T>(ISpecification<T> specification)
    {
        if (specification is null)
        {
            return null;
        }

        // Handle composition specifications
        if (specification is AndSpecification<T> andSpec)
        {
            var left = andSpec.Left.ToProviderQuery(this);
            var right = andSpec.Right.ToProviderQuery(this);

            if (left is BsonExpression leftExpr && right is BsonExpression rightExpr)
            {
                // Combine with AND
                var combined = $"({leftExpr}) AND ({rightExpr})";
                return BsonExpression.Create(combined);
            }
        }
        else if (specification is OrSpecification<T> orSpec)
        {
            var left = orSpec.Left.ToProviderQuery(this);
            var right = orSpec.Right.ToProviderQuery(this);

            if (left is BsonExpression leftExpr && right is BsonExpression rightExpr)
            {
                // Combine with OR
                var combined = $"({leftExpr}) OR ({rightExpr})";
                return BsonExpression.Create(combined);
            }
        }
        else if (specification is NotSpecification<T> notSpec)
        {
            var inner = notSpec.Spec.ToProviderQuery(this);

            if (inner is BsonExpression innerExpr)
            {
                // Negate
                var negated = $"NOT ({innerExpr})";
                return BsonExpression.Create(negated);
            }
        }
        else if (specification is ExpressionSpecification<T> exprSpec)
        {
            // This specification wraps a LINQ expression
            // We need to extract the expression - for now, return null
            // (In a real implementation, ExpressionSpecification would expose the expression)
            return null;
        }

        // For other specifications, no optimization available
        return null;
    }
}
