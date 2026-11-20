namespace Dialogix.Domain.Abstractions;

// Domain-level result shape, independent of any API DTO — both the REST controller and
// the SignalR hub map this to their own response/payload shape as needed.
public record ChatMessage(Guid Id, Guid ConversationId, Guid SenderId, string SenderDisplayName, string Content, DateTime SentAt, bool IsFlaggedToxic);

// Shared by MessagesController (REST) and ChatHub (SignalR) so "is this user allowed to
// post/read here" and "how a message gets saved" exist in exactly one place.
public interface IMessageService
{
    Task<bool> IsMemberAsync(Guid conversationId, Guid userId, CancellationToken ct);
    Task<List<ChatMessage>> GetMessagesAsync(Guid conversationId, CancellationToken ct);
    Task<ChatMessage> SendMessageAsync(Guid conversationId, Guid senderId, string content, CancellationToken ct);
}
