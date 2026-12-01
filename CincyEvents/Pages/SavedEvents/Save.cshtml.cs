using CincyEvents.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CincyEvents.Pages.SavedEvents;

[Authorize]
[AutoValidateAntiforgeryToken]
public sealed class SaveModel(
    SavedEventsService savedEventsService,
    IEventDiscoveryService eventDiscoveryService) : PageModel
{
    [TempData]
    public string? StatusMessage { get; set; }

    public async Task<IActionResult> OnPostAsync(
        int eventId,
        string? returnUrl,
        CancellationToken cancellationToken)
    {
        var result = await savedEventsService.SaveAsync(User, eventId, cancellationToken);
        StatusMessage = GetStatusMessage(result);
       
        return RedirectToReturnUrl(returnUrl, "/Discover/Index");
    }

    public async Task<IActionResult> OnPostExternalAsync(
        string? source,
        string? externalId,
        string? returnUrl,
        CancellationToken cancellationToken)
    {
        var externalEvent = string.IsNullOrWhiteSpace(source)
            || string.IsNullOrWhiteSpace(externalId)
                ? null
                : (await eventDiscoveryService.GetEventsAsync())
                    .FirstOrDefault(candidate =>
                        string.Equals(candidate.Source, source, StringComparison.Ordinal)
                        && string.Equals(candidate.ExternalId, externalId, StringComparison.Ordinal));

        var result = externalEvent is null
            ? SaveEventResult.EventNotFound
            : await savedEventsService.SaveExternalAsync(
                User,
                externalEvent,
                cancellationToken);
        StatusMessage = GetStatusMessage(result);

        return RedirectToReturnUrl(returnUrl, "/Discover/Index");
    }

    private IActionResult RedirectToReturnUrl(string? returnUrl, string fallbackPage)
    {
        return Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl!)
            : RedirectToPage(fallbackPage);
    }

    private static string GetStatusMessage(SaveEventResult result)
    {
        return result switch
        {
            SaveEventResult.Saved => "Event Saved.",
            SaveEventResult.AlreadySaved => "This event is already saved.",
            SaveEventResult.EventNotFound => "That event could not be found.",
            SaveEventResult.EventUnavailable => "Only upcoming events can be saved.",
            SaveEventResult.InvalidEventId => "A valid event is required.",
            _ => throw new InvalidOperationException($"Unexpected save result: {result}.")
        };
    }
}
