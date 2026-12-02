using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text.Json.Serialization;

namespace Bento.Extensions;

public static class ObjectExtensions
{
    /// <summary>
    /// Query parameters of an object as name/value strings: the <c>[JsonPropertyName]</c> name when there is one, else the
    /// property name in lower case; null values are skipped; values are formatted as <see cref="FormatQueryValue"/> says.
    /// A dictionary (<c>IEnumerable&lt;KeyValuePair&lt;string, …&gt;&gt;</c>) keeps its keys as they are.
    /// </summary>
    public static Dictionary<string, string?> ToDictionary(this object obj)
    {
        var result = new Dictionary<string, string?>();
        foreach (var pair in ToQueryPairs(obj))
        {
            result[pair.Key] = pair.Value;
        }

        return result;
    }

    internal static List<KeyValuePair<string, string>> ToQueryPairs(object? obj)
    {
        var pairs = new List<KeyValuePair<string, string>>();
        if (obj == null) return pairs;

        IEnumerable<KeyValuePair<string, object?>> source = obj switch
        {
            IEnumerable<KeyValuePair<string, object?>> objects => objects,
            IEnumerable<KeyValuePair<string, string?>> strings => strings.Select(p => new KeyValuePair<string, object?>(p.Key, p.Value)),
            _ => obj.GetType()
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead && p.GetIndexParameters().Length == 0)
                .Select(p => new KeyValuePair<string, object?>(
                    p.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? p.Name.ToLowerInvariant(),
                    p.GetValue(obj, null)))
        };

        foreach (var pair in source)
        {
            var value = FormatQueryValue(pair.Value);
            if (value != null)
            {
                pairs.Add(new KeyValuePair<string, string>(pair.Key, value));
            }
        }

        return pairs;
    }

    /// <summary>
    /// Culture-invariant text of a query value: booleans as <c>true</c>/<c>false</c>, dates in ISO 8601, numbers with a dot,
    /// lists joined with commas. Null (and an empty list) gives null, so the parameter is left out.
    /// </summary>
    public static string? FormatQueryValue(object? value)
    {
        switch (value)
        {
            case null:
                return null;
            case string text:
                return text;
            case bool flag:
                return flag ? "true" : "false";
            case DateTime date:
                return date.ToString("o", CultureInfo.InvariantCulture);
            case DateTimeOffset date:
                return date.ToString("o", CultureInfo.InvariantCulture);
            case IFormattable formattable:
                return formattable.ToString(null, CultureInfo.InvariantCulture);
            case IEnumerable list:
                var items = list.Cast<object?>().Select(FormatQueryValue).Where(item => !string.IsNullOrEmpty(item)).ToList();
                return items.Count == 0 ? null : string.Join(",", items);
            default:
                return value.ToString();
        }
    }
}
