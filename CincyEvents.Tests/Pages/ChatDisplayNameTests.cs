using System.Net;
using CincyEvents.Models;
using CincyEvents.Tests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CincyEvents.Tests.Pages;

public sealed class ChatDisplayNameTests
{
    [Fact]
    public async Task Chat_history_and_participants_display_full_names()
    {
        using var factory = new CincyEventsWebApplicationFactory();
        using var client = factory.CreateClient(new() { AllowAutoRedirect = false });
        var currentEmail = $"chat-current-{Guid.NewGuid():N}@example.com";
        using var registration = await IdentityPageTestClient.RegisterAsync(
            client,
            currentEmail,
            firstName: "Taylor",
            lastName: "Current");
        Assert.Equal(HttpStatusCode.Redirect, registration.StatusCode);

        using var serviceScope = factory.Services.CreateScope();
        var userManager = serviceScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var otherEmail = $"chat-other-{Guid.NewGuid():N}@example.com";
        var otherUser = new ApplicationUser
        {
            UserName = otherEmail,
            Email = otherEmail,
            FirstName = "Sam",
            LastName = "Taylor"
        };
        var createUser = await userManager.CreateAsync(otherUser, "Student1!");
        Assert.True(createUser.Succeeded);

        int eventId;
        await using (var dbContext = factory.CreateDbContext())
        {
            var currentUser = await dbContext.Users.SingleAsync(
                user => user.Email == currentEmail);
            var eventItem = new Event
            {
                Name = "Chat display-name event",
                StartsAt = DateTime.UtcNow.AddDays(1)
            };
            dbContext.Events.Add(eventItem);
            dbContext.EventParticipants.AddRange(
                new EventParticipant { Event = eventItem, UserId = currentUser.Id },
                new EventParticipant { Event = eventItem, UserId = otherUser.Id });
            var conversation = new ChatConversation
            {
                Event = eventItem,
                IsGroup = true
            };
            dbContext.ChatMessages.Add(new ChatMessage
            {
                Conversation = conversation,
                SenderId = otherUser.Id,
                Content = "Hello from chat"
            });
            await dbContext.SaveChangesAsync();
            eventId = eventItem.Id;
        }

        using var response = await client.GetAsync($"/Chat?eventId={eventId}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("Message Sam Taylor", html);
        Assert.Contains("<strong>Sam Taylor:</strong> Hello from chat", html);
    }
}
