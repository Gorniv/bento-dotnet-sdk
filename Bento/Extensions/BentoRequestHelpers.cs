using System;
using System.Collections.Generic;
using System.Linq;
using Bento.Models;

namespace Bento.Extensions;

/// <summary>Shared request building used by several services.</summary>
internal static class BentoRequestHelpers
{
    public const int MaxSubscribersPerImport = 1000;
    public const int MaxEventsPerBatch = 1000;
    public const int MaxEmailsPerBatch = 60;
    public const int MaxCommandsPerRequest = 100;
    public const int MaxBroadcastsPerBatch = 15;

    /// <summary>Adds <c>name[gt]</c> and <c>name[lt]</c> query parameters.</summary>
    public static void AddDateFilter(IDictionary<string, object?> query, string name, DateFilter? filter)
    {
        if (filter == null) return;
        if (!string.IsNullOrWhiteSpace(filter.Gt)) query[name + "[gt]"] = filter.Gt;
        if (!string.IsNullOrWhiteSpace(filter.Lt)) query[name + "[lt]"] = filter.Lt;
    }

    /// <summary>A subscriber as one item of Create or Import: documented keys plus every custom field at the top level.</summary>
    public static Dictionary<string, object> SubscriberItem(SubscriberRequest subscriber)
    {
        var item = new Dictionary<string, object> { ["email"] = subscriber.Email };
        if (subscriber.Fields != null)
        {
            foreach (var field in subscriber.Fields)
            {
                item[field.Key] = field.Value;
            }
        }

        void Set(string key, object? value)
        {
            if (value != null) item[key] = value;
        }

        Set("first_name", Empty(subscriber.FirstName));
        Set("last_name", Empty(subscriber.LastName));
        Set("tags", Tags(subscriber.Tags));
        Set("remove_tags", Tags(subscriber.RemoveTags));
        Set("created_at", subscriber.CreatedAt);
        Set("lifetime_value_amount", subscriber.LifetimeValueAmount);
        Set("lifetime_value_currency", Empty(subscriber.LifetimeValueCurrency));
        Set("utm_source", Empty(subscriber.UtmSource));
        Set("utm_medium", Empty(subscriber.UtmMedium));
        Set("utm_campaign", Empty(subscriber.UtmCampaign));
        Set("utm_content", Empty(subscriber.UtmContent));
        Set("utm_term", Empty(subscriber.UtmTerm));
        return item;
    }

    /// <summary>Tag names as the comma-separated string Bento expects; null when there are none.</summary>
    public static string? Tags(IEnumerable<string>? tags)
    {
        var names = tags?.Where(tag => !string.IsNullOrWhiteSpace(tag)).Select(tag => tag.Trim()).ToList();
        return names == null || names.Count == 0 ? null : string.Join(",", names);
    }

    /// <summary>Materializes a batch and checks its size.</summary>
    public static List<T> Batch<T>(IEnumerable<T>? items, int max, string paramName, string what)
    {
        if (items == null) throw new ArgumentNullException(paramName);
        var list = items.ToList();
        if (list.Count == 0) throw new ArgumentException($"At least one {what} is required", paramName);
        if (list.Count > max) throw new ArgumentException($"Maximum {max} {what}s per request", paramName);
        if (list.Any(item => item == null)) throw new ArgumentException($"The {what}s cannot contain null", paramName);
        return list;
    }

    private static string? Empty(string? value) => string.IsNullOrEmpty(value) ? null : value;
}
