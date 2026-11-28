using XyzEvents.Domain.Enums;

namespace XyzEvents.Domain.Entities;

public class Booking
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EventId { get; set; }
    public Event Event { get; set; } = null!;

    public string ParticipantId { get; set; } = string.Empty;
    public ApplicationUser Participant { get; set; } = null!;

    public BookingStatus Status { get; set; } = BookingStatus.Confirmed;
    public DateTime BookedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CancelledAt { get; set; }
}