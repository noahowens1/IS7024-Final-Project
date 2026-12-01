using CincyEvents.Data;
using CincyEvents.Models;
using CincyEvents.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CincyEvents.Tests.Infrastructure;

public sealed class CincyEventsWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _databasePath = Path.Combine(
        Path.GetTempPath(),
        $"cincy-events-web-tests-{Guid.NewGuid():N}.db");
    private string ConnectionString => new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder
    {
        DataSource = _databasePath,
        Pooling = false
    }.ToString();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.Sources.Clear();
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = ConnectionString
            });
        });
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<ApplicationDbContext>();
            foreach (var descriptor in services.Where(descriptor =>
                         descriptor.ServiceType.IsGenericType
                         && descriptor.ServiceType.GenericTypeArguments.Contains(typeof(ApplicationDbContext))
                         && descriptor.ServiceType.FullName?.Contains(
                             "DbContextOptions",
                             StringComparison.Ordinal) == true).ToArray())
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(ConnectionString));
            services.RemoveAll<IEventDiscoveryService>();
            services.AddSingleton<IEventDiscoveryService, TestEventDiscoveryService>();
            services.RemoveAll<IWeatherForecastService>();
            services.AddSingleton<IWeatherForecastService, TestWeatherForecastService>();
        });
    }

    public ApplicationDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(ConnectionString)
            .Options;
        return new ApplicationDbContext(options);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && File.Exists(_databasePath))
        {
            File.Delete(_databasePath);
        }
    }

    private sealed class TestEventDiscoveryService : IEventDiscoveryService
    {
        public TestEventDiscoveryService()
        {
        }

        private readonly List<ExternalEvent> _events =
        [
            new()
            {
                Source = "Test Provider",
                ExternalId = "test-live-event",
                Name = "Live Cincinnati Event",
                Description = "A provider-backed test event.",
                StartsAt = DateTimeOffset.UtcNow.AddDays(10).ToOffset(TimeSpan.FromHours(-4)),
                EndsAt = DateTimeOffset.UtcNow.AddDays(10).AddHours(2).ToOffset(TimeSpan.FromHours(-4)),
                Location = "Test Music Hall",
                Address = "123 Main Street, Cincinnati, OH",
                Category = "music-concerts",
                Price = 15m,
                MaxPrice = 25m,
                EventUrl = "https://tickets.example.com/live-event"
            }
        ];

        public Task<List<ExternalEvent>> GetEventsAsync() => Task.FromResult(_events.ToList());
    }

    private sealed class TestWeatherForecastService : IWeatherForecastService
    {
        public TestWeatherForecastService()
        {
        }

        public Task<IReadOnlyDictionary<DateOnly, WeatherForecast>> GetForecastAsync(
            IEnumerable<ExternalEvent> events)
        {
            IReadOnlyDictionary<DateOnly, WeatherForecast> forecasts =
                new Dictionary<DateOnly, WeatherForecast>();
            return Task.FromResult(forecasts);
        }
    }
}
