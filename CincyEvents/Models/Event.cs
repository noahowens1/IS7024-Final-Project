using System.ComponentModel.DataAnnotations;

namespace CincyEvents.Models;

public class Event
{
    public int Id { get; set; }

    public string? ExternalId { get; set; }
    public string? Source { get; set; }

    public string? Category { get; set; }

    public required string Name { get; set; }

    public string? Description { get; set; }

    public DateTime StartsAt { get; set; }

    public DateTime? EndAtUtc { get; set; }

    public string? TimeZoneId { get; set; }

    public string? Venue { get; set; }

    public decimal? PriceMin { get; set; }

    public decimal? PriceMax { get; set; }

    [MaxLength(2048)]
    [HttpUrl]
    public string? TicketUrl { get; set; }

    public bool IsSample { get; set; }

    public ICollection<EventParticipant> Participants { get; set; } = [];
    public ICollection<ChatConversation> Conversations { get; set; } = [];
    public ICollection<SavedEvent> SavedEvents { get; set; } = [];
}
