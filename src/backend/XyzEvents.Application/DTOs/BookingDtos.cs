namespace XyzEvents.Application.DTOs;

public record BookingResponse(
    Guid Id,
    Guid EventId,
    string EventTitle,
    DateTime EventStartDateTime,
    string EventLocation,
    string ParticipantId,
    string Status,
    DateTime BookedAt,
    DateTime? CancelledAt
);

public record WaitlistResponse(
    Guid Id,
    Guid EventId,
    string EventTitle,
    int Position,
    DateTime JoinedAt,
    bool IsPromoted
);

public record BookEventResult(
    bool IsWaitlisted,
    string Message,
    BookingResponse? Booking,
    WaitlistResponse? WaitlistEntry
);