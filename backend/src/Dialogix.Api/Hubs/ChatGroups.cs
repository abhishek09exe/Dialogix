namespace Dialogix.Api.Hubs;

// Shared SignalR group-naming convention — used both by ChatHub itself (join/send) and by
// any other part of the API (e.g. AiController) that needs to broadcast into an existing
// conversation's group from outside a Hub method, via IHubContext<ChatHub>.
public static class ChatGroups
{
    public static string ForConversation(Guid conversationId) => $"conversation-{conversationId}";
}
