using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using Bento.Extensions;

namespace Bento.Models;

/// <summary>
/// A Bento Chat support thread. List endpoints return the summary; message and status endpoints return a shorter version
/// (often only <see cref="Id"/> and <see cref="Status"/>), so every property may be null.
/// </summary>
public record ChatConversation
{
    /// <summary>Chat display id, the number in the Chat conversation URL. Use it in reply, note and status calls.</summary>
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Id { get; init; }

    /// <summary>The contact; null in the by-email list (the contact is at the top level there).</summary>
    [JsonPropertyName("contact")]
    public ChatContact? Contact { get; init; }

    /// <summary>The inbox the thread belongs to; may be null.</summary>
    [JsonPropertyName("inbox")]
    public ChatInboxSummary? Inbox { get; init; }

    /// <summary>The assigned agent; null when nobody is assigned.</summary>
    [JsonPropertyName("assignee")]
    public ChatAgent? Assignee { get; init; }

    /// <summary><c>open</c>, <c>resolved</c>, <c>pending</c> or <c>snoozed</c> (see <see cref="ChatStatuses"/>).</summary>
    [JsonPropertyName("status")]
    public string? Status { get; init; }

    /// <summary>When the conversation started; may be null.</summary>
    [JsonPropertyName("created_at")]
    public DateTimeOffset? CreatedAt { get; init; }

    /// <summary>Time of the latest activity; may be null.</summary>
    [JsonPropertyName("last_activity_at")]
    public DateTimeOffset? LastActivityAt { get; init; }

    /// <summary>Number of messages; sent by the by-email list only, null elsewhere.</summary>
    [JsonPropertyName("messages_count")]
    public int? MessagesCount { get; init; }

    /// <summary>Content of the most recent message; null when there is none.</summary>
    [JsonPropertyName("last_message")]
    public string? LastMessage { get; init; }

    /// <summary>URL that opens the conversation in Bento Chat; may be null.</summary>
    [JsonPropertyName("url")]
    public string? Url { get; init; }
}

/// <summary>Answer of <c>GET /v1/chat/conversations/:id</c>: the conversation plus its recent messages.</summary>
public record ChatConversationDetails : ChatConversation
{
    /// <summary>Recent messages in chronological order; may be null.</summary>
    [JsonPropertyName("messages")]
    public IReadOnlyList<ChatMessage>? Messages { get; init; }
}

/// <summary>Contact summary of a conversation.</summary>
public record ChatContact
{
    /// <summary>Chat contact id.</summary>
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Id { get; init; }

    /// <summary>Contact name; may be null.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>Contact email; may be null.</summary>
    [JsonPropertyName("email")]
    public string? Email { get; init; }

    /// <summary>Phone number; null when unknown and not sent by message endpoints.</summary>
    [JsonPropertyName("phone_number")]
    public string? PhoneNumber { get; init; }
}

/// <summary>Inbox summary inside a conversation.</summary>
public record ChatInboxSummary
{
    /// <summary>Inbox id.</summary>
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Id { get; init; }

    /// <summary>Inbox name; may be null.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>Inbox type, such as <c>Email</c> or <c>Channel::Email</c> (the format differs between endpoints); may be null.</summary>
    [JsonPropertyName("inbox_type")]
    public string? InboxType { get; init; }
}

/// <summary>Support agent assigned to a conversation.</summary>
public record ChatAgent
{
    /// <summary>Agent id.</summary>
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Id { get; init; }

    /// <summary>Agent name; may be null.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>Agent email; may be null.</summary>
    [JsonPropertyName("email")]
    public string? Email { get; init; }
}

/// <summary>A message or private note in a conversation.</summary>
public record ChatMessage
{
    /// <summary>Message id.</summary>
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Id { get; init; }

    /// <summary>Message body; may be null.</summary>
    [JsonPropertyName("content")]
    public string? Content { get; init; }

    /// <summary><c>incoming</c> (from the contact) or <c>outgoing</c> (from the team); may be null (start-conversation answers leave it out).</summary>
    [JsonPropertyName("message_type")]
    public string? MessageType { get; init; }

    /// <summary>True for private notes; null when the answer leaves it out.</summary>
    [JsonPropertyName("private")]
    public bool? Private { get; init; }

    /// <summary>When the message was created; may be null.</summary>
    [JsonPropertyName("created_at")]
    public DateTimeOffset? CreatedAt { get; init; }

    /// <summary>Who wrote the message; may be null.</summary>
    [JsonPropertyName("sender")]
    public ChatSender? Sender { get; init; }
}

/// <summary>Author of a message: a contact or a team member.</summary>
public record ChatSender
{
    /// <summary>Contact or agent id.</summary>
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Id { get; init; }

    /// <summary><c>Contact</c> or <c>User</c> (a team member); may be null.</summary>
    [JsonPropertyName("type")]
    public string? Type { get; init; }

    /// <summary>Sender name; may be null.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>Sender email; may be null.</summary>
    [JsonPropertyName("email")]
    public string? Email { get; init; }
}

/// <summary>Answer of <c>GET /v1/chat/conversations</c>.</summary>
public record ChatConversationList
{
    /// <summary>Conversations of the current page; may be null.</summary>
    [JsonPropertyName("conversations")]
    public IReadOnlyList<ChatConversation>? Conversations { get; init; }

    /// <summary>Paging details; may be null.</summary>
    [JsonPropertyName("meta")]
    public ChatPageMeta? Meta { get; init; }
}

/// <summary>Paging details of the conversation list.</summary>
public record ChatPageMeta
{
    /// <summary>Conversations on this page.</summary>
    [JsonPropertyName("count")]
    public int? Count { get; init; }

    /// <summary>All conversations that match the filters.</summary>
    [JsonPropertyName("total_count")]
    public int? TotalCount { get; init; }

    /// <summary>Current page number.</summary>
    [JsonPropertyName("page")]
    public int? Page { get; init; }

    /// <summary>Page size.</summary>
    [JsonPropertyName("per_page")]
    public int? PerPage { get; init; }
}

/// <summary>Answer of <c>GET /v1/chat/conversations/by_email</c>: the contact and their conversations, newest first.</summary>
public record ChatContactConversations
{
    /// <summary>The contact; may be null.</summary>
    [JsonPropertyName("contact")]
    public ChatContact? Contact { get; init; }

    /// <summary>The contact's conversations, newest first (without <see cref="ChatConversation.Contact"/>); may be null.</summary>
    [JsonPropertyName("conversations")]
    public IReadOnlyList<ChatConversation>? Conversations { get; init; }
}

/// <summary>A Bento Chat inbox.</summary>
public record ChatInbox
{
    /// <summary>Inbox id; pass it as <see cref="ChatStartConversationRequest.InboxId"/>.</summary>
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Id { get; init; }

    /// <summary>Inbox name; may be null.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>Channel class, such as <c>Channel::Email</c> or <c>Channel::WebWidget</c>; may be null.</summary>
    [JsonPropertyName("channel_type")]
    public string? ChannelType { get; init; }

    /// <summary>Inbox email address; null for non-email inboxes.</summary>
    [JsonPropertyName("email")]
    public string? Email { get; init; }

    /// <summary>Whether the greeting is on; may be null.</summary>
    [JsonPropertyName("greeting_enabled")]
    public bool? GreetingEnabled { get; init; }

    /// <summary>Greeting text; may be null.</summary>
    [JsonPropertyName("greeting_message")]
    public string? GreetingMessage { get; init; }

    /// <summary>Whether working hours are on; may be null.</summary>
    [JsonPropertyName("working_hours_enabled")]
    public bool? WorkingHoursEnabled { get; init; }

    /// <summary>Out-of-office text; may be null.</summary>
    [JsonPropertyName("out_of_office_message")]
    public string? OutOfOfficeMessage { get; init; }

    /// <summary>IANA time zone of the inbox; may be null.</summary>
    [JsonPropertyName("timezone")]
    public string? Timezone { get; init; }
}

/// <summary>Answer of <c>GET /v1/chat/inboxes</c>.</summary>
public record ChatInboxList
{
    /// <summary>True when the request succeeded; null when Bento leaves it out.</summary>
    [JsonPropertyName("success")]
    public bool? Success { get; init; }

    /// <summary>The site's inboxes; may be null.</summary>
    [JsonPropertyName("inboxes")]
    public IReadOnlyList<ChatInbox>? Inboxes { get; init; }
}

/// <summary>
/// Answer of the reply, start-conversation and note endpoints: the created message with conversation and contact summaries.
/// </summary>
public record ChatMessageResult
{
    /// <summary>True when the message was created; null when Bento leaves it out.</summary>
    [JsonPropertyName("success")]
    public bool? Success { get; init; }

    /// <summary>The created message or note; may be null. Start-conversation answers carry only id, content and created_at.</summary>
    [JsonPropertyName("message")]
    public ChatMessage? Message { get; init; }

    /// <summary>Conversation summary (id and status); may be null.</summary>
    [JsonPropertyName("conversation")]
    public ChatConversation? Conversation { get; init; }

    /// <summary>Contact summary (id, name, email); may be null.</summary>
    [JsonPropertyName("contact")]
    public ChatContact? Contact { get; init; }
}

/// <summary>Answer of <c>POST /v1/chat/conversations/:id/status</c>.</summary>
public record ChatStatusResult
{
    /// <summary>True when the status was updated; null when Bento leaves it out.</summary>
    [JsonPropertyName("success")]
    public bool? Success { get; init; }

    /// <summary>The updated conversation (id, status, contact, inbox, url); may be null.</summary>
    [JsonPropertyName("conversation")]
    public ChatConversation? Conversation { get; init; }
}
