using System.Net.Http.Json;
using System.Text.Json.Serialization;
using CincyEvents.Models;
using Microsoft.Extensions.Caching.Memory;

namespace CincyEvents.Services;

public interface IWeatherForecastService
{
    Task<IReadOnlyDictionary<DateOnly, WeatherForecast>> GetForecastAsync(
        IEnumerable<ExternalEvent> events);
}

public sealed class CincinnatiWeatherService(
    HttpClient httpClient,
    IMemoryCache cache,
    ILogger<CincinnatiWeatherService> logger) : IWeatherForecastService
{
    private const double CincinnatiLatitude = 39.1031;
    private const double CincinnatiLongitude = -84.5120;
    private const string CacheKey = "CincinnatiWeatherForecast";

    public async Task<IReadOnlyDictionary<DateOnly, WeatherForecast>> GetForecastAsync(
        IEnumerable<ExternalEvent> events)
    {
        var dates = events
            .Select(item => DateOnly.FromDateTime(item.StartsAt.Date))
            .Distinct()
            .ToList();

        if (dates.Count == 0)
            return new Dictionary<DateOnly, WeatherForecast>();

        if (cache.TryGetValue(CacheKey, out IReadOnlyDictionary<DateOnly, WeatherForecast>? cached)
            && cached is not null)
        {
            return cached;
        }

        try
        {
            var url =
                $"v1/forecast?latitude={CincinnatiLatitude}" +
                $"&longitude={CincinnatiLongitude}" +
                "&daily=weather_code,temperature_2m_max,temperature_2m_min," +
                "precipitation_probability_max" +
                "&temperature_unit=fahrenheit" +
                "&timezone=America%2FNew_York" +
                "&forecast_days=16";

            var response = await httpClient.GetFromJsonAsync<OpenMeteoResponse>(url);
            var forecast = new Dictionary<DateOnly, WeatherForecast>();

            if (response?.Daily is not null)
            {
                for (var i = 0; i < response.Daily.Time.Count; i++)
                {
                    var date = DateOnly.Parse(response.Daily.Time[i]);

                    forecast[date] = new WeatherForecast(
                        date,
                        GetValue(response.Daily.WeatherCode, i),
                        GetValue(response.Daily.TemperatureMax, i),
                        GetValue(response.Daily.TemperatureMin, i),
                        GetValue(response.Daily.PrecipitationProbability, i));
                }
            }

            cache.Set(CacheKey, forecast, TimeSpan.FromMinutes(30));
            return forecast;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Unable to load Cincinnati weather forecast");
            return new Dictionary<DateOnly, WeatherForecast>();
        }
    }

    private static T? GetValue<T>(IReadOnlyList<T?> values, int index)
        => index < values.Count ? values[index] : default;
}

public sealed record WeatherForecast(
    DateOnly Date,
    int? WeatherCode,
    double? MaximumTemperature,
    double? MinimumTemperature,
    int? PrecipitationProbability)
{
    public string Description => WeatherCode switch
    {
        0 => "Clear sky",
        1 or 2 or 3 => "Partly cloudy",
        45 or 48 => "Foggy",
        51 or 53 or 55 or 56 or 57 => "Drizzle",
        61 or 63 or 65 or 66 or 67 => "Rain",
        71 or 73 or 75 or 77 => "Snow",
        80 or 81 or 82 => "Rain showers",
        85 or 86 => "Snow showers",
        95 or 96 or 99 => "Thunderstorms",
        _ => "Weather unavailable"
    };
}

internal sealed class OpenMeteoResponse
{
    [JsonPropertyName("daily")]
    public OpenMeteoDaily? Daily { get; set; }
}

internal sealed class OpenMeteoDaily
{
    [JsonPropertyName("time")]
    public List<string> Time { get; set; } = [];

    [JsonPropertyName("weather_code")]
    public List<int?> WeatherCode { get; set; } = [];

    [JsonPropertyName("temperature_2m_max")]
    public List<double?> TemperatureMax { get; set; } = [];

    [JsonPropertyName("temperature_2m_min")]
    public List<double?> TemperatureMin { get; set; } = [];

    [JsonPropertyName("precipitation_probability_max")]
    public List<int?> PrecipitationProbability { get; set; } = [];
}
