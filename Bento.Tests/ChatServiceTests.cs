using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Bento.Models;
using Bento.Services;
using Xunit;

namespace Bento.Tests;

public sealed class ChatServiceTests
{
    // Response examples copied from https://bentonow.com/docs/chat_api.
    private const string ConversationsJson = """
        {
          "conversations": [
            {
              "id": 123,
              "contact": { "id": 789, "name": "Customer Example", "email": "customer@example.com", "phone_number": null },
              "inbox": { "id": 77, "name": "Support", "inbox_type": "Email" },
              "assignee": null,
              "status": "open",
              "created_at": "2026-08-10T14:22:01.000Z",
              "last_activity_at": "2026-08-11T09:14:33.000Z",
              "last_message": "Can I get a refund for order #1842?",
              "url": "https://chat.bentonow.com/app/accounts/1/conversations/123"
            }
          ],
          "meta": { "count": 1, "total_count": 1, "page": 1, "per_page": 25 }
        }
        """;

    private const string ConversationJson = """
        {
          "id": 123,
          "contact": { "id": 789, "name": "Customer Example", "email": "customer@example.com", "phone_number": null },
          "inbox": { "id": 77, "name": "Support", "inbox_type": "Email" },
          "assignee": { "id": 12, "name": "Support Agent", "email": "agent@example.com" },
          "status": "open",
          "created_at": "2026-08-10T14:22:01.000Z",
          "last_activity_at": "2026-08-11T09:14:33.000Z",
          "last_message": "Thanks for writing in. I can help with that.",
          "url": "https://chat.bentonow.com/app/accounts/1/conversations/123",
          "messages": [
            {
              "id": 1001,
              "content": "Can I get a refund for order #1842?",
              "message_type": "incoming",
              "private": false,
              "created_at": "2026-08-10T14:22:01.000Z",
              "sender": { "id": 789, "type": "Contact", "name": "Customer Example", "email": "customer@example.com" }
            },
            {
              "id": 1002,
              "content": "Thanks for writing in. I can help with that.",
              "message_type": "outgoing",
              "private": false,
              "created_at": "2026-08-11T09:14:33.000Z",
              "sender": { "id": 12, "type": "User", "name": "Support Agent", "email": "agent@example.com" }
            }
          ]
        }
        """;

    private const string ByEmailJson = """
        {
          "contact": { "id": 789, "name": "Customer Example", "email": "customer@example.com", "phone_number": null },
          "conversations": [
            {
              "id": 123,
              "inbox": { "id": 77, "name": "Support", "inbox_type": "Email" },
              "status": "open",
              "created_at": "2026-08-10T14:22:01.000Z",
              "last_activity_at": "2026-08-11T09:14:33.000Z",
              "messages_count": 2,
              "last_message": "Thanks for writing in. I can help with that.",
              "url": "https://chat.bentonow.com/app/accounts/1/conversations/123"
            }
          ]
        }
        """;

    private const string InboxesJson = """
        {
          "success": true,
          "inboxes": [
            {
              "id": 77, "name": "Support", "channel_type": "Channel::Email", "email": "support@example.com",
              "greeting_enabled": true, "greeting_message": "Hello! How can we help you?", "working_hours_enabled": false,
              "out_of_office_message": null, "timezone": "America/New_York"
            },
            {
              "id": 78, "name": "Website Chat", "channel_type": "Channel::WebWidget", "email": null,
              "greeting_enabled": true, "greeting_message": "Welcome! How can we assist you?", "working_hours_enabled": false,
              "out_of_office_message": null, "timezone": "America/New_York"
            }
          ]
        }
        """;

    private const string ReplyJson = """
        {
          "success": true,
          "message": {
            "id": 1002,
            "content": "Thanks for writing in. I can help with that.",
            "message_type": "outgoing",
            "private": false,
            "created_at": "2026-08-11T09:14:33.000Z",
            "sender": { "id": 12, "type": "User", "name": "Support Agent", "email": "agent@example.com" }
          },
          "conversation": { "id": 123, "status": "open" },
          "contact": { "id": 789, "name": "Customer Example", "email": "customer@example.com" }
        }
        """;

    private const string StartJson = """
        {
          "success": true,
          "message": { "id": 1001, "content": "Hi. How can we help?", "created_at": "2026-08-12T01:30:00.000Z" },
          "conversation": { "id": 123, "status": "open" },
          "contact": { "id": 789, "name": "Customer Example", "email": "customer@example.com" }
        }
        """;

    private const string NoteJson = """
        {
          "success": true,
          "message": {
            "id": 1003,
            "content": "Customer asked about refund timing. Check Shopify before replying.",
            "message_type": "outgoing",
            "private": true,
            "created_at": "2026-08-11T09:20:00.000Z",
            "sender": { "id": 12, "type": "User", "name": "Support Agent", "email": "agent@example.com" }
          },
          "conversation": { "id": 123, "status": "open" },
          "contact": { "id": 789, "name": "Customer Example", "email": "customer@example.com" }
        }
        """;

    private const string StatusJson = """
        {
          "success": true,
          "conversation": {
            "id": 123,
            "status": "resolved",
            "contact": { "id": 789, "name": "Customer Example", "email": "customer@example.com" },
            "inbox": { "id": 55, "name": "Support", "inbox_type": "Channel::Email" },
            "url": "https://chat.bentonow.com/app/accounts/1/conversations/123"
          }
        }
        """;

    private static BentoChatService Service(FakeBento bento) => new(bento.Client());

    private static void AssertJson(string expected, string? actual)
    {
        var expectedNode = JsonNode.Parse(expected);
        var actualNode = JsonNode.Parse(actual ?? "null");
        Assert.True(JsonNode.DeepEquals(expectedNode, actualNode), $"Expected {expectedNode?.ToJsonString()}, got {actualNode?.ToJsonString()}");
    }

    [Fact]
    public void Constructor_requires_a_client()
    {
        Assert.Throws<ArgumentNullException>(() => new BentoChatService(null!));
    }

    [Fact]
    public async Task List_conversations_sends_filters_and_parses_the_page()
    {
        var bento = new FakeBento().Returns(ConversationsJson);

        var list = await Service(bento).ListConversationsAsync(new ChatConversationQuery
        {
            Status = ChatStatuses.Open,
            AssigneeType = ChatAssigneeTypes.Unassigned,
            InboxId = "77",
            Query = "refund #1842",
            Page = 1
        });

        Assert.Equal(HttpMethod.Get, bento.Last.Method);
        Assert.Equal("chat/conversations?status=open&assignee_type=unassigned&inbox_id=77&q=refund%20%231842&page=1&site_uuid=site-1",
            bento.Last.Path);
        Assert.Null(bento.Last.Body);

        var conversation = Assert.Single(list.Conversations!);
        Assert.Equal("123", conversation.Id);
        Assert.Equal("789", conversation.Contact!.Id);
        Assert.Equal("customer@example.com", conversation.Contact.Email);
        Assert.Null(conversation.Contact.PhoneNumber);
        Assert.Equal("77", conversation.Inbox!.Id);
        Assert.Equal("Email", conversation.Inbox.InboxType);
        Assert.Null(conversation.Assignee);
        Assert.Equal(ChatStatuses.Open, conversation.Status);
        Assert.Equal(new DateTimeOffset(2026, 8, 11, 9, 14, 33, TimeSpan.Zero), conversation.LastActivityAt);
        Assert.Equal("Can I get a refund for order #1842?", conversation.LastMessage);
        Assert.Equal("https://chat.bentonow.com/app/accounts/1/conversations/123", conversation.Url);
        Assert.Equal(1, list.Meta!.Count);
        Assert.Equal(1, list.Meta.TotalCount);
        Assert.Equal(1, list.Meta.Page);
        Assert.Equal(25, list.Meta.PerPage);
    }

    [Fact]
    public async Task List_conversations_without_filters_sends_only_site_uuid()
    {
        var bento = new FakeBento().Returns(ConversationsJson);

        var response = await Service(bento).ListConversationsAsync<JsonElement>();

        Assert.True(response.Success);
        Assert.Equal("chat/conversations?site_uuid=site-1", bento.Last.Path);
        Assert.Equal(123, response.Data.GetProperty("conversations")[0].GetProperty("id").GetInt32());
    }

    [Theory]
    [InlineData("closed", null, null)]
    [InlineData(null, "nobody", null)]
    [InlineData(null, null, 0)]
    public async Task List_conversations_rejects_undocumented_filters(string? status, string? assigneeType, int? page)
    {
        var bento = new FakeBento();
        var query = new ChatConversationQuery { Status = status, AssigneeType = assigneeType, Page = page };

        await Assert.ThrowsAsync<ArgumentException>(() => Service(bento).ListConversationsAsync(query));
        Assert.Empty(bento.Requests);
    }

    [Fact]
    public async Task Get_conversation_escapes_the_id_and_parses_messages()
    {
        var bento = new FakeBento().Returns(ConversationJson);
        var chat = Service(bento);

        var conversation = await chat.GetConversationAsync("123");

        Assert.Equal(HttpMethod.Get, bento.Last.Method);
        Assert.Equal("chat/conversations/123?site_uuid=site-1", bento.Last.Path);
        Assert.Equal("123", conversation.Id);
        Assert.Equal("Support Agent", conversation.Assignee!.Name);
        Assert.Equal("agent@example.com", conversation.Assignee.Email);
        Assert.Equal(2, conversation.Messages!.Count);
        var incoming = conversation.Messages[0];
        Assert.Equal("1001", incoming.Id);
        Assert.Equal("incoming", incoming.MessageType);
        Assert.False(incoming.Private);
        Assert.Equal(new DateTimeOffset(2026, 8, 10, 14, 22, 1, TimeSpan.Zero), incoming.CreatedAt);
        Assert.Equal("Contact", incoming.Sender!.Type);
        Assert.Equal("789", incoming.Sender.Id);
        Assert.Equal("User", conversation.Messages[1].Sender!.Type);

        await chat.GetConversationAsync<JsonElement>("12 3");
        Assert.Equal("chat/conversations/12%203?site_uuid=site-1", bento.Last.Path);
    }

    [Fact]
    public async Task List_conversations_by_email_escapes_the_email_once()
    {
        var bento = new FakeBento().Returns(ByEmailJson);

        var result = await Service(bento).ListConversationsByEmailAsync("customer+vip@example.com");

        Assert.Equal(HttpMethod.Get, bento.Last.Method);
        Assert.Equal("chat/conversations/by_email?contact_email=customer%2Bvip%40example.com&site_uuid=site-1", bento.Last.Path);
        Assert.Equal("789", result.Contact!.Id);
        Assert.Equal("Customer Example", result.Contact.Name);
        var conversation = Assert.Single(result.Conversations!);
        Assert.Equal("123", conversation.Id);
        Assert.Null(conversation.Contact);
        Assert.Equal(2, conversation.MessagesCount);
    }

    [Fact]
    public async Task List_inboxes_parses_inboxes()
    {
        var bento = new FakeBento().Returns(InboxesJson);

        var result = await Service(bento).ListInboxesAsync();

        Assert.Equal(HttpMethod.Get, bento.Last.Method);
        Assert.Equal("chat/inboxes?site_uuid=site-1", bento.Last.Path);
        Assert.True(result.Success);
        Assert.Equal(2, result.Inboxes!.Count);
        var email = result.Inboxes[0];
        Assert.Equal("77", email.Id);
        Assert.Equal("Channel::Email", email.ChannelType);
        Assert.Equal("support@example.com", email.Email);
        Assert.True(email.GreetingEnabled);
        Assert.Equal("Hello! How can we help you?", email.GreetingMessage);
        Assert.False(email.WorkingHoursEnabled);
        Assert.Null(email.OutOfOfficeMessage);
        Assert.Equal("America/New_York", email.Timezone);
        Assert.Equal("Channel::WebWidget", result.Inboxes[1].ChannelType);
        Assert.Null(result.Inboxes[1].Email);
    }

    [Fact]
    public async Task Send_reply_posts_message_content()
    {
        var bento = new FakeBento().Returns(ReplyJson);

        var result = await Service(bento).SendReplyAsync("123", "Thanks for writing in. I can help with that.");

        Assert.Equal(HttpMethod.Post, bento.Last.Method);
        Assert.Equal("chat/conversations/123/messages?site_uuid=site-1", bento.Last.Path);
        AssertJson("""{"message_content":"Thanks for writing in. I can help with that.","site_uuid":"site-1"}""", bento.Last.Body);
        Assert.True(result.Success);
        Assert.Equal("1002", result.Message!.Id);
        Assert.Equal("outgoing", result.Message.MessageType);
        Assert.False(result.Message.Private);
        Assert.Equal("Support Agent", result.Message.Sender!.Name);
        Assert.Equal("123", result.Conversation!.Id);
        Assert.Equal("open", result.Conversation.Status);
        Assert.Equal("customer@example.com", result.Contact!.Email);
    }

    [Fact]
    public async Task Start_conversation_posts_the_request()
    {
        var bento = new FakeBento().Returns(StartJson);

        var result = await Service(bento).StartConversationAsync(new ChatStartConversationRequest
        {
            InboxId = "77",
            ContactEmail = "customer@example.com",
            ContactName = "Customer Example",
            MessageContent = "Hi. How can we help?",
            MailSubject = "Support request"
        });

        Assert.Equal(HttpMethod.Post, bento.Last.Method);
        Assert.Equal("chat/messages?site_uuid=site-1", bento.Last.Path);
        AssertJson("""
            {
              "inbox_id": "77",
              "contact_email": "customer@example.com",
              "message_content": "Hi. How can we help?",
              "contact_name": "Customer Example",
              "mail_subject": "Support request",
              "site_uuid": "site-1"
            }
            """, bento.Last.Body);
        Assert.Equal("1001", result.Message!.Id);
        Assert.Equal("Hi. How can we help?", result.Message.Content);
        Assert.Null(result.Message.Private);
        Assert.Null(result.Message.Sender);
        Assert.Equal("123", result.Conversation!.Id);
        Assert.Equal("789", result.Contact!.Id);
    }

    [Fact]
    public async Task Start_conversation_leaves_out_optional_fields()
    {
        var bento = new FakeBento().Returns(StartJson);

        await Service(bento).StartConversationAsync<JsonElement>(new ChatStartConversationRequest
        {
            InboxId = "77",
            ContactEmail = "customer@example.com",
            MessageContent = "Hi."
        });

        AssertJson("""{"inbox_id":"77","contact_email":"customer@example.com","message_content":"Hi.","site_uuid":"site-1"}""", bento.Last.Body);
    }

    [Fact]
    public async Task Create_note_posts_content()
    {
        var bento = new FakeBento().Returns(NoteJson);

        var result = await Service(bento).CreateNoteAsync("123", "Customer asked about refund timing. Check Shopify before replying.");

        Assert.Equal(HttpMethod.Post, bento.Last.Method);
        Assert.Equal("chat/conversations/123/notes?site_uuid=site-1", bento.Last.Path);
        AssertJson("""{"content":"Customer asked about refund timing. Check Shopify before replying.","site_uuid":"site-1"}""", bento.Last.Body);
        Assert.True(result.Message!.Private);
        Assert.Equal("1003", result.Message.Id);
    }

    [Fact]
    public async Task Update_status_posts_status_and_parses_the_conversation()
    {
        var bento = new FakeBento().Returns(StatusJson);

        var result = await Service(bento).UpdateStatusAsync("123", ChatStatuses.Resolved);

        Assert.Equal(HttpMethod.Post, bento.Last.Method);
        Assert.Equal("chat/conversations/123/status?site_uuid=site-1", bento.Last.Path);
        AssertJson("""{"status":"resolved","site_uuid":"site-1"}""", bento.Last.Body);
        Assert.True(result.Success);
        Assert.Equal("123", result.Conversation!.Id);
        Assert.Equal("resolved", result.Conversation.Status);
        Assert.Equal("Channel::Email", result.Conversation.Inbox!.InboxType);
        Assert.Equal("55", result.Conversation.Inbox.Id);
        Assert.Equal("customer@example.com", result.Conversation.Contact!.Email);
        Assert.Equal("https://chat.bentonow.com/app/accounts/1/conversations/123", result.Conversation.Url);
    }

    [Fact]
    public async Task Inputs_are_checked_before_sending()
    {
        var bento = new FakeBento();
        var chat = Service(bento);

        await Assert.ThrowsAsync<ArgumentNullException>(() => chat.GetConversationAsync(null!));
        await Assert.ThrowsAsync<ArgumentException>(() => chat.GetConversationAsync(" "));
        await Assert.ThrowsAsync<ArgumentException>(() => chat.ListConversationsByEmailAsync(""));
        await Assert.ThrowsAsync<ArgumentException>(() => chat.SendReplyAsync("123", ""));
        await Assert.ThrowsAsync<ArgumentException>(() => chat.SendReplyAsync("", "Hi"));
        await Assert.ThrowsAsync<ArgumentException>(() => chat.CreateNoteAsync("123", " "));
        await Assert.ThrowsAsync<ArgumentException>(() => chat.UpdateStatusAsync("123", ChatStatuses.All));
        await Assert.ThrowsAsync<ArgumentException>(() => chat.UpdateStatusAsync("123", "Resolved"));
        await Assert.ThrowsAsync<ArgumentNullException>(() => chat.UpdateStatusAsync("123", null!));
        await Assert.ThrowsAsync<ArgumentNullException>(() => chat.StartConversationAsync(null!));
        await Assert.ThrowsAsync<ArgumentException>(() => chat.StartConversationAsync(
            new ChatStartConversationRequest { ContactEmail = "a@b.com", MessageContent = "Hi" }));
        await Assert.ThrowsAsync<ArgumentException>(() => chat.StartConversationAsync(
            new ChatStartConversationRequest { InboxId = "77", MessageContent = "Hi" }));
        await Assert.ThrowsAsync<ArgumentException>(() => chat.StartConversationAsync(
            new ChatStartConversationRequest { InboxId = "77", ContactEmail = "a@b.com" }));

        Assert.Empty(bento.Requests);
    }

    [Fact]
    public async Task Typed_methods_throw_bento_exception_on_http_failure()
    {
        var bento = new FakeBento().Returns("""{"error":"Conversation not found"}""", HttpStatusCode.NotFound);

        var error = await Assert.ThrowsAsync<BentoException>(() => Service(bento).GetConversationAsync("999"));

        Assert.Equal(HttpStatusCode.NotFound, error.StatusCode);
        Assert.Contains("Conversation not found", error.Message);
    }

    [Fact]
    public async Task Typed_methods_throw_when_bento_answers_success_false()
    {
        var bento = new FakeBento().Returns("""{"success":false,"error":"Chat is not connected"}""");

        var error = await Assert.ThrowsAsync<BentoException>(() => Service(bento).SendReplyAsync("123", "Hi"));

        Assert.Contains("Chat is not connected", error.Message);
    }

    [Fact]
    public async Task Generic_methods_return_failures_without_throwing()
    {
        var bento = new FakeBento().Returns("""{"error":"Bento Chat is not enabled"}""", HttpStatusCode.Forbidden);

        var response = await Service(bento).ListInboxesAsync<JsonElement>();

        Assert.False(response.Success);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("not enabled", response.Error);
    }
}
