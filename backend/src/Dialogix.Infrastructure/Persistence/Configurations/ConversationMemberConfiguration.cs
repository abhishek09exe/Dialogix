using Dialogix.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dialogix.Infrastructure.Persistence.Configurations;

public class ConversationMemberConfiguration : IEntityTypeConfiguration<ConversationMember>
{
    public void Configure(EntityTypeBuilder<ConversationMember> builder)
    {
        // Composite primary key: a user can only be a member of the same conversation once.
        builder.HasKey(cm => new { cm.ConversationId, cm.UserId });

        builder.HasOne(cm => cm.Conversation)
            .WithMany(c => c.Members)
            .HasForeignKey(cm => cm.ConversationId)
            .OnDelete(DeleteBehavior.Cascade); // deleting a conversation removes its memberships

        builder.HasOne(cm => cm.User)
            .WithMany(u => u.ConversationMemberships)
            .HasForeignKey(cm => cm.UserId)
            // Restrict (not Cascade) here: SQL Server forbids a single table having two
            // incoming cascade paths that could conflict (the classic "multiple cascade
            // paths" error), since Message also cascades from Conversation. Restrict also
            // better reflects intent: don't silently wipe membership history by deleting a user.
            .OnDelete(DeleteBehavior.Restrict);
    }
}
