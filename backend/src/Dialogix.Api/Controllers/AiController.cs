using Dialogix.Api.Contracts.Messages;
using Dialogix.Api.Extensions;
using Dialogix.Api.Hubs;
using Dialogix.Domain.Abstractions;
using Dialogix.Domain.Entities;
using Dialogix.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace Dialogix.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/conversations/{conversationId:guid}")]
public class AiController(
    DialogixDbContext db,
    IMessageService messageService,
    IAiAssistantService aiAssistantService,
    IHubContext<ChatHub> hubContext) : ControllerBase
{
    [HttpPost("assistant")]
    public async Task<IActionResult> InviteAssistant(Guid conversationId, CancellationToken ct)
    {
        if (!await messageService.IsMemberAsync(conversationId, User.GetUserId(), ct))
        {
            return Forbid();
        }

        var alreadyInvited = await messageService.IsMemberAsync(conversationId, AiAssistant.UserId, ct);
        if (!alreadyInvited)
        {
            db.ConversationMembers.Add(new ConversationMember
            {
                ConversationId = conversationId,
                UserId = AiAssistant.UserId,
                Role = ConversationRole.Member
            });
            await db.SaveChangesAsync(ct);
        }

        return NoContent();
    }

    [HttpPost("ai/summarize")]
    public Task<ActionResult<MessageResponse>> Summarize(Guid conversationId, CancellationToken ct) =>
        RespondAsAssistant(conversationId, aiAssistantService.SummarizeConversationAsync, ct);

    [HttpPost("ai/suggest-reply")]
    public Task<ActionResult<MessageResponse>> SuggestReply(Guid conversationId, CancellationToken ct) =>
        RespondAsAssistant(conversationId, aiAssistantService.SuggestReplyAsync, ct);

    // Shared by both AI actions: verify access, load the transcript, call the given Ollama
    // operation, then post+broadcast the result exactly like a normal chat message — so the
    // assistant's reply shows up for every connected client the same way a human's does.
    private async Task<ActionResult<MessageResponse>> RespondAsAssistant(
        Guid conversationId,
        Func<IReadOnlyList<Domain.Abstractions.ChatMessage>, CancellationToken, Task<string>> aiOperation,
        CancellationToken ct)
    {
        if (!await messageService.IsMemberAsync(conversationId, User.GetUserId(), ct))
        {
            return Forbid();
        }

        if (!await messageService.IsMemberAsync(conversationId, AiAssistant.UserId, ct))
        {
            return BadRequest(new { message = "Invite the assistant into this conversation first." });
        }

        var transcript = await messageService.GetMessagesAsync(conversationId, ct);
        if (transcript.Count == 0)
        {
            return BadRequest(new { message = "There are no messages yet to work from." });
        }

        var aiText = await aiOperation(transcript, ct);
        var saved = await messageService.SendMessageAsync(conversationId, AiAssistant.UserId, aiText, ct);
        var response = new MessageResponse(saved.Id, saved.SenderId, saved.SenderDisplayName, saved.Content, saved.SentAt, saved.IsFlaggedToxic);

        await hubContext.Clients.Group(ChatGroups.ForConversation(conversationId))
            .SendAsync("ReceiveMessage", response, ct);

        return Ok(response);
    }
}
