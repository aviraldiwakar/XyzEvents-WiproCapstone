using XyzEvents.Application.DTOs;
using XyzEvents.Application.Interfaces;
using XyzEvents.Domain.Entities;
using XyzEvents.Domain.Enums;
using XyzEvents.Domain.Interfaces;

namespace XyzEvents.Application.Services;

public class BookingService : IBookingService
{
    private readonly IUnitOfWork _unitOfWork;

    public BookingService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<(bool Success, string? Error, BookEventResult? Data)> BookEventAsync(
        Guid eventId, string participantId)
    {
        var ev = await _unitOfWork.Events.GetByIdAsync(eventId);
        if (ev is null)
            return (false, "Event not found.", null);

        if (ev.Status != EventStatus.Published)
            return (false, "Only published events can be booked.", null);

        if (ev.EndDateTime <= DateTime.UtcNow)
            return (false, "This event has already ended.", null);

        // Prevent duplicate confirmed booking
        var existingBookings = await _unitOfWork.Bookings.FindAsync(
            b => b.EventId == eventId &&
                 b.ParticipantId == participantId &&
                 b.Status == BookingStatus.Confirmed);

        if (existingBookings.Any())
            return (false, "You already have a confirmed booking for this event.", null);

        // Check seat capacity
        var confirmedCount = (await _unitOfWork.Bookings.FindAsync(
            b => b.EventId == eventId && b.Status == BookingStatus.Confirmed)).Count();

        if (confirmedCount < ev.Capacity)
        {
            var booking = new Booking
            {
                EventId = eventId,
                ParticipantId = participantId,
                Status = BookingStatus.Confirmed,
                BookedAt = DateTime.UtcNow
            };

            await _unitOfWork.Bookings.AddAsync(booking);
            await _unitOfWork.Notifications.AddAsync(new Notification
            {
                UserId = participantId,
                Message = $"Booking confirmed for '{ev.Title}' on {ev.StartDateTime:dd MMM yyyy HH:mm} UTC.",
                Type = NotificationType.BookingConfirmation
            });

            await _unitOfWork.SaveChangesAsync();

            var response = MapBooking(booking, ev);
            return (true, null, new BookEventResult(false, "Booking confirmed.", response, null));
        }

        // Event is full -> add to waitlist
        var existingWaitlist = await _unitOfWork.WaitlistEntries.FindAsync(
            w => w.EventId == eventId &&
                 w.ParticipantId == participantId &&
                 !w.IsPromoted);

        if (existingWaitlist.Any())
            return (false, "You are already on the waitlist for this event.", null);

        var activeWaitlist = await _unitOfWork.WaitlistEntries.FindAsync(
            w => w.EventId == eventId && !w.IsPromoted);

        var nextPosition = activeWaitlist.Any() ? activeWaitlist.Max(w => w.Position) + 1 : 1;

        var waitlistEntry = new WaitlistEntry
        {
            EventId = eventId,
            ParticipantId = participantId,
            Position = nextPosition,
            JoinedAt = DateTime.UtcNow,
            IsPromoted = false
        };

        await _unitOfWork.WaitlistEntries.AddAsync(waitlistEntry);
        await _unitOfWork.Notifications.AddAsync(new Notification
        {
            UserId = participantId,
            Message = $"'{ev.Title}' is currently full. You have been added to the waitlist at position #{nextPosition}.",
            Type = NotificationType.BookingConfirmation
        });

        await _unitOfWork.SaveChangesAsync();

        var waitlistResponse = new WaitlistResponse(
            waitlistEntry.Id, ev.Id, ev.Title, waitlistEntry.Position, waitlistEntry.JoinedAt, waitlistEntry.IsPromoted);

        return (true, null, new BookEventResult(
            true, $"Event is full. Added to waitlist at position #{nextPosition}.", null, waitlistResponse));
    }

    public async Task<(bool Success, string? Error)> CancelBookingAsync(
        Guid bookingId, string userId, bool isAdminOrOrganiser)
    {
        var booking = await _unitOfWork.Bookings.GetByIdAsync(bookingId);
        if (booking is null)
            return (false, "Booking not found.");

        if (!isAdminOrOrganiser && booking.ParticipantId != userId)
            return (false, "You are not authorised to cancel this booking.");

        if (booking.Status != BookingStatus.Confirmed)
            return (false, "Only confirmed bookings can be cancelled.");

        var ev = await _unitOfWork.Events.GetByIdAsync(booking.EventId);

        booking.Status = BookingStatus.Cancelled;
        booking.CancelledAt = DateTime.UtcNow;
        _unitOfWork.Bookings.Update(booking);

        await _unitOfWork.Notifications.AddAsync(new Notification
        {
            UserId = booking.ParticipantId,
            Message = $"Your booking for '{ev?.Title ?? "the event"}' has been cancelled.",
            Type = NotificationType.CancellationAlert
        });

        // Auto-promote the next person in the waitlist if event is still published
        if (ev is not null && ev.Status == EventStatus.Published)
        {
            var nextInLine = (await _unitOfWork.WaitlistEntries.FindAsync(
                w => w.EventId == booking.EventId && !w.IsPromoted))
                .OrderBy(w => w.Position)
                .ThenBy(w => w.JoinedAt)
                .FirstOrDefault();

            if (nextInLine is not null)
            {
                nextInLine.IsPromoted = true;
                _unitOfWork.WaitlistEntries.Update(nextInLine);

                var promotedBooking = new Booking
                {
                    EventId = booking.EventId,
                    ParticipantId = nextInLine.ParticipantId,
                    Status = BookingStatus.Confirmed,
                    BookedAt = DateTime.UtcNow
                };

                await _unitOfWork.Bookings.AddAsync(promotedBooking);
                await _unitOfWork.Notifications.AddAsync(new Notification
                {
                    UserId = nextInLine.ParticipantId,
                    Message = $"Good news! A seat opened up and your waitlisted spot for '{ev.Title}' is now confirmed.",
                    Type = NotificationType.WaitlistPromotion
                });
            }
        }

        await _unitOfWork.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> MarkAttendedAsync(
        Guid bookingId, string userId, bool isSuperAdmin)
    {
        var booking = await _unitOfWork.Bookings.GetByIdAsync(bookingId);
        if (booking is null)
            return (false, "Booking not found.");

        var ev = await _unitOfWork.Events.GetByIdAsync(booking.EventId);
        if (ev is null)
            return (false, "Event not found.");

        if (!isSuperAdmin && ev.OrganiserId != userId)
            return (false, "You are not authorised to mark attendance for this event.");

        if (booking.Status != BookingStatus.Confirmed)
            return (false, "Only confirmed bookings can be marked as attended.");

        booking.Status = BookingStatus.Attended;
        _unitOfWork.Bookings.Update(booking);
        await _unitOfWork.SaveChangesAsync();

        return (true, null);
    }

    public async Task<IEnumerable<BookingResponse>> GetMyBookingsAsync(string participantId)
    {
        var bookings = await _unitOfWork.Bookings.FindAsync(b => b.ParticipantId == participantId);
        var events = (await _unitOfWork.Events.GetAllAsync()).ToDictionary(e => e.Id);

        return bookings
            .OrderByDescending(b => b.BookedAt)
            .Select(b => MapBooking(b, events.GetValueOrDefault(b.EventId)));
    }

    public async Task<IEnumerable<WaitlistResponse>> GetMyWaitlistAsync(string participantId)
    {
        var entries = await _unitOfWork.WaitlistEntries.FindAsync(
            w => w.ParticipantId == participantId && !w.IsPromoted);
        var events = (await _unitOfWork.Events.GetAllAsync()).ToDictionary(e => e.Id);

        return entries
            .OrderBy(w => w.JoinedAt)
            .Select(w => new WaitlistResponse(
                w.Id,
                w.EventId,
                events.TryGetValue(w.EventId, out var ev) ? ev.Title : "Unknown Event",
                w.Position,
                w.JoinedAt,
                w.IsPromoted));
    }

    public async Task<(bool Success, string? Error, IEnumerable<BookingResponse>? Data)> GetEventBookingsAsync(
        Guid eventId, string userId, bool isSuperAdmin)
    {
        var ev = await _unitOfWork.Events.GetByIdAsync(eventId);
        if (ev is null)
            return (false, "Event not found.", null);

        if (!isSuperAdmin && ev.OrganiserId != userId)
            return (false, "You are not authorised to view bookings for this event.", null);

        var bookings = await _unitOfWork.Bookings.FindAsync(b => b.EventId == eventId);
        var result = bookings
            .OrderByDescending(b => b.BookedAt)
            .Select(b => MapBooking(b, ev));

        return (true, null, result);
    }

    private static BookingResponse MapBooking(Booking booking, Event? ev) =>
        new(
            booking.Id,
            booking.EventId,
            ev?.Title ?? "Unknown Event",
            ev?.StartDateTime ?? DateTime.MinValue,
            ev?.Location ?? string.Empty,
            booking.ParticipantId,
            booking.Status.ToString(),
            booking.BookedAt,
            booking.CancelledAt
        );
}