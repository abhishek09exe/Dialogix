using Dialogix.Api.Tests.TestHelpers;
using Dialogix.Domain.Entities;
using Dialogix.Infrastructure.Services;
using Xunit;

namespace Dialogix.Api.Tests.Services;

public class MessageServiceTests
{
    [Fact]
    public async Task SendMessageAsync_WhenClassifierFlagsContent_PersistsIsFlaggedToxicTrue()
    {
        var db = InMemoryDbContextFactory.Create();
        var sender = new User { Email = "sender@dialogix.local", DisplayName = "Sender" };
        db.Users.Add(sender);
        var conversation = new Conversation { Title = "Test" };
        conversation.Members.Add(new ConversationMember { UserId = sender.Id });
        db.Conversations.Add(conversation);
        await db.SaveChangesAsync();

        var sut = new MessageService(db, new ConfigurableToxicityClassifier(isToxic: true));

        var result = await sut.SendMessageAsync(conversation.Id, sender.Id, "some message", CancellationToken.None);

        Assert.True(result.IsFlaggedToxic);
        var stored = await db.Messages.FindAsync(result.Id);
        Assert.True(stored!.IsFlaggedToxic);
    }

    [Fact]
    public async Task SendMessageAsync_WhenClassifierDoesNotFlagContent_PersistsIsFlaggedToxicFalse()
    {
        var db = InMemoryDbContextFactory.Create();
        var sender = new User { Email = "sender2@dialogix.local", DisplayName = "Sender" };
        db.Users.Add(sender);
        var conversation = new Conversation { Title = "Test" };
        conversation.Members.Add(new ConversationMember { UserId = sender.Id });
        db.Conversations.Add(conversation);
        await db.SaveChangesAsync();

        var sut = new MessageService(db, new ConfigurableToxicityClassifier(isToxic: false));

        var result = await sut.SendMessageAsync(conversation.Id, sender.Id, "a friendly message", CancellationToken.None);

        Assert.False(result.IsFlaggedToxic);
    }
}
