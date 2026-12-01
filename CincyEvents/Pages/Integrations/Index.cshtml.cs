using CincyEvents.Models;
using CincyEvents.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Text.Json;

namespace CincyEvents.Pages.Integrations
{
    public class IndexModel : PageModel
    {
        private readonly MushroomService _mushroomService;

        public IndexModel(MushroomService mushroomService)
        {
            _mushroomService = mushroomService;
        }

        public List<Mushroom> Mushrooms { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public string? Search { get; set; }

        public string? ErrorMessage { get; set; }

        public async Task OnGetAsync()
        {
            try
            {
                Mushrooms = await _mushroomService.GetMushroomsAsync();

                if (!string.IsNullOrWhiteSpace(Search))
                {
                    Mushrooms = Mushrooms.Where(m =>
                        (m.CommonName?.Contains(Search,
                            StringComparison.OrdinalIgnoreCase) ?? false)
                        ||
                        (m.ScientificName?.Contains(Search,
                            StringComparison.OrdinalIgnoreCase) ?? false))
                        .ToList();
                }
            }
            catch (Exception ex) when (
                ex is HttpRequestException ||
                ex is TaskCanceledException ||
                ex is JsonException)
            {
                ErrorMessage = "The mushroom directory is temporarily unavailable. Please try again later.";
            }
        }
    }
}