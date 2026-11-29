using XyzEvents.Application.DTOs;

namespace XyzEvents.Application.Interfaces;

public interface IBookingService
{
    Task<(bool Success, string? Error, BookEventResult? Data)> BookEventAsync(Guid eventId, string participantId);
    Task<(bool Success, string? Error)> CancelBookingAsync(Guid bookingId, string userId, bool isAdminOrOrganiser);
    Task<(bool Success, string? Error)> MarkAttendedAsync(Guid bookingId, string userId, bool isSuperAdmin);
    Task<IEnumerable<BookingResponse>> GetMyBookingsAsync(string participantId);
    Task<IEnumerable<WaitlistResponse>> GetMyWaitlistAsync(string participantId);
    Task<(bool Success, string? Error, IEnumerable<BookingResponse>? Data)> GetEventBookingsAsync(Guid eventId, string userId, bool isSuperAdmin);
}