using Dialogix.Api.Contracts.Conversations;
using Dialogix.Api.Extensions;
using Dialogix.Domain.Entities;
using Dialogix.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dialogix.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/conversations")]
public class ConversationsController(DialogixDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<ConversationSummaryResponse>>> GetMine(CancellationToken ct)
    {
        var userId = User.GetUserId();

        var conversations = await db.ConversationMembers
            .Where(cm => cm.UserId == userId)
            .Select(cm => new ConversationSummaryResponse(
                cm.Conversation.Id,
                cm.Conversation.Title,
                cm.Conversation.IsDirect,
                cm.Conversation.CreatedAt,
                cm.Conversation.Members.Count))
            .ToListAsync(ct);

        return Ok(conversations);
    }

    [HttpPost]
    public async Task<ActionResult<ConversationSummaryResponse>> Create(CreateConversationRequest request, CancellationToken ct)
    {
        var userId = User.GetUserId();

        // Always include the creator, even if the caller forgot to list themselves.
        var memberIds = request.MemberUserIds.Append(userId).Distinct().ToList();

        var existingUserCount = await db.Users.CountAsync(u => memberIds.Contains(u.Id), ct);
        if (existingUserCount != memberIds.Count)
        {
            return BadRequest(new { message = "One or more member user IDs do not exist." });
        }

        var conversation = new Conversation
        {
            Title = request.Title,
            IsDirect = request.IsDirect
        };

        foreach (var memberId in memberIds)
        {
            conversation.Members.Add(new ConversationMember
            {
                UserId = memberId,
                Role = memberId == userId ? ConversationRole.Admin : ConversationRole.Member
            });
        }

        db.Conversations.Add(conversation);
        await db.SaveChangesAsync(ct);

        var response = new ConversationSummaryResponse(
            conversation.Id, conversation.Title, conversation.IsDirect, conversation.CreatedAt, conversation.Members.Count);
        return CreatedAtAction(nameof(GetMine), response);
    }
}
