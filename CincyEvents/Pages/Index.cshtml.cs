using System.Security.Claims;
using CincyEvents.Data;
using CincyEvents.Models;
using CincyEvents.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CincyEvents.Pages
{
    public class IndexModel(
        EventDiscoveryService eventService,
        ApplicationDbContext db) : PageModel
    {
        public IList<ExternalEvent> UpcomingEvents { get; private set; } = [];
        public Dictionary<string, int> ConnectedEventIds { get; private set; } = [];
        public IReadOnlyList<EventCategory> Categories => CategoryCatalog.All;

        public string? ErrorMessage { get; private set; }

        public async Task OnGetAsync()
        {
            try
            {
                UpcomingEvents = (await eventService.GetEventsAsync())
                    .Where(eventItem => eventItem.StartsAt >= DateTimeOffset.Now)
                    .OrderBy(eventItem => eventItem.StartsAt)
                    .Take(3)
                    .ToList();

                await LoadConnectedEventsAsync(db);
            }
            catch (Exception)
            {
                ErrorMessage = "Unable to load events. Please try again later.";
            }
        }

        public string EventKey(string source, string externalId) =>
            $"{source}\u001f{externalId}";

        private async Task LoadConnectedEventsAsync(ApplicationDbContext db)
        {
            if (User.Identity?.IsAuthenticated != true)
                return;

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            ConnectedEventIds = (await db.EventParticipants
                .Where(participant => participant.UserId == userId
                    && participant.Event.ExternalId != null
                    && participant.Event.Source != null)
                .Select(participant => new
                {
                    participant.EventId,
                    participant.Event.Source,
                    participant.Event.ExternalId
                })
                .ToListAsync())
                .ToDictionary(
                    item => EventKey(item.Source!, item.ExternalId!),
                    item => item.EventId,
                    StringComparer.Ordinal);
        }
    }
}
