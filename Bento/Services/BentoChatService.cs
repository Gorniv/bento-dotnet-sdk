using System;
using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <inheritdoc />
public class BentoChatService : IBentoChatService
{
    private readonly IBentoClient _client;

    /// <summary>Creates the service.</summary>
    /// <param name="client">The Bento client for API communication.</param>
    /// <exception cref="ArgumentNullException">The client is null.</exception>
    public BentoChatService(IBentoClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> ListConversationsAsync<T>(ChatConversationQuery? query = null, CancellationToken cancellationToken = default)
    {
        query?.Validate();
        return _client.GetAsync<T>("chat/conversations", query, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ChatConversationList> ListConversationsAsync(ChatConversationQuery? query = null, CancellationToken cancellationToken = default)
    {
        var response = await ListConversationsAsync<ChatConversationList>(query, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("List chat conversations");
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> GetConversationAsync<T>(string conversationId, CancellationToken cancellationToken = default) =>
        _client.GetAsync<T>(ConversationPath(conversationId), null, cancellationToken);

    /// <inheritdoc />
    public async Task<ChatConversationDetails> GetConversationAsync(string conversationId, CancellationToken cancellationToken = default)
    {
        var response = await GetConversationAsync<ChatConversationDetails>(conversationId, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Get chat conversation");
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> ListConversationsByEmailAsync<T>(string contactEmail, CancellationToken cancellationToken = default)
    {
        Required(contactEmail, nameof(contactEmail));
        return _client.GetAsync<T>("chat/conversations/by_email", new { contact_email = contactEmail }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ChatContactConversations> ListConversationsByEmailAsync(string contactEmail, CancellationToken cancellationToken = default)
    {
        var response = await ListConversationsByEmailAsync<ChatContactConversations>(contactEmail, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("List chat conversations by email");
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> ListInboxesAsync<T>(CancellationToken cancellationToken = default) =>
        _client.GetAsync<T>("chat/inboxes", null, cancellationToken);

    /// <inheritdoc />
    public async Task<ChatInboxList> ListInboxesAsync(CancellationToken cancellationToken = default)
    {
        var response = await ListInboxesAsync<ChatInboxList>(cancellationToken).ConfigureAwait(false);
        return Checked(response, data => data.Success, "List chat inboxes");
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> SendReplyAsync<T>(string conversationId, string messageContent, CancellationToken cancellationToken = default)
    {
        var path = ConversationPath(conversationId) + "/messages";
        Required(messageContent, nameof(messageContent));
        return _client.PostAsync<T>(path, new { message_content = messageContent }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ChatMessageResult> SendReplyAsync(string conversationId, string messageContent, CancellationToken cancellationToken = default)
    {
        var response = await SendReplyAsync<ChatMessageResult>(conversationId, messageContent, cancellationToken).ConfigureAwait(false);
        return Checked(response, data => data.Success, "Send chat reply");
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> StartConversationAsync<T>(ChatStartConversationRequest request, CancellationToken cancellationToken = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        request.Validate();
        return _client.PostAsync<T>("chat/messages", request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ChatMessageResult> StartConversationAsync(ChatStartConversationRequest request, CancellationToken cancellationToken = default)
    {
        var response = await StartConversationAsync<ChatMessageResult>(request, cancellationToken).ConfigureAwait(false);
        return Checked(response, data => data.Success, "Start chat conversation");
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> CreateNoteAsync<T>(string conversationId, string content, CancellationToken cancellationToken = default)
    {
        var path = ConversationPath(conversationId) + "/notes";
        Required(content, nameof(content));
        return _client.PostAsync<T>(path, new { content }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ChatMessageResult> CreateNoteAsync(string conversationId, string content, CancellationToken cancellationToken = default)
    {
        var response = await CreateNoteAsync<ChatMessageResult>(conversationId, content, cancellationToken).ConfigureAwait(false);
        return Checked(response, data => data.Success, "Create chat note");
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> UpdateStatusAsync<T>(string conversationId, string status, CancellationToken cancellationToken = default)
    {
        var path = ConversationPath(conversationId) + "/status";
        if (status == null) throw new ArgumentNullException(nameof(status));
        if (Array.IndexOf(ChatStatuses.Settable, status) < 0)
            throw new ArgumentException("Status must be one of: " + string.Join(", ", ChatStatuses.Settable) + ".", nameof(status));
        return _client.PostAsync<T>(path, new { status }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ChatStatusResult> UpdateStatusAsync(string conversationId, string status, CancellationToken cancellationToken = default)
    {
        var response = await UpdateStatusAsync<ChatStatusResult>(conversationId, status, cancellationToken).ConfigureAwait(false);
        return Checked(response, data => data.Success, "Update chat conversation status");
    }

    private static string ConversationPath(string conversationId)
    {
        Required(conversationId, nameof(conversationId));
        return "chat/conversations/" + Uri.EscapeDataString(conversationId);
    }

    private static void Required(string value, string name)
    {
        if (value == null) throw new ArgumentNullException(name);
        if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("Value cannot be empty.", name);
    }

    /// <summary>The data of a chat answer; a 2xx answer with <c>success: false</c> is a failure too.</summary>
    private static T Checked<T>(BentoResponse<T> response, Func<T, bool?> success, string operation)
    {
        var data = response.GetDataOrThrow(operation);
        if (success(data) == false)
        {
            throw new BentoException($"{operation} failed (HTTP {(int)response.StatusCode}): {response.RawContent}", response.StatusCode);
        }

        return data;
    }
}
