using Dialogix.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dialogix.Infrastructure.Persistence.Configurations;

public class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Content).IsRequired();

        // Every message read will filter by ConversationId (loading a chat thread),
        // so this index keeps that query fast as message volume grows.
        builder.HasIndex(m => m.ConversationId);

        builder.HasOne(m => m.Conversation)
            .WithMany(c => c.Messages)
            .HasForeignKey(m => m.ConversationId)
            .OnDelete(DeleteBehavior.Cascade); // deleting a conversation removes its messages

        builder.HasOne(m => m.Sender)
            .WithMany(u => u.Messages)
            .HasForeignKey(m => m.SenderId)
            // Restrict: avoids SQL Server's multiple-cascade-paths error (Conversation already
            // cascades into Messages) and avoids silently deleting chat history if a user is removed.
            .OnDelete(DeleteBehavior.Restrict);
    }
}
