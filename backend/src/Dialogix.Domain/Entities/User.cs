namespace Dialogix.Domain.Entities;

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;

    // Marks the special "AI assistant" pseudo-user that can be invited into conversations.
    public bool IsAiAssistant { get; set; } = false;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ConversationMember> ConversationMemberships { get; set; } = [];
    public ICollection<Message> Messages { get; set; } = [];
}
