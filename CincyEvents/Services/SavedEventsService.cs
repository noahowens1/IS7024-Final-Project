using System.Security.Claims;
using CincyEvents.Data;
using CincyEvents.Models;
using Microsoft.EntityFrameworkCore;

namespace CincyEvents.Services;

public enum SaveEventResult
{
    Saved,
    AlreadySaved,
    EventNotFound,
    EventUnavailable,
    InvalidEventId
}

public enum RemoveSavedEventResult
{
    Removed,
    NotFound
}

public sealed record SavedEventDetails(
    int SavedEventId,
    int EventId,
    string Title,
    string? Category,
    DateTime StartAtUtc,
    DateTime? EndAtUtc,
    string? TimeZoneId,
    string? Venue,
    decimal? PriceMin,
    decimal? PriceMax,
    string? TicketUrl,
    bool IsSample);

public sealed class SavedEventsService(
    ApplicationDbContext dbContext,
    TimeProvider timeProvider)
{
    private const string CincinnatiTimeZoneId = "Eastern Standard Time";

    public async Task<SaveEventResult> SaveAsync(
        ClaimsPrincipal principal,
        int eventId,
        CancellationToken cancellationToken = default)
    {
        if (eventId <= 0)
        {
            return SaveEventResult.InvalidEventId;
        }

        var userId = GetUserId(principal);
        var @event = await dbContext.Events.SingleOrDefaultAsync(
            candidate => candidate.Id == eventId,
            cancellationToken);

        if (@event is null)
        {
            return SaveEventResult.EventNotFound;
        }

        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        if (@event.StartsAt <= nowUtc
            || @event.EndAtUtc is { } endAtUtc && endAtUtc <= nowUtc)
        {
            return SaveEventResult.EventUnavailable;
        }

        var alreadySaved = await dbContext.SavedEvents.AnyAsync(
            savedEvent => savedEvent.UserId == userId && savedEvent.EventId == eventId,
            cancellationToken);
        if (alreadySaved)
        {
            return SaveEventResult.AlreadySaved;
        }

        var savedEvent = new SavedEvent
        {
            UserId = userId,
            EventId = eventId,
            SavedAtUtc = nowUtc
        };
        dbContext.SavedEvents.Add(savedEvent);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return SaveEventResult.Saved;
        }
        catch (DbUpdateException)
        {
            dbContext.Entry(savedEvent).State = EntityState.Detached;
            var duplicateExists = await dbContext.SavedEvents.AnyAsync(
                item => item.UserId == userId && item.EventId == eventId,
                cancellationToken);
            if (duplicateExists)
            {
                return SaveEventResult.AlreadySaved;
            }

            throw;
        }
    }

    public async Task<SaveEventResult> SaveExternalAsync(
        ClaimsPrincipal principal,
        ExternalEvent externalEvent,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId(principal);
        if (string.IsNullOrWhiteSpace(externalEvent.Source)
            || string.IsNullOrWhiteSpace(externalEvent.ExternalId)
            || externalEvent.Source.Length > 450
            || externalEvent.ExternalId.Length > 450
            || string.IsNullOrWhiteSpace(externalEvent.Name)
            || externalEvent.StartsAt == default)
        {
            return SaveEventResult.InvalidEventId;
        }

        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var startAtUtc = externalEvent.StartsAt.UtcDateTime;
        var endAtUtc = externalEvent.EndsAt == default
            ? (DateTime?)null
            : externalEvent.EndsAt.UtcDateTime;
        if (startAtUtc <= nowUtc || endAtUtc <= nowUtc)
        {
            return SaveEventResult.EventUnavailable;
        }

        if (endAtUtc < startAtUtc)
        {
            return SaveEventResult.InvalidEventId;
        }

        var eventItem = await dbContext.Events.SingleOrDefaultAsync(
            candidate => candidate.Source == externalEvent.Source
                && candidate.ExternalId == externalEvent.ExternalId,
            cancellationToken);
        var isNewEvent = eventItem is null;
        eventItem ??= new Event
        {
            Name = externalEvent.Name,
            StartsAt = startAtUtc
        };
        ApplyExternalEventDetails(eventItem, externalEvent, startAtUtc, endAtUtc);

        if (isNewEvent)
        {
            dbContext.Events.Add(eventItem);
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException) when (isNewEvent)
        {
            dbContext.Entry(eventItem).State = EntityState.Detached;
            var concurrentEvent = await dbContext.Events.SingleOrDefaultAsync(
                candidate => candidate.Source == externalEvent.Source
                    && candidate.ExternalId == externalEvent.ExternalId,
                cancellationToken);
            if (concurrentEvent is null)
            {
                throw;
            }

            eventItem = concurrentEvent;
            ApplyExternalEventDetails(eventItem, externalEvent, startAtUtc, endAtUtc);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return await SaveAsync(principal, eventItem.Id, cancellationToken);
    }

    public async Task<IReadOnlyList<SavedEventDetails>> ListAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId(principal);
        var savedEvents = await dbContext.SavedEvents
            .AsNoTracking()
            .Where(savedEvent => savedEvent.UserId == userId)
            .OrderBy(savedEvent => savedEvent.Event.StartsAt)
            .Select(savedEvent => new SavedEventDetails(
                savedEvent.Id,
                savedEvent.EventId,
                savedEvent.Event.Name,
                savedEvent.Event.Category,
                savedEvent.Event.StartsAt,
                savedEvent.Event.EndAtUtc,
                savedEvent.Event.TimeZoneId,
                savedEvent.Event.Venue,
                savedEvent.Event.PriceMin,
                savedEvent.Event.PriceMax,
                savedEvent.Event.TicketUrl,
                savedEvent.Event.IsSample))
            .ToListAsync(cancellationToken);

        return savedEvents;
    }

    public async Task<RemoveSavedEventResult> RemoveAsync(
        ClaimsPrincipal principal,
        int savedEventId,
        CancellationToken cancellationToken = default)
    {
        if (savedEventId <= 0)
        {
            return RemoveSavedEventResult.NotFound;
        }

        var userId = GetUserId(principal);
        var savedEvent = await dbContext.SavedEvents.SingleOrDefaultAsync(
            candidate => candidate.Id == savedEventId && candidate.UserId == userId,
            cancellationToken);
        if (savedEvent is null)
        {
            return RemoveSavedEventResult.NotFound;
        }

        dbContext.SavedEvents.Remove(savedEvent);
        await dbContext.SaveChangesAsync(cancellationToken);
        return RemoveSavedEventResult.Removed;
    }

    private static string GetUserId(ClaimsPrincipal principal)
    {
        return principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException(
                "The authenticated principal does not contain a user identifier.");
    }

    private static void ApplyExternalEventDetails(
        Event eventItem,
        ExternalEvent externalEvent,
        DateTime startAtUtc,
        DateTime? endAtUtc)
    {
        var priceMin = externalEvent.Price is >= 0
            ? externalEvent.Price
            : null;
        var priceMax = externalEvent.MaxPrice is >= 0
            ? externalEvent.MaxPrice
            : null;
        if (priceMin.HasValue && priceMax < priceMin)
        {
            priceMax = null;
        }

        var venue = string.Join(
            ", ",
            new[] { externalEvent.Location, externalEvent.Address }
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Select(value => value.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase));
        if (venue.Length > 200)
        {
            venue = venue[..200].TrimEnd();
        }

        eventItem.Source = externalEvent.Source;
        eventItem.ExternalId = externalEvent.ExternalId;
        eventItem.Name = externalEvent.Name.Trim();
        eventItem.Description = string.IsNullOrWhiteSpace(externalEvent.Description)
            ? null
            : externalEvent.Description;
        eventItem.Category = string.IsNullOrWhiteSpace(externalEvent.Category)
            ? null
            : externalEvent.Category[..Math.Min(externalEvent.Category.Length, 100)];
        eventItem.StartsAt = startAtUtc;
        eventItem.EndAtUtc = endAtUtc;
        eventItem.TimeZoneId = CincinnatiTimeZoneId;
        eventItem.Venue = string.IsNullOrWhiteSpace(venue) ? null : venue;
        eventItem.PriceMin = priceMin;
        eventItem.PriceMax = priceMax;
        eventItem.TicketUrl = IsHttpUrl(externalEvent.EventUrl)
            && externalEvent.EventUrl.Length <= 2048
                ? externalEvent.EventUrl
                : null;
        eventItem.IsSample = false;
    }

    private static bool IsHttpUrl(string value)
    {
        return Uri.TryCreate(value, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }
}
