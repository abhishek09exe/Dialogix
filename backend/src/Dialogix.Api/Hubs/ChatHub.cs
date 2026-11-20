using Dialogix.Api.Extensions;
using Dialogix.Domain.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Dialogix.Api.Hubs;

// [Authorize] on a Hub works the same way as on a controller: SignalR rejects the connection
// (or the specific invocation, depending on transport) unless the JWT bearer handler already
// validated the caller — see Program.cs for the extra wiring JWT+SignalR needs.
[Authorize]
public class ChatHub(IMessageService messageService) : Hub
{
    // Client calls this once after connecting, to subscribe to a specific conversation's
    // group. Without this membership check, anyone with a valid token (for ANY account)
    // could join ANY conversation's group just by guessing its id.
    public async Task JoinConversation(Guid conversationId)
    {
        var userId = Context.User!.GetUserId();
        if (!await messageService.IsMemberAsync(conversationId, userId, Context.ConnectionAborted))
        {
            throw new HubException("You are not a member of this conversation.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, ChatGroups.ForConversation(conversationId));
    }

    public async Task SendMessage(Guid conversationId, string content)
    {
        var userId = Context.User!.GetUserId();
        if (!await messageService.IsMemberAsync(conversationId, userId, Context.ConnectionAborted))
        {
            throw new HubException("You are not a member of this conversation.");
        }

        var message = await messageService.SendMessageAsync(conversationId, userId, content, Context.ConnectionAborted);

        // Broadcasts to every connection that previously joined this conversation's group —
        // including the sender's own other tabs/devices, and (via the Redis backplane) every
        // other server instance's connections too, not just this process's.
        await Clients.Group(ChatGroups.ForConversation(conversationId)).SendAsync("ReceiveMessage", message, Context.ConnectionAborted);
    }
}
