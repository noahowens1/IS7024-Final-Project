using System.Net;
using CincyEvents.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CincyEvents.Tests.Pages;

public sealed class IdentityAccountFlowTests
{
    [Fact]
    public async Task Registration_login_and_logout_use_the_standard_identity_pages()
    {
        using var factory = new CincyEventsWebApplicationFactory();
        using var client = factory.CreateClient(new() { AllowAutoRedirect = false });
        var email = $"identity-{Guid.NewGuid():N}@example.com";

        using var registration = await IdentityPageTestClient.RegisterAsync(client, email);
        Assert.Equal(HttpStatusCode.Redirect, registration.StatusCode);
        using var savedEventsPage = await client.GetAsync("/SavedEvents");
        Assert.Equal(HttpStatusCode.OK, savedEventsPage.StatusCode);

        using var logout = await IdentityPageTestClient.LogoutAsync(client);
        Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);
        using var anonymousSavedEventsPage = await client.GetAsync("/SavedEvents");
        Assert.Equal(HttpStatusCode.Redirect, anonymousSavedEventsPage.StatusCode);
        Assert.Contains("/Identity/Account/Login", anonymousSavedEventsPage.Headers.Location?.ToString());

        using var loginResponse = await IdentityPageTestClient.PostFormAsync(
            client,
            "/Identity/Account/Login",
            "/Identity/Account/Login",
            new Dictionary<string, string>
            {
                ["Input.Email"] = email,
                ["Input.Password"] = "Incorrect1!"
            });
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        Assert.Contains(
            "Invalid login attempt",
            await loginResponse.Content.ReadAsStringAsync(),
            StringComparison.OrdinalIgnoreCase);

        using var validLogin = await IdentityPageTestClient.PostFormAsync(
            client,
            "/Identity/Account/Login",
            "/Identity/Account/Login",
            new Dictionary<string, string>
            {
                ["Input.Email"] = email,
                ["Input.Password"] = "Student1!"
            });
        Assert.Equal(HttpStatusCode.Redirect, validLogin.StatusCode);
        using var authenticatedPage = await client.GetAsync("/SavedEvents");
        Assert.Equal(HttpStatusCode.OK, authenticatedPage.StatusCode);
    }

    [Fact]
    public async Task Registration_rejects_invalid_input_with_validation_feedback()
    {
        using var factory = new CincyEventsWebApplicationFactory();
        using var client = factory.CreateClient(new() { AllowAutoRedirect = false });

        using var response = await IdentityPageTestClient.PostFormAsync(
            client,
            "/Identity/Account/Register",
            "/Identity/Account/Register",
            new Dictionary<string, string>
            {
                ["Input.Email"] = "",
                ["Input.Password"] = "x",
                ["Input.ConfirmPassword"] = "x"
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("required", await response.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Registration_saves_names_and_profile_updates_them()
    {
        using var factory = new CincyEventsWebApplicationFactory();
        using var client = factory.CreateClient(new() { AllowAutoRedirect = false });
        var email = $"profile-{Guid.NewGuid():N}@example.com";

        using var registration = await IdentityPageTestClient.RegisterAsync(
            client,
            email,
            firstName: "Ada",
            lastName: "Lovelace");
        Assert.Equal(HttpStatusCode.Redirect, registration.StatusCode);

        await using (var dbContext = factory.CreateDbContext())
        {
            var user = await dbContext.Users.SingleAsync(candidate => candidate.Email == email);
            Assert.Equal("Ada", user.FirstName);
            Assert.Equal("Lovelace", user.LastName);
        }

        using var profilePage = await client.GetAsync("/Profile/Index");
        Assert.Equal(HttpStatusCode.OK, profilePage.StatusCode);
        Assert.Contains("value=\"Ada\"", await profilePage.Content.ReadAsStringAsync());

        using var update = await IdentityPageTestClient.PostFormAsync(
            client,
            "/Profile/Index",
            "/Profile/Index",
            new Dictionary<string, string>
            {
                ["Input.FirstName"] = "Augusta",
                ["Input.LastName"] = "King"
            });
        Assert.Equal(HttpStatusCode.Redirect, update.StatusCode);

        using var updatedProfile = await client.GetAsync("/Profile/Index");
        Assert.Contains("Your name was saved.", await updatedProfile.Content.ReadAsStringAsync());

        await using var updatedDbContext = factory.CreateDbContext();
        var updatedUser = await updatedDbContext.Users.SingleAsync(candidate => candidate.Email == email);
        Assert.Equal("Augusta", updatedUser.FirstName);
        Assert.Equal("King", updatedUser.LastName);
    }
}
