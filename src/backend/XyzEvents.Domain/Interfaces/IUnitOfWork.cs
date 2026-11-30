using XyzEvents.Domain.Entities;

namespace XyzEvents.Domain.Interfaces;

public interface IUnitOfWork : IDisposable
{
    IGenericRepository<Event> Events { get; }
    IGenericRepository<Booking> Bookings { get; }
    IGenericRepository<WaitlistEntry> WaitlistEntries { get; }
    IGenericRepository<Notification> Notifications { get; }

    Task<int> SaveChangesAsync();
}