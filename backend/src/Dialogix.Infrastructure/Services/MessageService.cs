using Dialogix.Domain.Abstractions;
using Dialogix.Domain.Entities;
using Dialogix.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dialogix.Infrastructure.Services;

public class MessageService(DialogixDbContext db, IToxicityClassifier toxicityClassifier) : IMessageService
{
    public Task<bool> IsMemberAsync(Guid conversationId, Guid userId, CancellationToken ct) =>
        db.ConversationMembers.AnyAsync(cm => cm.ConversationId == conversationId && cm.UserId == userId, ct);

    public async Task<List<ChatMessage>> GetMessagesAsync(Guid conversationId, CancellationToken ct) =>
        await db.Messages
            .Where(m => m.ConversationId == conversationId)
            .OrderBy(m => m.SentAt)
            .Select(m => new ChatMessage(m.Id, m.ConversationId, m.SenderId, m.Sender.DisplayName, m.Content, m.SentAt, m.IsFlaggedToxic ?? false))
            .ToListAsync(ct);

    public async Task<ChatMessage> SendMessageAsync(Guid conversationId, Guid senderId, string content, CancellationToken ct)
    {
        // Scored synchronously before saving so the flag is set in the very same insert,
        // rather than updating the row again afterward.
        var isToxic = toxicityClassifier.IsToxic(content);

        var message = new Message
        {
            ConversationId = conversationId,
            SenderId = senderId,
            Content = content,
            IsFlaggedToxic = isToxic
        };
        db.Messages.Add(message);
        await db.SaveChangesAsync(ct);

        var sender = await db.Users.FindAsync([senderId], ct);
        return new ChatMessage(message.Id, conversationId, senderId, sender!.DisplayName, message.Content, message.SentAt, isToxic);
    }
}
