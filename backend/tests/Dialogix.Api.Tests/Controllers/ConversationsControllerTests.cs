using Dialogix.Api.Contracts.Conversations;
using Dialogix.Api.Controllers;
using Dialogix.Api.Tests.TestHelpers;
using Dialogix.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Dialogix.Api.Tests.Controllers;

public class ConversationsControllerTests
{
    [Fact]
    public async Task Create_AddsCreatorAsAdminMember_EvenIfNotInRequestedList()
    {
        var db = InMemoryDbContextFactory.Create();
        var creator = new User { Email = "creator@dialogix.local", DisplayName = "Creator" };
        var other = new User { Email = "other@dialogix.local", DisplayName = "Other" };
        db.Users.AddRange(creator, other);
        await db.SaveChangesAsync();

        var sut = new ConversationsController(db);
        sut.ActAsUser(creator.Id);

        // Deliberately omit creator.Id from the request to verify it's added automatically.
        var request = new CreateConversationRequest("Group Chat", false, [other.Id]);
        var result = await sut.Create(request, CancellationToken.None);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        var body = Assert.IsType<ConversationSummaryResponse>(created.Value);
        Assert.Equal(2, body.MemberCount);

        var savedConversation = await db.Conversations
            .Include(c => c.Members)
            .SingleAsync(c => c.Id == body.Id);
        Assert.Contains(savedConversation.Members, m => m.UserId == creator.Id && m.Role == ConversationRole.Admin);
    }

    [Fact]
    public async Task Create_WithNonExistentMemberId_ReturnsBadRequest()
    {
        var db = InMemoryDbContextFactory.Create();
        var creator = new User { Email = "creator2@dialogix.local", DisplayName = "Creator" };
        db.Users.Add(creator);
        await db.SaveChangesAsync();

        var sut = new ConversationsController(db);
        sut.ActAsUser(creator.Id);

        var request = new CreateConversationRequest("Group Chat", false, [Guid.NewGuid()]);
        var result = await sut.Create(request, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task GetMine_ReturnsOnlyConversationsCallerIsMemberOf()
    {
        var db = InMemoryDbContextFactory.Create();
        var me = new User { Email = "me@dialogix.local", DisplayName = "Me" };
        var someoneElse = new User { Email = "someone@dialogix.local", DisplayName = "Someone" };
        db.Users.AddRange(me, someoneElse);

        var myConversation = new Conversation { Title = "Mine" };
        myConversation.Members.Add(new ConversationMember { UserId = me.Id });
        var otherConversation = new Conversation { Title = "Not Mine" };
        otherConversation.Members.Add(new ConversationMember { UserId = someoneElse.Id });
        db.Conversations.AddRange(myConversation, otherConversation);
        await db.SaveChangesAsync();

        var sut = new ConversationsController(db);
        sut.ActAsUser(me.Id);

        var result = await sut.GetMine(CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var list = Assert.IsAssignableFrom<List<ConversationSummaryResponse>>(ok.Value);
        Assert.Single(list);
        Assert.Equal("Mine", list[0].Title);
    }
}
