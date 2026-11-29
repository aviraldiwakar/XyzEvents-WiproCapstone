using XyzEvents.Application.DTOs;
using XyzEvents.Application.Interfaces;
using XyzEvents.Domain.Entities;
using XyzEvents.Domain.Enums;
using XyzEvents.Domain.Interfaces;

namespace XyzEvents.Application.Services;

public class EventService : IEventService
{
    private readonly IUnitOfWork _unitOfWork;

    public EventService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<EventResponse>> GetPublishedEventsAsync(EventCategory? category, string? search)
    {
        var events = await _unitOfWork.Events.FindAsync(e => e.Status == EventStatus.Published);

        if (category.HasValue)
            events = events.Where(e => e.Category == category.Value);

        if (!string.IsNullOrWhiteSpace(search))
            events = events.Where(e =>
                e.Title.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                e.Location.Contains(search, StringComparison.OrdinalIgnoreCase));

        var confirmedBookings = await _unitOfWork.Bookings.FindAsync(b => b.Status == BookingStatus.Confirmed);
        var bookingCounts = confirmedBookings
            .GroupBy(b => b.EventId)
            .ToDictionary(g => g.Key, g => g.Count());

        return events
            .OrderBy(e => e.StartDateTime)
            .Select(e => MapToResponse(e, bookingCounts.GetValueOrDefault(e.Id, 0)));
    }

    public async Task<IEnumerable<EventResponse>> GetManagedEventsAsync(string userId, bool isSuperAdmin)
    {
        var events = isSuperAdmin
            ? await _unitOfWork.Events.GetAllAsync()
            : await _unitOfWork.Events.FindAsync(e => e.OrganiserId == userId);

        var confirmedBookings = await _unitOfWork.Bookings.FindAsync(b => b.Status == BookingStatus.Confirmed);
        var bookingCounts = confirmedBookings
            .GroupBy(b => b.EventId)
            .ToDictionary(g => g.Key, g => g.Count());

        return events
            .OrderByDescending(e => e.CreatedAt)
            .Select(e => MapToResponse(e, bookingCounts.GetValueOrDefault(e.Id, 0)));
    }

    public async Task<EventResponse?> GetByIdAsync(Guid id)
    {
        var ev = await _unitOfWork.Events.GetByIdAsync(id);
        if (ev is null) return null;

        var bookings = await _unitOfWork.Bookings.FindAsync(
            b => b.EventId == id && b.Status == BookingStatus.Confirmed);

        return MapToResponse(ev, bookings.Count());
    }

    public async Task<(bool Success, string? Error, EventResponse? Data)> CreateAsync(
        CreateEventRequest request, string organiserId)
    {
        if (request.EndDateTime <= request.StartDateTime)
            return (false, "End date/time must be after start date/time.", null);

        var ev = new Event
        {
            Title = request.Title,
            Description = request.Description,
            Category = request.Category,
            Location = request.Location,
            StartDateTime = DateTime.SpecifyKind(request.StartDateTime, DateTimeKind.Utc),
            EndDateTime = DateTime.SpecifyKind(request.EndDateTime, DateTimeKind.Utc),
            Capacity = request.Capacity,
            Status = EventStatus.Draft,
            OrganiserId = organiserId
        };

        await _unitOfWork.Events.AddAsync(ev);
        await _unitOfWork.SaveChangesAsync();

        return (true, null, MapToResponse(ev, 0));
    }

    public async Task<(bool Success, string? Error, EventResponse? Data)> UpdateAsync(
        Guid id, UpdateEventRequest request, string userId, bool isSuperAdmin)
    {
        var ev = await _unitOfWork.Events.GetByIdAsync(id);
        if (ev is null) return (false, "Event not found.", null);

        if (!isSuperAdmin && ev.OrganiserId != userId)
            return (false, "You are not authorised to modify this event.", null);

        if (request.EndDateTime <= request.StartDateTime)
            return (false, "End date/time must be after start date/time.", null);

        var confirmedCount = (await _unitOfWork.Bookings.FindAsync(
            b => b.EventId == id && b.Status == BookingStatus.Confirmed)).Count();

        if (request.Capacity < confirmedCount)
            return (false, $"Capacity cannot be lower than current confirmed bookings ({confirmedCount}).", null);

        ev.Title = request.Title;
        ev.Description = request.Description;
        ev.Category = request.Category;
        ev.Location = request.Location;
        ev.StartDateTime = DateTime.SpecifyKind(request.StartDateTime, DateTimeKind.Utc);
        ev.EndDateTime = DateTime.SpecifyKind(request.EndDateTime, DateTimeKind.Utc);
        ev.Capacity = request.Capacity;

        _unitOfWork.Events.Update(ev);
        await _unitOfWork.SaveChangesAsync();

        return (true, null, MapToResponse(ev, confirmedCount));
    }

    public async Task<(bool Success, string? Error)> PublishAsync(Guid id, string userId, bool isSuperAdmin)
    {
        var ev = await _unitOfWork.Events.GetByIdAsync(id);
        if (ev is null) return (false, "Event not found.");

        if (!isSuperAdmin && ev.OrganiserId != userId)
            return (false, "You are not authorised to publish this event.");

        if (ev.Status != EventStatus.Draft)
            return (false, "Only draft events can be published.");

        ev.Status = EventStatus.Published;
        _unitOfWork.Events.Update(ev);
        await _unitOfWork.SaveChangesAsync();

        return (true, null);
    }

    public async Task<(bool Success, string? Error)> CancelAsync(Guid id, string userId, bool isSuperAdmin)
    {
        var ev = await _unitOfWork.Events.GetByIdAsync(id);
        if (ev is null) return (false, "Event not found.");

        if (!isSuperAdmin && ev.OrganiserId != userId)
            return (false, "You are not authorised to cancel this event.");

        if (ev.Status == EventStatus.Cancelled)
            return (false, "Event is already cancelled.");

        ev.Status = EventStatus.Cancelled;
        _unitOfWork.Events.Update(ev);

        // Notify all confirmed participants about the cancellation
        var confirmedBookings = await _unitOfWork.Bookings.FindAsync(
            b => b.EventId == id && b.Status == BookingStatus.Confirmed);

        foreach (var booking in confirmedBookings)
        {
            booking.Status = BookingStatus.Cancelled;
            booking.CancelledAt = DateTime.UtcNow;
            _unitOfWork.Bookings.Update(booking);

            await _unitOfWork.Notifications.AddAsync(new Notification
            {
                UserId = booking.ParticipantId,
                Message = $"Event '{ev.Title}' has been cancelled by the organiser.",
                Type = NotificationType.CancellationAlert
            });
        }

        await _unitOfWork.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(Guid id, string userId, bool isSuperAdmin)
    {
        var ev = await _unitOfWork.Events.GetByIdAsync(id);
        if (ev is null) return (false, "Event not found.");

        if (!isSuperAdmin && ev.OrganiserId != userId)
            return (false, "You are not authorised to delete this event.");

        if (ev.Status != EventStatus.Draft && !isSuperAdmin)
            return (false, "Only draft events can be deleted. Cancel published events instead.");

        _unitOfWork.Events.Remove(ev);
        await _unitOfWork.SaveChangesAsync();
        return (true, null);
    }

    private static EventResponse MapToResponse(Event ev, int confirmedCount) =>
        new(
            ev.Id,
            ev.Title,
            ev.Description,
            ev.Category.ToString(),
            ev.Location,
            ev.StartDateTime,
            ev.EndDateTime,
            ev.Capacity,
            confirmedCount,
            Math.Max(0, ev.Capacity - confirmedCount),
            ev.Status.ToString(),
            ev.OrganiserId,
            ev.CreatedAt
        );
}