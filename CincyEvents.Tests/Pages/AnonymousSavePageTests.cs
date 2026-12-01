
using System.Net;
using CincyEvents.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CincyEvents.Tests.Pages;

public sealed class AnonymousSavePageTests
{
    [Fact]
    public async Task Anonymous_external_save_redirects_to_login()
    {
        using var factory = new CincyEventsWebApplicationFactory();
        using var client = factory.CreateClient(
            new() { AllowAutoRedirect = false });

        using var response = await IdentityPageTestClient.PostFormAsync(
            client,
            "/SavedEvents/Save?handler=External",
            "/Identity/Account/Register",
            new Dictionary<string, string>
            {
                ["source"] = "Test Provider",
                ["externalId"] = "test-live-event",
                ["returnUrl"] = "/Discover"
            });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Identity/Account/Login",
            response.Headers.Location?.ToString());

        await using var dbContext = factory.CreateDbContext();
        Assert.Empty(dbContext.Events);
        Assert.Empty(dbContext.SavedEvents);
    }

    [Fact]
    public async Task Anonymous_save_redirects_to_login_without_replaying_after_registration()
    {
        using var factory = new CincyEventsWebApplicationFactory();
        using var client = factory.CreateClient(
            new() { AllowAutoRedirect = false });

        var fields = new Dictionary<string, string>
        {
            ["source"] = "Test Provider",
            ["externalId"] = "test-live-event",
            ["returnUrl"] = "/Discover"
        };

        using var anonymousSave =
            await IdentityPageTestClient.PostFormAsync(
                client,
                "/SavedEvents/Save?handler=External",
                "/Identity/Account/Register",
                new Dictionary<string, string>(fields));

        Assert.Equal(HttpStatusCode.Redirect,
            anonymousSave.StatusCode);
        Assert.Contains("/Identity/Account/Login",
            anonymousSave.Headers.Location?.ToString());

        await using (var dbContext = factory.CreateDbContext())
        {
            Assert.Empty(dbContext.SavedEvents);
        }

        using var registration =
            await IdentityPageTestClient.RegisterAsync(
                client,
                $"anonymous-retry-{Guid.NewGuid():N}@example.com");

        Assert.Equal(HttpStatusCode.Redirect,
            registration.StatusCode);

        await using (var dbContext = factory.CreateDbContext())
        {
            Assert.Empty(dbContext.SavedEvents);
        }

        using var retry = await IdentityPageTestClient.PostFormAsync(
            client,
            "/SavedEvents/Save?handler=External",
            "/Discover",
            new Dictionary<string, string>(fields));

        Assert.Equal(HttpStatusCode.Redirect, retry.StatusCode);

        await using var finalDbContext = factory.CreateDbContext();
        Assert.Equal(1,
            await finalDbContext.SavedEvents.CountAsync());
    }

    [Fact]
    public async Task External_return_url_is_rejected_after_save()
    {
        using var factory = new CincyEventsWebApplicationFactory();
        using var client = factory.CreateClient(
            new() { AllowAutoRedirect = false });

        using var registration =
            await IdentityPageTestClient.RegisterAsync(
                client,
                $"safe-redirect-{Guid.NewGuid():N}@example.com");

        Assert.Equal(HttpStatusCode.Redirect,
            registration.StatusCode);

        using var response = await IdentityPageTestClient.PostFormAsync(
            client,
            "/SavedEvents/Save?handler=External",
            "/Discover",
            new Dictionary<string, string>
            {
                ["source"] = "Test Provider",
                ["externalId"] = "test-live-event",
                ["returnUrl"] = "https://example.org"
            });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Discover",
            response.Headers.Location?.ToString());

        await using var dbContext = factory.CreateDbContext();
        Assert.Equal(1, await dbContext.SavedEvents.CountAsync());
    }
}
