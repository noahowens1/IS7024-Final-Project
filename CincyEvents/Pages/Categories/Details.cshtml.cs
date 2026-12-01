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
        private readonly IEventDiscoveryService _eventService;
        private readonly IWeatherForecastService _weatherService;
        private readonly ApplicationDbContext _db;

        public EventCategory Category { get; private set; } = default!;

        public List<ExternalEvent> Events { get; set; } = new();
        public IReadOnlyDictionary<DateOnly, WeatherForecast> WeatherForecasts { get; private set; }
            = new Dictionary<DateOnly, WeatherForecast>();
        public Dictionary<string, int> ConnectedEventIds { get; private set; } = [];

        [BindProperty(SupportsGet = true)]
        public string? WeatherCondition { get; set; }

        public string? ErrorMessage { get; set; }
        [TempData]
        public string? StatusMessage { get; set; }

        public DetailsModel(
            IEventDiscoveryService eventService,
            IWeatherForecastService weatherService,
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

                if (!string.IsNullOrWhiteSpace(WeatherCondition))
                {
                    Events = Events
                        .Where(item => MatchesWeather(item, WeatherCondition))
                        .ToList();
                }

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

        private bool MatchesWeather(ExternalEvent item, string condition)
        {
            var weather = GetWeather(item);
            if (weather?.WeatherCode is not int code)
                return false;

            return condition.ToLowerInvariant() switch
            {
                "clear" => code == 0,
                "cloudy" => code is 1 or 2 or 3 or 45 or 48,
                "rain" => code is 51 or 53 or 55 or 56 or 57 or 61 or 63 or 65 or 66 or 67 or 80 or 81 or 82,
                "snow" => code is 71 or 73 or 75 or 77 or 85 or 86,
                "storms" => code is 95 or 96 or 99,
                _ => true
            };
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
