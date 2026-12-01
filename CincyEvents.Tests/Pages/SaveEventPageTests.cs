
using System.Net;
using CincyEvents.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CincyEvents.Tests.Pages;

public sealed class SaveEventPageTests
{
    [Fact]
    public async Task Signed_in_user_can_save_an_upcoming_event()
    {
        using var factory = new CincyEventsWebApplicationFactory();
        using var client = factory.CreateClient(
            new() { AllowAutoRedirect = false });

        var email = $"save-{Guid.NewGuid():N}@example.com";

        using var registration =
            await IdentityPageTestClient.RegisterAsync(client, email);

        Assert.Equal(HttpStatusCode.Redirect, registration.StatusCode);

        using var response = await IdentityPageTestClient.PostFormAsync(
            client,
            "/SavedEvents/Save?handler=External",
            "/Discover",
            new Dictionary<string, string>
            {
                ["source"] = "Test Provider",
                ["externalId"] = "test-live-event",
                ["returnUrl"] = "/Discover"
            });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        using var eventsPage = await client.GetAsync("/Discover");

        Assert.Equal(HttpStatusCode.OK, eventsPage.StatusCode);
        Assert.Contains("Event Saved.",
            await eventsPage.Content.ReadAsStringAsync());

        await using var dbContext = factory.CreateDbContext();

        Assert.Equal(1, await dbContext.SavedEvents.CountAsync());

        var user = await dbContext.Users.SingleAsync(
            candidate => candidate.Email == email);

        Assert.Equal(user.Id,
            (await dbContext.SavedEvents.SingleAsync()).UserId);
    }
}
