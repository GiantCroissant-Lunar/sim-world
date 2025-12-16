using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using LiteDB;

namespace SimWorld.Storage.Documents.LiteDB.Filter;

internal static class LiteDbFilterCompiler
{
    private static readonly Regex EqualsStringRegex = new(
        @"^doc\.(?<prop>[A-Za-z0-9_]+)\s*==\s*'(?<value>[^']*)'$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex NotEqualsStringRegex = new(
        @"^doc\.(?<prop>[A-Za-z0-9_]+)\s*!=\s*'(?<value>[^']*)'$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex EqualsBoolRegex = new(
        @"^doc\.(?<prop>[A-Za-z0-9_]+)\s*==\s*(?<value>true|false)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex EqualsNullRegex = new(
        @"^doc\.(?<prop>[A-Za-z0-9_]+)\s*==\s*null$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex NotEqualsNullRegex = new(
        @"^doc\.(?<prop>[A-Za-z0-9_]+)\s*!=\s*null$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex CompareNumberRegex = new(
        @"^doc\.(?<prop>[A-Za-z0-9_]+)\s*(?<op>>=|<=|>|<)\s*(?<value>-?[0-9]+)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex InListRegex = new(
        @"^'(?<value>[^']*)'\s+IN\s+doc\.(?<prop>[A-Za-z0-9_]+)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex HasKeyRegex = new(
        @"^HAS\(doc\.(?<prop>[A-Za-z0-9_]+),\s*'(?<key>[^']*)'\)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    public static Func<T, bool> Compile<T>(string? filter)
        where T : class
    {
        if (string.IsNullOrWhiteSpace(filter))
        {
            return _ => true;
        }

        var orParts = Split(filter, "OR");
        var orPredicates = orParts
            .Select(p => CompileAnd<T>(p))
            .ToArray();

        return doc => orPredicates.Any(p => p(doc));
    }

    public static Func<BsonDocument, bool> CompileBson(string? filter)
    {
        if (string.IsNullOrWhiteSpace(filter))
        {
            return _ => true;
        }

        var orParts = Split(filter, "OR");
        var orPredicates = orParts
            .Select(CompileAndBson)
            .ToArray();

        return doc => orPredicates.Any(p => p(doc));
    }

    private static Func<T, bool> CompileAnd<T>(string expression)
        where T : class
    {
        var andParts = Split(expression, "AND");
        var andPredicates = andParts
            .Select(CompileClause<T>)
            .ToArray();

        return doc => andPredicates.All(p => p(doc));
    }

    private static Func<BsonDocument, bool> CompileAndBson(string expression)
    {
        var andParts = Split(expression, "AND");
        var andPredicates = andParts
            .Select(CompileClauseBson)
            .ToArray();

        return doc => andPredicates.All(p => p(doc));
    }

    private static Func<T, bool> CompileClause<T>(string clause)
        where T : class
    {
        clause = clause.Trim();

        var match = EqualsStringRegex.Match(clause);
        if (match.Success)
        {
            var prop = match.Groups["prop"].Value;
            var value = match.Groups["value"].Value;
            return doc => string.Equals(CoerceToString(GetPropertyValue(doc, prop)), value, StringComparison.Ordinal);
        }

        match = NotEqualsStringRegex.Match(clause);
        if (match.Success)
        {
            var prop = match.Groups["prop"].Value;
            var value = match.Groups["value"].Value;
            return doc => !string.Equals(CoerceToString(GetPropertyValue(doc, prop)), value, StringComparison.Ordinal);
        }

        match = EqualsBoolRegex.Match(clause);
        if (match.Success)
        {
            var prop = match.Groups["prop"].Value;
            var value = bool.Parse(match.Groups["value"].Value);
            return doc => CoerceToBool(GetPropertyValue(doc, prop)) == value;
        }

        match = EqualsNullRegex.Match(clause);
        if (match.Success)
        {
            var prop = match.Groups["prop"].Value;
            return doc => GetPropertyValue(doc, prop) is null;
        }

        match = NotEqualsNullRegex.Match(clause);
        if (match.Success)
        {
            var prop = match.Groups["prop"].Value;
            return doc => GetPropertyValue(doc, prop) is not null;
        }

        match = CompareNumberRegex.Match(clause);
        if (match.Success)
        {
            var prop = match.Groups["prop"].Value;
            var op = match.Groups["op"].Value;
            var value = long.Parse(match.Groups["value"].Value, CultureInfo.InvariantCulture);

            return doc =>
            {
                var current = CoerceToLong(GetPropertyValue(doc, prop));

                return op switch
                {
                    ">" => current > value,
                    ">=" => current >= value,
                    "<" => current < value,
                    "<=" => current <= value,
                    _ => false
                };
            };
        }

        match = InListRegex.Match(clause);
        if (match.Success)
        {
            var prop = match.Groups["prop"].Value;
            var value = match.Groups["value"].Value;

            return doc =>
            {
                var listValue = GetPropertyValue(doc, prop);
                if (listValue is null)
                {
                    return false;
                }

                if (listValue is string s)
                {
                    return string.Equals(s, value, StringComparison.Ordinal);
                }

                if (listValue is IEnumerable enumerable)
                {
                    foreach (var item in enumerable)
                    {
                        if (item is null)
                        {
                            continue;
                        }

                        if (item is string itemString)
                        {
                            if (string.Equals(itemString, value, StringComparison.Ordinal))
                            {
                                return true;
                            }

                            continue;
                        }

                        var itemId = CoerceToString(GetPropertyValue(item, "Id"))
                                     ?? CoerceToString(GetPropertyValue(item, "Name"));

                        if (!string.IsNullOrEmpty(itemId)
                            && string.Equals(itemId, value, StringComparison.Ordinal))
                        {
                            return true;
                        }
                    }
                }

                return false;
            };
        }

        match = HasKeyRegex.Match(clause);
        if (match.Success)
        {
            var prop = match.Groups["prop"].Value;
            var key = match.Groups["key"].Value;

            return doc =>
            {
                var dictValue = GetPropertyValue(doc, prop);
                if (dictValue is null)
                {
                    return false;
                }

                if (dictValue is IDictionary dictionary)
                {
                    return dictionary.Contains(key);
                }

                if (dictValue is IReadOnlyDictionary<string, object?> roDict)
                {
                    return roDict.ContainsKey(key);
                }

                return false;
            };
        }

        throw new NotSupportedException($"Unsupported filter clause: '{clause}'");
    }

    private static Func<BsonDocument, bool> CompileClauseBson(string clause)
    {
        clause = clause.Trim();

        var match = EqualsStringRegex.Match(clause);
        if (match.Success)
        {
            var prop = match.Groups["prop"].Value;
            var value = match.Groups["value"].Value;
            return doc => string.Equals(CoerceToString(GetBsonValue(doc, prop)), value, StringComparison.Ordinal);
        }

        match = NotEqualsStringRegex.Match(clause);
        if (match.Success)
        {
            var prop = match.Groups["prop"].Value;
            var value = match.Groups["value"].Value;
            return doc => !string.Equals(CoerceToString(GetBsonValue(doc, prop)), value, StringComparison.Ordinal);
        }

        match = EqualsBoolRegex.Match(clause);
        if (match.Success)
        {
            var prop = match.Groups["prop"].Value;
            var value = bool.Parse(match.Groups["value"].Value);
            return doc => CoerceToBool(GetBsonValue(doc, prop)) == value;
        }

        match = EqualsNullRegex.Match(clause);
        if (match.Success)
        {
            var prop = match.Groups["prop"].Value;
            return doc => IsNull(GetBsonValue(doc, prop));
        }

        match = NotEqualsNullRegex.Match(clause);
        if (match.Success)
        {
            var prop = match.Groups["prop"].Value;
            return doc => !IsNull(GetBsonValue(doc, prop));
        }

        match = CompareNumberRegex.Match(clause);
        if (match.Success)
        {
            var prop = match.Groups["prop"].Value;
            var op = match.Groups["op"].Value;
            var value = long.Parse(match.Groups["value"].Value, CultureInfo.InvariantCulture);

            return doc =>
            {
                var current = CoerceToLong(GetBsonValue(doc, prop));

                return op switch
                {
                    ">" => current > value,
                    ">=" => current >= value,
                    "<" => current < value,
                    "<=" => current <= value,
                    _ => false
                };
            };
        }

        match = InListRegex.Match(clause);
        if (match.Success)
        {
            var prop = match.Groups["prop"].Value;
            var value = match.Groups["value"].Value;

            return doc =>
            {
                var listValue = GetBsonValue(doc, prop);
                if (IsNull(listValue))
                {
                    return false;
                }

                if (listValue.IsString)
                {
                    return string.Equals(listValue.AsString, value, StringComparison.Ordinal);
                }

                if (listValue.IsArray)
                {
                    foreach (var item in listValue.AsArray)
                    {
                        if (IsNull(item))
                        {
                            continue;
                        }

                        if (item.IsString)
                        {
                            if (string.Equals(item.AsString, value, StringComparison.Ordinal))
                            {
                                return true;
                            }

                            continue;
                        }

                        if (item.IsDocument)
                        {
                            var itemDoc = item.AsDocument;
                            if (TryGetBsonString(itemDoc, "Id", out var itemId)
                                && string.Equals(itemId, value, StringComparison.Ordinal))
                            {
                                return true;
                            }

                            if (TryGetBsonString(itemDoc, "Name", out var itemName)
                                && string.Equals(itemName, value, StringComparison.Ordinal))
                            {
                                return true;
                            }
                        }
                    }
                }

                return false;
            };
        }

        match = HasKeyRegex.Match(clause);
        if (match.Success)
        {
            var prop = match.Groups["prop"].Value;
            var key = match.Groups["key"].Value;

            return doc =>
            {
                var dictValue = GetBsonValue(doc, prop);
                if (IsNull(dictValue))
                {
                    return false;
                }

                if (dictValue.IsDocument)
                {
                    return dictValue.AsDocument.ContainsKey(key);
                }

                return false;
            };
        }

        throw new NotSupportedException($"Unsupported filter clause: '{clause}'");
    }

    private static BsonValue GetBsonValue(BsonDocument document, string propertyName)
    {
        if (document.TryGetValue(propertyName, out var value))
        {
            return value;
        }

        if (document.TryGetValue(propertyName.ToLowerInvariant(), out value))
        {
            return value;
        }

        if (document.TryGetValue(propertyName.ToUpperInvariant(), out value))
        {
            return value;
        }

        return BsonValue.Null;
    }

    private static bool TryGetBsonString(BsonDocument document, string propertyName, out string value)
    {
        var v = GetBsonValue(document, propertyName);
        if (!IsNull(v) && v.IsString)
        {
            value = v.AsString;
            return true;
        }

        value = string.Empty;
        return false;
    }

    private static bool IsNull(BsonValue value)
    {
        return value.IsNull;
    }

    private static string? CoerceToString(BsonValue value)
    {
        if (IsNull(value))
        {
            return null;
        }

        if (value.IsString)
        {
            return value.AsString;
        }

        if (value.IsInt32)
        {
            return value.AsInt32.ToString(CultureInfo.InvariantCulture);
        }

        if (value.IsInt64)
        {
            return value.AsInt64.ToString(CultureInfo.InvariantCulture);
        }

        if (value.IsBoolean)
        {
            return value.AsBoolean ? "true" : "false";
        }

        if (value.IsDouble)
        {
            return value.AsDouble.ToString(CultureInfo.InvariantCulture);
        }

        return value.ToString();
    }

    private static bool CoerceToBool(BsonValue value)
    {
        if (IsNull(value))
        {
            return false;
        }

        if (value.IsBoolean)
        {
            return value.AsBoolean;
        }

        if (value.IsString && bool.TryParse(value.AsString, out var parsed))
        {
            return parsed;
        }

        return false;
    }

    private static long CoerceToLong(BsonValue value)
    {
        if (IsNull(value))
        {
            return 0;
        }

        if (value.IsInt64)
        {
            return value.AsInt64;
        }

        if (value.IsInt32)
        {
            return value.AsInt32;
        }

        if (value.IsDouble)
        {
            return (long)value.AsDouble;
        }

        if (value.IsString && long.TryParse(value.AsString, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
        {
            return parsed;
        }

        return 0;
    }

    private static object? GetPropertyValue(object? obj, string propertyName)
    {
        if (obj is null)
        {
            return null;
        }

        var type = obj.GetType();
        var prop = type.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
        if (prop is null)
        {
            return null;
        }

        return prop.GetValue(obj);
    }

    private static string? CoerceToString(object? value)
    {
        if (value is null)
        {
            return null;
        }

        if (value is string s)
        {
            return s;
        }

        if (value is Enum e)
        {
            return e.ToString();
        }

        var type = value.GetType();
        var valueProperty = type.GetProperty("Value", BindingFlags.Public | BindingFlags.Instance);
        if (valueProperty is not null && valueProperty.PropertyType == typeof(string))
        {
            return valueProperty.GetValue(value) as string;
        }

        return value.ToString();
    }

    private static bool CoerceToBool(object? value)
    {
        if (value is null)
        {
            return false;
        }

        if (value is bool b)
        {
            return b;
        }

        if (value is string s && bool.TryParse(s, out var parsed))
        {
            return parsed;
        }

        return false;
    }

    private static long CoerceToLong(object? value)
    {
        if (value is null)
        {
            return 0;
        }

        if (value is long l)
        {
            return l;
        }

        if (value is int i)
        {
            return i;
        }

        if (value is Enum e)
        {
            return Convert.ToInt64(e, CultureInfo.InvariantCulture);
        }

        var type = value.GetType();
        var valueProperty = type.GetProperty("Value", BindingFlags.Public | BindingFlags.Instance);
        if (valueProperty is not null && valueProperty.PropertyType == typeof(long))
        {
            var inner = valueProperty.GetValue(value);
            if (inner is long innerLong)
            {
                return innerLong;
            }
        }

        if (value is string s && long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
        {
            return parsed;
        }

        return 0;
    }

    private static string[] Split(string expression, string op)
    {
        if (string.IsNullOrWhiteSpace(expression))
        {
            return Array.Empty<string>();
        }

        var token = " " + op + " ";
        var parts = expression
            .Split(new[] { token }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return parts.Length == 0 ? new[] { expression.Trim() } : parts;
    }
}
