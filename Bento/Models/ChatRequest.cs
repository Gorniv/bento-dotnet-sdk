using System;
using System.Text.Json.Serialization;

namespace Bento.Models;

/// <summary>Conversation statuses of Bento Chat. <see cref="All"/> is only a list filter.</summary>
public static class ChatStatuses
{
    public const string Open = "open";
    public const string Resolved = "resolved";
    public const string Pending = "pending";
    public const string Snoozed = "snoozed";

    /// <summary>List filter only: conversations in any status.</summary>
    public const string All = "all";

    internal static readonly string[] Settable = { Open, Resolved, Pending, Snoozed };
    internal static readonly string[] Filters = { Open, Resolved, Pending, Snoozed, All };
}

/// <summary>Assignment filters of the conversation list.</summary>
public static class ChatAssigneeTypes
{
    /// <summary>Conversations assigned to the user who owns the API keys.</summary>
    public const string Me = "me";
    public const string Unassigned = "unassigned";
    public const string Assigned = "assigned";
    public const string All = "all";

    internal static readonly string[] Values = { Me, Unassigned, Assigned, All };
}

/// <summary>
/// Filters of <c>GET /v1/chat/conversations</c>. Every property is optional; null ones are left out of the query string.
/// </summary>
public record ChatConversationQuery
{
    /// <summary>One of <see cref="ChatStatuses"/>: <c>open</c>, <c>resolved</c>, <c>pending</c>, <c>snoozed</c> or <c>all</c>.</summary>
    [JsonPropertyName("status")]
    public string? Status { get; init; }

    /// <summary>One of <see cref="ChatAssigneeTypes"/>: <c>me</c>, <c>unassigned</c>, <c>assigned</c> or <c>all</c>.</summary>
    [JsonPropertyName("assignee_type")]
    public string? AssigneeType { get; init; }

    /// <summary>Limits results to one inbox (an <see cref="ChatInbox.Id"/>).</summary>
    [JsonPropertyName("inbox_id")]
    public string? InboxId { get; init; }

    /// <summary>Search text matched against conversation messages.</summary>
    [JsonPropertyName("q")]
    public string? Query { get; init; }

    /// <summary>Page number, starting at 1.</summary>
    [JsonPropertyName("page")]
    public int? Page { get; init; }

    /// <summary>Checks the documented values.</summary>
    /// <exception cref="ArgumentException">A status or assignee type Bento does not accept, or a page below 1.</exception>
    public void Validate()
    {
        if (Status != null && Array.IndexOf(ChatStatuses.Filters, Status) < 0)
            throw new ArgumentException("Status must be one of: " + string.Join(", ", ChatStatuses.Filters) + ".", nameof(Status));
        if (AssigneeType != null && Array.IndexOf(ChatAssigneeTypes.Values, AssigneeType) < 0)
            throw new ArgumentException("Assignee type must be one of: " + string.Join(", ", ChatAssigneeTypes.Values) + ".", nameof(AssigneeType));
        if (Page < 1)
            throw new ArgumentException("Page starts at 1.", nameof(Page));
    }
}

/// <summary>
/// Body of <c>POST /v1/chat/messages</c>: starts (or continues) a conversation with a contact. Get the inbox id from
/// <c>GET /v1/chat/inboxes</c>.
/// </summary>
public record ChatStartConversationRequest
{
    /// <summary>Required. Inbox id from the inbox list (Bento accepts it as a number or a string).</summary>
    [JsonPropertyName("inbox_id")]
    public string? InboxId { get; init; }

    /// <summary>Required. Email address of the contact.</summary>
    [JsonPropertyName("contact_email")]
    public string? ContactEmail { get; init; }

    /// <summary>Required. Outgoing message body.</summary>
    [JsonPropertyName("message_content")]
    public string? MessageContent { get; init; }

    /// <summary>Optional name used when Bento creates a new contact.</summary>
    [JsonPropertyName("contact_name")]
    public string? ContactName { get; init; }

    /// <summary>Optional subject line for conversations in an email inbox.</summary>
    [JsonPropertyName("mail_subject")]
    public string? MailSubject { get; init; }

    /// <summary>Checks the required fields.</summary>
    /// <exception cref="ArgumentException">Inbox id, contact email or message content is missing.</exception>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(InboxId)) throw new ArgumentException("Inbox id is required.", nameof(InboxId));
        if (string.IsNullOrWhiteSpace(ContactEmail)) throw new ArgumentException("Contact email is required.", nameof(ContactEmail));
        if (string.IsNullOrWhiteSpace(MessageContent)) throw new ArgumentException("Message content is required.", nameof(MessageContent));
    }
}
