using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace CincyEvents.Models;

public class ApplicationUser : IdentityUser
{
    public const string DefaultChatName = "Member";

    public string? DisplayName { get; set; }

    [MaxLength(ProfileNameInput.MaxNameLength)]
    public string? FirstName { get; set; }

    [MaxLength(ProfileNameInput.MaxNameLength)]
    public string? LastName { get; set; }

    public string ChatName
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(FirstName) && !string.IsNullOrWhiteSpace(LastName))
            {
                return $"{FirstName.Trim()} {LastName.Trim()}";
            }

            return !string.IsNullOrWhiteSpace(DisplayName) && !DisplayName.Contains('@')
                ? DisplayName.Trim()
                : DefaultChatName;
        }
    }

    public ICollection<EventParticipant> EventParticipations { get; set; } = [];
}
