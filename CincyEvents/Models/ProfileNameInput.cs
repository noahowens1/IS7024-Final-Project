using System.ComponentModel.DataAnnotations;

namespace CincyEvents.Models;

public class ProfileNameInput
{
    public const int MaxNameLength = 100;

    [Required, StringLength(MaxNameLength)]
    [RegularExpression(@"[^@]+", ErrorMessage = "Enter a first name without an @ sign.")]
    [Display(Name = "First name")]
    public string FirstName { get; set; } = "";

    [Required, StringLength(MaxNameLength)]
    [RegularExpression(@"[^@]+", ErrorMessage = "Enter a last name without an @ sign.")]
    [Display(Name = "Last name")]
    public string LastName { get; set; } = "";

    public void ApplyTo(ApplicationUser user)
    {
        user.FirstName = FirstName.Trim();
        user.LastName = LastName.Trim();
    }
}
