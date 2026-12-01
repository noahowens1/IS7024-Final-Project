using CincyEvents.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;

namespace CincyEvents.Data;

public static class DevelopmentEventSeeder
{
    public static async Task SeedAsync(
        ApplicationDbContext dbContext,
        IHostEnvironment environment,
        CancellationToken cancellationToken = default)
    {
        if (!environment.IsDevelopment()
            || await dbContext.Events.AnyAsync(eventItem => eventItem.IsSample, cancellationToken))
        {
            return;
        }

        var now = DateTime.UtcNow;
        dbContext.Events.AddRange(
            new Event
            {
                ExternalId = "dev-sample-music-night",
                Source = "Development sample catalog",
                Name = "Sample Cincinnati Music Night",
                Category = "Music",
                StartsAt = now.AddDays(7),
                EndAtUtc = now.AddDays(7).AddHours(2),
                TimeZoneId = "Eastern Standard Time",
                Venue = "Sample venue",
                PriceMin = 15,
                PriceMax = 25,
                IsSample = true
            },
            new Event
            {
                ExternalId = "dev-sample-art-walk",
                Source = "Development sample catalog",
                Name = "Sample Cincinnati Art Walk",
                Category = "Arts",
                StartsAt = now.AddDays(14),
                EndAtUtc = now.AddDays(14).AddHours(3),
                TimeZoneId = "Eastern Standard Time",
                Venue = "Sample downtown location",
                IsSample = true
            });

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
