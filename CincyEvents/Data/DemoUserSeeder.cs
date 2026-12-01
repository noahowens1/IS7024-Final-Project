using CincyEvents.Models;
using Microsoft.AspNetCore.Identity;

namespace CincyEvents.Data;

public static class DemoUserSeeder
{
    public static async Task SeedAsync(UserManager<ApplicationUser> users, string password)
    {
        var demoUsers = new[]
        {
            (Email: "jordan@example.test", FirstName: "Jordan", LastName: "Smith"),
            (Email: "casey@example.test", FirstName: "Casey", LastName: "Rivera")
        };

        foreach (var demo in demoUsers)
        {
            if (await users.FindByNameAsync(demo.Email) is not null)
            {
                continue;
            }

            var user = new ApplicationUser
            {
                UserName = demo.Email,
                Email = demo.Email,
                FirstName = demo.FirstName,
                LastName = demo.LastName
            };

            var result = await users.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(error => error.Code));
                throw new InvalidOperationException(
                    $"Could not create demo user {demo.Email}. Identity errors: {errors}.");
            }
        }
    }
}
