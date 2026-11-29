using XyzEvents.Domain.Entities;
using XyzEvents.Domain.Interfaces;
using XyzEvents.Infrastructure.Data;

namespace XyzEvents.Infrastructure.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;

    public UnitOfWork(AppDbContext context)
    {
        _context = context;
        Events = new GenericRepository<Event>(_context);
        Bookings = new GenericRepository<Booking>(_context);
        WaitlistEntries = new GenericRepository<WaitlistEntry>(_context);
        Notifications = new GenericRepository<Notification>(_context);
    }

    public IGenericRepository<Event> Events { get; }
    public IGenericRepository<Booking> Bookings { get; }
    public IGenericRepository<WaitlistEntry> WaitlistEntries { get; }
    public IGenericRepository<Notification> Notifications { get; }

    public async Task<int> SaveChangesAsync() => await _context.SaveChangesAsync();

    public void Dispose() => _context.Dispose();
}