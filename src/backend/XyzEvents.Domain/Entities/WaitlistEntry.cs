namespace XyzEvents.Domain.Entities;

public class WaitlistEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EventId { get; set; }
    public Event Event { get; set; } = null!;

    public string ParticipantId { get; set; } = string.Empty;
    public ApplicationUser Participant { get; set; } = null!;

    public int Position { get; set; }
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    public bool IsPromoted { get; set; } = false;
}