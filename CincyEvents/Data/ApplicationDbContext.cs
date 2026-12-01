using CincyEvents.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CincyEvents.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Event> Events => Set<Event>();
    public DbSet<EventParticipant> EventParticipants => Set<EventParticipant>();
    public DbSet<ChatConversation> ChatConversations => Set<ChatConversation>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<SavedEvent> SavedEvents => Set<SavedEvent>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<EventParticipant>()
            .HasKey(participant => new { participant.EventId, participant.UserId });

        builder.Entity<EventParticipant>()
            .HasOne(participant => participant.Event)
            .WithMany(eventItem => eventItem.Participants)
            .HasForeignKey(participant => participant.EventId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<EventParticipant>()
            .HasOne(participant => participant.User)
            .WithMany(user => user.EventParticipations)
            .HasForeignKey(participant => participant.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Event>()
            .HasIndex(eventItem => new { eventItem.Source, eventItem.ExternalId })
            .IsUnique()
            .HasFilter("[Source] IS NOT NULL AND [ExternalId] IS NOT NULL");

        builder.Entity<ChatConversation>()
            .HasOne(conversation => conversation.FirstUser)
            .WithMany()
            .HasForeignKey(conversation => conversation.FirstUserId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Entity<ChatConversation>()
            .HasOne(conversation => conversation.SecondUser)
            .WithMany()
            .HasForeignKey(conversation => conversation.SecondUserId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Entity<ChatMessage>()
            .Property(message => message.Content)
            .HasMaxLength(2000)
            .IsRequired();

        builder.Entity<Event>(entity =>
        {
            entity.Property(eventItem => eventItem.Category).HasMaxLength(100);
            entity.Property(eventItem => eventItem.TimeZoneId).HasMaxLength(100);
            entity.Property(eventItem => eventItem.Venue).HasMaxLength(200);
            entity.Property(eventItem => eventItem.PriceMin).HasPrecision(18, 2);
            entity.Property(eventItem => eventItem.PriceMax).HasPrecision(18, 2);
            entity.Property(eventItem => eventItem.TicketUrl).HasMaxLength(2048);
            entity.Property(eventItem => eventItem.IsSample).HasDefaultValue(false);
            entity.ToTable("Events", table =>
            {
                table.HasCheckConstraint(
                    "CK_Events_EndAtUtc_AfterStartAtUtc",
                    "[EndAtUtc] IS NULL OR [EndAtUtc] >= [StartsAt]");
                table.HasCheckConstraint(
                    "CK_Events_Prices_NonNegative",
                    "([PriceMin] IS NULL OR [PriceMin] >= 0) AND ([PriceMax] IS NULL OR [PriceMax] >= 0)");
                table.HasCheckConstraint(
                    "CK_Events_PriceMax_AfterPriceMin",
                    "[PriceMin] IS NULL OR [PriceMax] IS NULL OR [PriceMax] >= [PriceMin]");
            });
        });

        builder.Entity<SavedEvent>(entity =>
        {
            entity.Property(savedEvent => savedEvent.UserId)
                .HasMaxLength(450)
                .IsRequired();
            entity.HasIndex(savedEvent => new { savedEvent.UserId, savedEvent.EventId })
                .IsUnique();
            entity.HasOne(savedEvent => savedEvent.User)
                .WithMany()
                .HasForeignKey(savedEvent => savedEvent.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(savedEvent => savedEvent.Event)
                .WithMany(eventItem => eventItem.SavedEvents)
                .HasForeignKey(savedEvent => savedEvent.EventId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
