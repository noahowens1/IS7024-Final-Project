using System.Net;
using CincyEvents.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CincyEvents.Tests.Pages;

public sealed class ExternalEventSaveTests
{
    [Theory]
    [InlineData("/Discover")]
    [InlineData("/Categories/music-concerts")]
    public async Task Signed_in_user_can_save_provider_event_from_event_listing(string pagePath)
    {
        using var factory = new CincyEventsWebApplicationFactory();
        using var client = factory.CreateClient(new() { AllowAutoRedirect = false });
        var email = $"external-save-{Guid.NewGuid():N}@example.com";
        using var registration = await IdentityPageTestClient.RegisterAsync(client, email);
        Assert.Equal(HttpStatusCode.Redirect, registration.StatusCode);

        using var page = await client.GetAsync(pagePath);
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        var pageContent = await page.Content.ReadAsStringAsync();
        Assert.Contains("Live Cincinnati Event", pageContent);
        Assert.Contains("Save Event", pageContent);

        var fields = new Dictionary<string, string>
        {
            ["source"] = "Test Provider",
            ["externalId"] = "test-live-event",
            ["returnUrl"] = pagePath
        };
        using var save = await IdentityPageTestClient.PostFormAsync(
            client,
            "/SavedEvents/Save?handler=External",
            pagePath,
            fields);
        Assert.Equal(HttpStatusCode.Redirect, save.StatusCode);
        Assert.Equal(pagePath, save.Headers.Location?.ToString());

        using var savedPage = await client.GetAsync(pagePath);
        var savedPageContent = await savedPage.Content.ReadAsStringAsync();
        Assert.Contains("Event Saved.", savedPageContent);

        await using var dbContext = factory.CreateDbContext();
        var eventItem = await dbContext.Events.SingleAsync(
            item => item.Source == "Test Provider"
                && item.ExternalId == "test-live-event");
        Assert.Equal("Live Cincinnati Event", eventItem.Name);
        Assert.Equal("A provider-backed test event.", eventItem.Description);
        Assert.Equal("music-concerts", eventItem.Category);
        Assert.Equal("Test Music Hall, 123 Main Street, Cincinnati, OH", eventItem.Venue);
        Assert.Equal(15m, eventItem.PriceMin);
        Assert.Equal(25m, eventItem.PriceMax);
        Assert.Equal("https://tickets.example.com/live-event", eventItem.TicketUrl);
        Assert.Equal("Eastern Standard Time", eventItem.TimeZoneId);
        Assert.False(eventItem.IsSample);
        Assert.Equal(1, await dbContext.SavedEvents.CountAsync());

        using var duplicate = await IdentityPageTestClient.PostFormAsync(
            client,
            "/SavedEvents/Save?handler=External",
            pagePath,
            fields);
        Assert.Equal(HttpStatusCode.Redirect, duplicate.StatusCode);
        using var duplicatePage = await client.GetAsync(pagePath);
        Assert.Contains(
            "This event is already saved.",
            await duplicatePage.Content.ReadAsStringAsync());
        Assert.Equal(1, await dbContext.SavedEvents.CountAsync());
        Assert.Equal(1, await dbContext.Events.CountAsync(
            item => item.Source == "Test Provider"
                && item.ExternalId == "test-live-event"));

        var user = await dbContext.Users.SingleAsync(candidate => candidate.Email == email);
        Assert.Equal(user.Id, (await dbContext.SavedEvents.SingleAsync()).UserId);
    }
}
