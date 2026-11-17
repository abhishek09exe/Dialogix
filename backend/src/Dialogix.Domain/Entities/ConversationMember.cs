namespace Dialogix.Domain.Entities;

public enum ConversationRole
{
    Member = 0,
    Admin = 1
}

// Join entity for the many-to-many relationship between User and Conversation.
// Modeled explicitly (instead of a plain EF many-to-many) so we can attach
// extra data to the membership itself, like role and join timestamp.
public class ConversationMember
{
    public Guid ConversationId { get; set; }
    public Conversation Conversation { get; set; } = null!;

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public ConversationRole Role { get; set; } = ConversationRole.Member;
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
}
