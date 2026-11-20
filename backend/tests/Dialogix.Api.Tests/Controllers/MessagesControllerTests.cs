using Dialogix.Api.Contracts.Messages;
using Dialogix.Api.Controllers;
using Dialogix.Api.Tests.TestHelpers;
using Dialogix.Domain.Entities;
using Dialogix.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace Dialogix.Api.Tests.Controllers;

public class MessagesControllerTests
{
    private static async Task<(MessagesController sut, Conversation conversation, User member, User outsider)> SetupAsync()
    {
        var db = InMemoryDbContextFactory.Create();
        var member = new User { Email = "member@dialogix.local", DisplayName = "Member" };
        var outsider = new User { Email = "outsider@dialogix.local", DisplayName = "Outsider" };
        db.Users.AddRange(member, outsider);

        var conversation = new Conversation { Title = "Test Conversation" };
        conversation.Members.Add(new ConversationMember { UserId = member.Id });
        db.Conversations.Add(conversation);
        await db.SaveChangesAsync();

        var sut = new MessagesController(new MessageService(db, new FakeToxicityClassifier()));
        return (sut, conversation, member, outsider);
    }

    [Fact]
    public async Task PostMessage_AsMember_PersistsAndReturnsMessage()
    {
        var (sut, conversation, member, _) = await SetupAsync();
        sut.ActAsUser(member.Id);

        var result = await sut.PostMessage(conversation.Id, new SendMessageRequest("Hi there"), CancellationToken.None);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        var body = Assert.IsType<MessageResponse>(created.Value);
        Assert.Equal("Hi there", body.Content);
        Assert.Equal(member.Id, body.SenderId);
    }

    [Fact]
    public async Task PostMessage_AsNonMember_ReturnsForbid()
    {
        var (sut, conversation, _, outsider) = await SetupAsync();
        sut.ActAsUser(outsider.Id);

        var result = await sut.PostMessage(conversation.Id, new SendMessageRequest("Sneaky message"), CancellationToken.None);

        Assert.IsType<ForbidResult>(result.Result);
    }

    [Fact]
    public async Task GetMessages_AsNonMember_ReturnsForbid()
    {
        var (sut, conversation, _, outsider) = await SetupAsync();
        sut.ActAsUser(outsider.Id);

        var result = await sut.GetMessages(conversation.Id, CancellationToken.None);

        Assert.IsType<ForbidResult>(result.Result);
    }
}
