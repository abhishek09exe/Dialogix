using Dialogix.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dialogix.Infrastructure.Persistence;

public class DialogixDbContext(DbContextOptions<DialogixDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<ConversationMember> ConversationMembers => Set<ConversationMember>();
    public DbSet<Message> Messages => Set<Message>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Picks up every IEntityTypeConfiguration<T> class in this assembly automatically,
        // so each entity's mapping lives in its own file instead of one giant method here.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DialogixDbContext).Assembly);
    }
}
