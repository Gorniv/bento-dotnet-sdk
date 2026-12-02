using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <summary>
/// Bento Chat support threads (<see href="https://bentonow.com/docs/chat_api" />): list and read conversations, reply, start
/// conversations, add private notes and change status. The site needs Bento Chat enabled and connected. Conversation ids are
/// Chat display ids, the numbers in Chat conversation URLs. Call these endpoints from server-side code only.
/// Each call has a generic method that returns the raw <see cref="BentoResponse{T}"/> and a typed one that returns the model
/// and throws <see cref="BentoException"/> on failure.
/// </summary>
public interface IBentoChatService
{
    /// <summary>Lists conversations (<c>GET /v1/chat/conversations</c>), filtered by status, assignment, inbox and search text.</summary>
    /// <param name="query">Optional filters and page.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="System.ArgumentException">A filter value Bento does not accept.</exception>
    Task<BentoResponse<T>> ListConversationsAsync<T>(ChatConversationQuery? query = null, CancellationToken cancellationToken = default);

    /// <inheritdoc cref="ListConversationsAsync{T}"/>
    /// <exception cref="BentoException">The call failed.</exception>
    Task<ChatConversationList> ListConversationsAsync(ChatConversationQuery? query = null, CancellationToken cancellationToken = default);

    /// <summary>Gets one conversation with its recent messages (<c>GET /v1/chat/conversations/:id</c>).</summary>
    /// <param name="conversationId">Chat display id.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="System.ArgumentException">The id is empty.</exception>
    Task<BentoResponse<T>> GetConversationAsync<T>(string conversationId, CancellationToken cancellationToken = default);

    /// <inheritdoc cref="GetConversationAsync{T}"/>
    /// <exception cref="BentoException">The call failed.</exception>
    Task<ChatConversationDetails> GetConversationAsync(string conversationId, CancellationToken cancellationToken = default);

    /// <summary>Gets a contact and their conversations, newest first (<c>GET /v1/chat/conversations/by_email</c>).</summary>
    /// <param name="contactEmail">Email address of the contact.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="System.ArgumentException">The email is empty.</exception>
    Task<BentoResponse<T>> ListConversationsByEmailAsync<T>(string contactEmail, CancellationToken cancellationToken = default);

    /// <inheritdoc cref="ListConversationsByEmailAsync{T}"/>
    /// <exception cref="BentoException">The call failed.</exception>
    Task<ChatContactConversations> ListConversationsByEmailAsync(string contactEmail, CancellationToken cancellationToken = default);

    /// <summary>Lists the site's inboxes (<c>GET /v1/chat/inboxes</c>); use an inbox id to start a conversation.</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    Task<BentoResponse<T>> ListInboxesAsync<T>(CancellationToken cancellationToken = default);

    /// <inheritdoc cref="ListInboxesAsync{T}"/>
    /// <exception cref="BentoException">The call failed or Bento answered <c>success: false</c>.</exception>
    Task<ChatInboxList> ListInboxesAsync(CancellationToken cancellationToken = default);

    /// <summary>Sends a public reply to the customer in an existing conversation (<c>POST /v1/chat/conversations/:id/messages</c>).</summary>
    /// <param name="conversationId">Chat display id.</param>
    /// <param name="messageContent">Message body sent to the customer.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="System.ArgumentException">The id or the message is empty.</exception>
    Task<BentoResponse<T>> SendReplyAsync<T>(string conversationId, string messageContent, CancellationToken cancellationToken = default);

    /// <inheritdoc cref="SendReplyAsync{T}"/>
    /// <exception cref="BentoException">The call failed or Bento answered <c>success: false</c>.</exception>
    Task<ChatMessageResult> SendReplyAsync(string conversationId, string messageContent, CancellationToken cancellationToken = default);

    /// <summary>
    /// Starts or continues a conversation with a contact email (<c>POST /v1/chat/messages</c>). Get the inbox id from
    /// <see cref="ListInboxesAsync(CancellationToken)"/> first.
    /// </summary>
    /// <param name="request">Inbox, contact and message.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="System.ArgumentNullException">The request is null.</exception>
    /// <exception cref="System.ArgumentException">A required field is missing.</exception>
    Task<BentoResponse<T>> StartConversationAsync<T>(ChatStartConversationRequest request, CancellationToken cancellationToken = default);

    /// <inheritdoc cref="StartConversationAsync{T}"/>
    /// <exception cref="BentoException">The call failed or Bento answered <c>success: false</c>.</exception>
    Task<ChatMessageResult> StartConversationAsync(ChatStartConversationRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a private note to a conversation (<c>POST /v1/chat/conversations/:id/notes</c>); notes are not sent to the customer.
    /// </summary>
    /// <param name="conversationId">Chat display id.</param>
    /// <param name="content">Note body.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="System.ArgumentException">The id or the content is empty.</exception>
    Task<BentoResponse<T>> CreateNoteAsync<T>(string conversationId, string content, CancellationToken cancellationToken = default);

    /// <inheritdoc cref="CreateNoteAsync{T}"/>
    /// <exception cref="BentoException">The call failed or Bento answered <c>success: false</c>.</exception>
    Task<ChatMessageResult> CreateNoteAsync(string conversationId, string content, CancellationToken cancellationToken = default);

    /// <summary>
    /// Changes the status of a conversation (<c>POST /v1/chat/conversations/:id/status</c>): <c>resolved</c> closes a thread,
    /// <c>open</c> reopens it.
    /// </summary>
    /// <param name="conversationId">Chat display id.</param>
    /// <param name="status"><c>open</c>, <c>resolved</c>, <c>pending</c> or <c>snoozed</c> (see <see cref="ChatStatuses"/>).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="System.ArgumentException">The id is empty or the status is not one of the four.</exception>
    Task<BentoResponse<T>> UpdateStatusAsync<T>(string conversationId, string status, CancellationToken cancellationToken = default);

    /// <inheritdoc cref="UpdateStatusAsync{T}"/>
    /// <exception cref="BentoException">The call failed or Bento answered <c>success: false</c>.</exception>
    Task<ChatStatusResult> UpdateStatusAsync(string conversationId, string status, CancellationToken cancellationToken = default);
}
