
using System.Net;
using CincyEvents.Tests.Infrastructure;
using Xunit;

namespace CincyEvents.Tests.Pages;

public sealed class EventsIndexPageTests
{
    [Fact]
    public async Task Discover_displays_external_event_information()
    {
        using var factory = new CincyEventsWebApplicationFactory();
        using var client = factory.CreateClient(
            new() { AllowAutoRedirect = false });

        using var response = await client.GetAsync("/Discover");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Live Cincinnati Event", html);
        Assert.Contains("Test Music Hall", html);
        Assert.Contains("Test Provider", html);
    }
}
