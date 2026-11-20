// Manual smoke test for the real-time chat layer: registers two users, creates a shared
// conversation, connects both as separate SignalR clients, has one send a message, and
// verifies the other actually receives it over the wire (through Redis, if configured).
// Reusable later to re-verify delivery once the API is scaled to multiple replicas in Kubernetes.
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR.Client;

// args[0] = base URL used for the REST calls and Client A's hub connection.
// args[1] (optional) = a second base URL for Client B's hub connection — pass a different
// port here to prove messages cross between two separate API processes via the Redis
// backplane, not just within one process's in-memory SignalR state.
var baseUrl = args.Length > 0 ? args[0] : "http://localhost:5123";
var baseUrlB = args.Length > 1 ? args[1] : baseUrl;
var http = new HttpClient { BaseAddress = new Uri(baseUrl) };
var suffix = Guid.NewGuid().ToString("N")[..8];

async Task<(Guid userId, string token)> RegisterAsync(string email, string displayName)
{
    var response = await http.PostAsJsonAsync("/api/auth/register", new { email, displayName, password = "SmokeTest123!" });
    response.EnsureSuccessStatusCode();
    var body = await response.Content.ReadFromJsonAsync<JsonElement>();
    return (body.GetProperty("userId").GetGuid(), body.GetProperty("accessToken").GetString()!);
}

Console.WriteLine("Registering two test users...");
var (userAId, tokenA) = await RegisterAsync($"smoke-a-{suffix}@dialogix.local", "Smoke Test A");
var (userBId, tokenB) = await RegisterAsync($"smoke-b-{suffix}@dialogix.local", "Smoke Test B");
Console.WriteLine($"  User A: {userAId}");
Console.WriteLine($"  User B: {userBId}");

Console.WriteLine("Creating a shared conversation (as User A)...");
http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", tokenA);
var createResponse = await http.PostAsJsonAsync("/api/conversations", new
{
    title = "Smoke Test Conversation",
    isDirect = true,
    memberUserIds = new[] { userBId }
});
createResponse.EnsureSuccessStatusCode();
var conversation = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
var conversationId = conversation.GetProperty("id").GetGuid();
Console.WriteLine($"  Conversation: {conversationId}");

HubConnection BuildConnection(string hubUrl, string token) => new HubConnectionBuilder()
    .WithUrl(hubUrl, options => options.AccessTokenProvider = () => Task.FromResult<string?>(token))
    .WithAutomaticReconnect()
    .Build();

var connectionA = BuildConnection($"{baseUrl}/hubs/chat", tokenA);
var connectionB = BuildConnection($"{baseUrlB}/hubs/chat", tokenB);

var messageReceivedByB = new TaskCompletionSource<string>();
connectionB.On<object>("ReceiveMessage", payload =>
{
    var json = JsonSerializer.Serialize(payload);
    using var doc = JsonDocument.Parse(json);
    messageReceivedByB.TrySetResult(doc.RootElement.GetProperty("content").GetString() ?? "");
});

Console.WriteLine("Connecting both SignalR clients...");
Console.WriteLine($"  Client A -> {baseUrl}/hubs/chat");
Console.WriteLine($"  Client B -> {baseUrlB}/hubs/chat");
await connectionA.StartAsync();
await connectionB.StartAsync();

await connectionA.InvokeAsync("JoinConversation", conversationId);
await connectionB.InvokeAsync("JoinConversation", conversationId);
Console.WriteLine("  Both clients joined the conversation group.");

const string testMessage = "Hello from the SignalR smoke test!";
Console.WriteLine($"User A sending message: \"{testMessage}\"");
await connectionA.InvokeAsync("SendMessage", conversationId, testMessage);

var completed = await Task.WhenAny(messageReceivedByB.Task, Task.Delay(TimeSpan.FromSeconds(10)));

await connectionA.DisposeAsync();
await connectionB.DisposeAsync();

if (completed == messageReceivedByB.Task && messageReceivedByB.Task.Result == testMessage)
{
    Console.WriteLine("PASS: User B received the message in real time.");
    return 0;
}

Console.WriteLine("FAIL: User B did not receive the expected message within 10 seconds.");
return 1;
