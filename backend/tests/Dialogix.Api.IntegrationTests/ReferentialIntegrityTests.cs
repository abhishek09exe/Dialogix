using Dialogix.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Dialogix.Api.IntegrationTests;

// Validates the FK cascade/restrict design from Phase 2 against a real SQL Server instance —
// this is exactly the behavior the EF Core InMemory provider (used by the fast unit tests)
// does not enforce, so it can only be verified here.
[Collection(MsSqlCollection.Name)]
public class ReferentialIntegrityTests(MsSqlFixture fixture)
{
    [Fact]
    public async Task DeletingConversation_CascadeDeletesItsMessagesAndMembers()
    {
        await using var db = fixture.CreateDbContext();
        var user = new User { Email = $"{Guid.NewGuid()}@test.local", DisplayName = "Cascade Test User" };
        var conversation = new Conversation { Title = "Cascade Test" };
        conversation.Members.Add(new ConversationMember { UserId = user.Id });
        db.Users.Add(user);
        db.Conversations.Add(conversation);
        await db.SaveChangesAsync();

        db.Messages.Add(new Message { ConversationId = conversation.Id, SenderId = user.Id, Content = "hi" });
        await db.SaveChangesAsync();

        db.Conversations.Remove(conversation);
        await db.SaveChangesAsync();

        Assert.False(await db.Messages.AnyAsync(m => m.ConversationId == conversation.Id));
        Assert.False(await db.ConversationMembers.AnyAsync(cm => cm.ConversationId == conversation.Id));
    }

    [Fact]
    public async Task DeletingUserWhoSentMessages_IsRejectedBySqlServer()
    {
        Guid userId;
        await using (var db = fixture.CreateDbContext())
        {
            var user = new User { Email = $"{Guid.NewGuid()}@test.local", DisplayName = "Restrict Test User" };
            userId = user.Id;
            var conversation = new Conversation { Title = "Restrict Test" };
            conversation.Members.Add(new ConversationMember { UserId = user.Id });
            db.Users.Add(user);
            db.Conversations.Add(conversation);
            await db.SaveChangesAsync();

            db.Messages.Add(new Message { ConversationId = conversation.Id, SenderId = user.Id, Content = "hi" });
            await db.SaveChangesAsync();
        }

        // Deliberately a FRESH context with no local knowledge of the dependent Message row.
        // If the Message were still tracked in the same context that created it, EF Core's own
        // client-side orphan detection would throw InvalidOperationException *before ever
        // reaching the database* — a different failure, for a different reason, than what
        // we're actually trying to prove here. A fresh context forces EF to send the DELETE
        // straight to SQL Server, which is what actually exercises the real FK constraint.
        await using var freshDb = fixture.CreateDbContext();
        var userStub = new User { Id = userId };
        freshDb.Users.Attach(userStub);
        freshDb.Users.Remove(userStub);

        // Message.SenderId -> User is ON DELETE NO ACTION (Restrict), deliberately chosen back
        // in Phase 2 to avoid SQL Server's "multiple cascade paths" error (Conversation already
        // cascades into Messages). This proves that design decision actually holds at the
        // database level, not just in the C# model configuration.
        await Assert.ThrowsAsync<DbUpdateException>(() => freshDb.SaveChangesAsync());
    }

    [Fact]
    public async Task RegisteringDuplicateEmail_IsRejectedBySqlServersUniqueIndex()
    {
        await using var db = fixture.CreateDbContext();
        var email = $"{Guid.NewGuid()}@test.local";
        db.Users.Add(new User { Email = email, DisplayName = "First" });
        await db.SaveChangesAsync();

        await using var db2 = fixture.CreateDbContext();
        db2.Users.Add(new User { Email = email, DisplayName = "Second" });
        await Assert.ThrowsAsync<DbUpdateException>(() => db2.SaveChangesAsync());
    }
}
