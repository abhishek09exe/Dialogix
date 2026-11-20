namespace Dialogix.Domain.Abstractions;

// A fixed, well-known identity for the AI assistant pseudo-user — seeded once at startup
// (see Program.cs) so it always has the same Id across restarts, letting conversations
// reference it the same way they reference any other member.
public static class AiAssistant
{
    public static readonly Guid UserId = Guid.Parse("00000000-0000-0000-0000-0000000000a1");
    public const string Email = "assistant@dialogix.local";
    public const string DisplayName = "Dialogix Assistant";
}
