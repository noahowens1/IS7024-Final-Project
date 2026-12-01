using CincyEvents.Data;
using CincyEvents.Models;
using CincyEvents.Tests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CincyEvents.Tests.Data;

public sealed class DemoUserSeederTests
{
    [Fact]
    public async Task Seeding_is_idempotent_and_preserves_existing_demo_credentials()
    {
        using var factory = new CincyEventsWebApplicationFactory();
        using var serviceScope = factory.Services.CreateScope();
        var users = serviceScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var existingUser = new ApplicationUser
        {
            UserName = "jordan@example.test",
            Email = "jordan@example.test",
            FirstName = "Existing",
            LastName = "Account"
        };
        var existingPassword = "Existing1!";
        var createResult = await users.CreateAsync(existingUser, existingPassword);
        Assert.True(createResult.Succeeded);

        await DemoUserSeeder.SeedAsync(users, "Student1!");
        await DemoUserSeeder.SeedAsync(users, "Another2!");

        var jordan = await users.FindByEmailAsync("jordan@example.test");
        var casey = await users.FindByEmailAsync("casey@example.test");
        Assert.NotNull(jordan);
        Assert.NotNull(casey);
        Assert.Equal("Existing", jordan.FirstName);
        Assert.Equal("Account", jordan.LastName);
        Assert.True(await users.CheckPasswordAsync(jordan, existingPassword));
        Assert.False(await users.CheckPasswordAsync(jordan, "Student1!"));
        Assert.Equal("Casey", casey.FirstName);
        Assert.Equal("Rivera", casey.LastName);
        Assert.True(await users.CheckPasswordAsync(casey, "Student1!"));
    }
}
