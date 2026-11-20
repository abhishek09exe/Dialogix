using System.Net.Http.Json;
using Dialogix.Domain.Abstractions;
using Microsoft.Extensions.Options;

namespace Dialogix.Infrastructure.Ai;

public class OllamaAiAssistantService(HttpClient httpClient, IOptions<OllamaOptions> options) : IAiAssistantService
{
    private readonly OllamaOptions _options = options.Value;

    public Task<string> SummarizeConversationAsync(IReadOnlyList<ChatMessage> messages, CancellationToken ct) =>
        CallOllamaAsync(
            "You are a helpful assistant that summarizes chat conversations. Reply with a concise 2-3 sentence summary only — no preamble, no quotes.",
            $"Summarize this conversation:\n\n{FormatTranscript(messages)}",
            ct);

    public Task<string> SuggestReplyAsync(IReadOnlyList<ChatMessage> messages, CancellationToken ct) =>
        CallOllamaAsync(
            "You are a helpful assistant participating in a group chat. Suggest a single short, friendly, natural reply that continues the conversation. Reply with ONLY the suggested message text — no quotes, no explanation, no \"Here's a suggestion:\" preamble.",
            $"Given this conversation, suggest the next message:\n\n{FormatTranscript(messages)}",
            ct);

    private static string FormatTranscript(IReadOnlyList<ChatMessage> messages) =>
        string.Join('\n', messages.Select(m => $"{m.SenderDisplayName}: {m.Content}"));

    private async Task<string> CallOllamaAsync(string systemPrompt, string userPrompt, CancellationToken ct)
    {
        var request = new OllamaChatRequest(
            _options.Model,
            false,
            [
                new OllamaChatMessage("system", systemPrompt),
                new OllamaChatMessage("user", userPrompt)
            ]);

        var response = await httpClient.PostAsJsonAsync("/api/chat", request, ct);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<OllamaChatResponse>(cancellationToken: ct);
        return body?.Message.Content.Trim() ?? string.Empty;
    }

    private record OllamaChatRequest(string Model, bool Stream, OllamaChatMessage[] Messages);
    private record OllamaChatMessage(string Role, string Content);
    private record OllamaChatResponse(OllamaChatMessage Message);
}
