using System.Security.Claims;
using CincyEvents.Data;
using CincyEvents.Models;
using CincyEvents.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CincyEvents.Pages.Categories
{
    public class DetailsModel : PageModel
    {
        private readonly EventDiscoveryService _eventService;
        private readonly CincinnatiWeatherService _weatherService;
        private readonly ApplicationDbContext _db;

        public EventCategory Category { get; private set; } = default!;

        public List<ExternalEvent> Events { get; set; } = new();
        public IReadOnlyDictionary<DateOnly, WeatherForecast> WeatherForecasts { get; private set; }
            = new Dictionary<DateOnly, WeatherForecast>();
        public Dictionary<string, int> ConnectedEventIds { get; private set; } = [];

        public string? ErrorMessage { get; set; }

        public DetailsModel(
            EventDiscoveryService eventService,
            CincinnatiWeatherService weatherService,
            ApplicationDbContext db)
        {
            _eventService = eventService;
            _weatherService = weatherService;
            _db = db;
        }

        public async Task<IActionResult> OnGetAsync(string? id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return NotFound();
            }

            var category = CategoryCatalog.GetById(id);

            if (category == null)
            {
                return NotFound();
            }

            Category = category;

            try
            {
                var events = await _eventService.GetEventsAsync();

                Events = events
                    .Where(e =>
                        string.Equals(
                            e.Category,
                            Category.Id,
                            StringComparison.OrdinalIgnoreCase)
                        && e.StartsAt >= DateTimeOffset.Now)
                    .OrderBy(e => e.StartsAt)
                    .ToList();

                WeatherForecasts = await _weatherService.GetForecastAsync(Events);
                await LoadConnectedEventsAsync();
            }
            catch (Exception)
            {
                ErrorMessage =
                    "Unable to load events. Please try again later.";
            }

            return Page();
        }

        public string EventKey(string source, string externalId) =>
            $"{source}\u001f{externalId}";

        public WeatherForecast? GetWeather(ExternalEvent eventItem)
        {
            var eventDate = DateOnly.FromDateTime(eventItem.StartsAt.Date);

            return WeatherForecasts.TryGetValue(eventDate, out var forecast)
                ? forecast
                : null;
        }

        private async Task LoadConnectedEventsAsync()
        {
            if (User.Identity?.IsAuthenticated != true)
                return;

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            ConnectedEventIds = (await _db.EventParticipants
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
