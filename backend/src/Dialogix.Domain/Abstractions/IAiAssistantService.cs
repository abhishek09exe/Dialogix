namespace Dialogix.Domain.Abstractions;

// Contract only — no HTTP/Ollama-specific types here, so Domain stays free of that
// dependency. The actual implementation (talking to Ollama) lives in Infrastructure.
public interface IAiAssistantService
{
    Task<string> SummarizeConversationAsync(IReadOnlyList<ChatMessage> messages, CancellationToken ct);
    Task<string> SuggestReplyAsync(IReadOnlyList<ChatMessage> messages, CancellationToken ct);
}
