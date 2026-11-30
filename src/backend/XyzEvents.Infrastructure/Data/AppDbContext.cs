using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using XyzEvents.Domain.Entities;
using XyzEvents.Domain.Enums;

namespace XyzEvents.Infrastructure.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Event> Events => Set<Event>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<WaitlistEntry> WaitlistEntries => Set<WaitlistEntry>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Event>(entity =>
        {
            entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Location).IsRequired().HasMaxLength(250);

            entity.HasOne(e => e.Organiser)
                  .WithMany(u => u.OrganisedEvents)
                  .HasForeignKey(e => e.OrganiserId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Booking>(entity =>
        {
            entity.HasOne(b => b.Event)
                  .WithMany(e => e.Bookings)
                  .HasForeignKey(b => b.EventId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(b => b.Participant)
                  .WithMany(u => u.Bookings)
                  .HasForeignKey(b => b.ParticipantId)
                  .OnDelete(DeleteBehavior.Restrict);

            // Prevent duplicate active bookings for the same event and participant
            entity.HasIndex(b => new { b.EventId, b.ParticipantId })
                  .IsUnique()
                  .HasFilter($"\"Status\" = {(int)BookingStatus.Confirmed}");
        });

        builder.Entity<WaitlistEntry>(entity =>
        {
            entity.HasOne(w => w.Event)
                  .WithMany(e => e.WaitlistEntries)
                  .HasForeignKey(w => w.EventId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(w => w.Participant)
                  .WithMany()
                  .HasForeignKey(w => w.ParticipantId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Notification>(entity =>
        {
            entity.Property(n => n.Message).IsRequired().HasMaxLength(500);

            entity.HasOne(n => n.User)
                  .WithMany(u => u.Notifications)
                  .HasForeignKey(n => n.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}