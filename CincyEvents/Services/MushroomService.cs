using CincyEvents.Models;
using System.Net.Http.Json;

namespace CincyEvents.Services
{
    public class MushroomService
    {
        private readonly HttpClient _httpClient;

        private const string ApiUrl =
            "https://mushroom-epgbd5dwb4b0ahfv.westus3-01.azurewebsites.net/api/mushrooms";

        public MushroomService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<List<Mushroom>> GetMushroomsAsync()
        {
            return await _httpClient
                .GetFromJsonAsync<List<Mushroom>>(ApiUrl)
                ?? new List<Mushroom>();
        }
    }
}