using System;
using System.Globalization;
using System.Linq.Expressions;
using System.Text;
using LiteDB;

namespace SimWorld.Storage.Documents.LiteDB;

/// <summary>
/// Expression visitor that converts LINQ expressions to LiteDB BsonExpression.
/// This replaces the complex regex-based LiteDbFilterCompiler with a type-safe approach.
/// </summary>
internal sealed class LiteDbExpressionVisitor : ExpressionVisitor
{
    private readonly StringBuilder _bsonExpression = new();
    private bool _success = true;

    public static BsonExpression? TryConvert<T>(Expression<Func<T, bool>> expression)
    {
        var visitor = new LiteDbExpressionVisitor();
        visitor.Visit(expression.Body);

        if (!visitor._success || visitor._bsonExpression.Length == 0)
        {
            return null;
        }

        try
        {
            return BsonExpression.Create(visitor._bsonExpression.ToString());
        }
        catch (LiteException)
        {
            return null;
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    protected override Expression VisitBinary(BinaryExpression node)
    {
        _bsonExpression.Append('(');

        Visit(node.Left);

        _bsonExpression.Append(' ');
        _bsonExpression.Append(GetOperator(node.NodeType));
        _bsonExpression.Append(' ');

        Visit(node.Right);

        _bsonExpression.Append(')');

        return node;
    }

    protected override Expression VisitMember(MemberExpression node)
    {
        if (node.Expression?.NodeType == ExpressionType.Parameter)
        {
            // Property access: entity.PropertyName -> $.PropertyName
            _bsonExpression.Append("$.");
            _bsonExpression.Append(node.Member.Name);
        }
        else if (node.Expression?.NodeType == ExpressionType.Constant)
        {
            // Constant member access (e.g., captured variable)
            var value = Expression.Lambda(node).Compile().DynamicInvoke();
            AppendValue(value);
        }
        else
        {
            _success = false;
        }

        return node;
    }

    protected override Expression VisitConstant(ConstantExpression node)
    {
        AppendValue(node.Value);
        return node;
    }

    protected override Expression VisitMethodCall(MethodCallExpression node)
    {
        // Handle common methods like Contains, StartsWith, EndsWith, etc.
        if (node.Method.Name == "Contains" && node.Arguments.Count == 1)
        {
            // Collection.Contains(value) -> value IN Collection
            if (node.Object is MemberExpression member)
            {
                Visit(node.Arguments[0]);
                _bsonExpression.Append(" IN ");
                Visit(member);
                return node;
            }
        }

        // For unsupported methods, mark as unsuccessful
        _success = false;
        return node;
    }

    protected override Expression VisitUnary(UnaryExpression node)
    {
        if (node.NodeType == ExpressionType.Not)
        {
            _bsonExpression.Append("NOT (");
            Visit(node.Operand);
            _bsonExpression.Append(')');
            return node;
        }

        if (node.NodeType == ExpressionType.Convert || node.NodeType == ExpressionType.ConvertChecked)
        {
            // Skip conversions
            return Visit(node.Operand);
        }

        _success = false;
        return node;
    }

    private void AppendValue(object? value)
    {
        if (value is null)
        {
            _bsonExpression.Append("null");
        }
        else if (value is string str)
        {
            _bsonExpression.Append('\'');
            _bsonExpression.Append(str.Replace("'", "''"));
            _bsonExpression.Append('\'');
        }
        else if (value is bool b)
        {
            _bsonExpression.Append(b ? "true" : "false");
        }
        else if (value is int || value is long || value is short || value is byte ||
                 value is uint || value is ulong || value is ushort || value is sbyte)
        {
            _bsonExpression.Append(value);
        }
        else if (value is float f)
        {
            _bsonExpression.Append(f.ToString(CultureInfo.InvariantCulture));
        }
        else if (value is double d)
        {
            _bsonExpression.Append(d.ToString(CultureInfo.InvariantCulture));
        }
        else if (value is decimal m)
        {
            _bsonExpression.Append(m.ToString(CultureInfo.InvariantCulture));
        }
        else if (value is Enum enumValue)
        {
            _bsonExpression.Append('\'');
            _bsonExpression.Append(enumValue.ToString());
            _bsonExpression.Append('\'');
        }
        else
        {
            // Unsupported type
            _success = false;
        }
    }

    private static string GetOperator(ExpressionType nodeType)
    {
        return nodeType switch
        {
            ExpressionType.Equal => "=",
            ExpressionType.NotEqual => "!=",
            ExpressionType.GreaterThan => ">",
            ExpressionType.GreaterThanOrEqual => ">=",
            ExpressionType.LessThan => "<",
            ExpressionType.LessThanOrEqual => "<=",
            ExpressionType.AndAlso => "AND",
            ExpressionType.OrElse => "OR",
            _ => throw new NotSupportedException($"Operator '{nodeType}' is not supported.")
        };
    }
}
