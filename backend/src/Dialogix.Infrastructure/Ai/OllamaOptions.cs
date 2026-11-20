namespace Dialogix.Infrastructure.Ai;

// Not a secret — Ollama runs locally with no authentication — so this lives in
// appsettings.json rather than User Secrets, unlike the DB connection string / JWT key.
public class OllamaOptions
{
    public const string SectionName = "Ollama";

    public string BaseUrl { get; set; } = "http://localhost:11434";
    public string Model { get; set; } = "llama3.2:3b";
}
