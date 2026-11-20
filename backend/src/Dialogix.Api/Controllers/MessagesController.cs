using Dialogix.Api.Contracts.Messages;
using Dialogix.Api.Extensions;
using Dialogix.Domain.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dialogix.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/conversations/{conversationId:guid}/messages")]
public class MessagesController(IMessageService messageService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<MessageResponse>>> GetMessages(Guid conversationId, CancellationToken ct)
    {
        if (!await messageService.IsMemberAsync(conversationId, User.GetUserId(), ct))
        {
            return Forbid();
        }

        var messages = await messageService.GetMessagesAsync(conversationId, ct);
        return Ok(messages.Select(m => new MessageResponse(m.Id, m.SenderId, m.SenderDisplayName, m.Content, m.SentAt, m.IsFlaggedToxic)).ToList());
    }

    [HttpPost]
    public async Task<ActionResult<MessageResponse>> PostMessage(Guid conversationId, SendMessageRequest request, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (!await messageService.IsMemberAsync(conversationId, userId, ct))
        {
            return Forbid();
        }

        var message = await messageService.SendMessageAsync(conversationId, userId, request.Content, ct);
        var response = new MessageResponse(message.Id, message.SenderId, message.SenderDisplayName, message.Content, message.SentAt, message.IsFlaggedToxic);
        return CreatedAtAction(nameof(GetMessages), new { conversationId }, response);
    }
}
