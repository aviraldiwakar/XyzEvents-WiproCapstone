using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using XyzEvents.Domain.Enums;
using XyzEvents.Domain.Interfaces;

namespace XyzEvents.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Organiser,SuperAdmin")]
public class ReportsController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;

    public ReportsController(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboardSummary()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isSuperAdmin = User.IsInRole("SuperAdmin");

        var events = isSuperAdmin
            ? (await _unitOfWork.Events.GetAllAsync()).ToList()
            : (await _unitOfWork.Events.FindAsync(e => e.OrganiserId == userId)).ToList();

        var eventIds = events.Select(e => e.Id).ToHashSet();
        var bookings = (await _unitOfWork.Bookings.GetAllAsync())
            .Where(b => eventIds.Contains(b.EventId))
            .ToList();

        var waitlist = (await _unitOfWork.WaitlistEntries.GetAllAsync())
            .Where(w => eventIds.Contains(w.EventId) && !w.IsPromoted)
            .ToList();

        return Ok(new
        {
            TotalEvents = events.Count,
            PublishedEvents = events.Count(e => e.Status == EventStatus.Published),
            DraftEvents = events.Count(e => e.Status == EventStatus.Draft),
            CancelledEvents = events.Count(e => e.Status == EventStatus.Cancelled),
            TotalConfirmedBookings = bookings.Count(b => b.Status == BookingStatus.Confirmed),
            TotalAttended = bookings.Count(b => b.Status == BookingStatus.Attended),
            TotalCancelledBookings = bookings.Count(b => b.Status == BookingStatus.Cancelled),
            ActiveWaitlistCount = waitlist.Count
        });
    }

    [HttpGet("attendance")]
    public async Task<IActionResult> GetAttendanceReport()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isSuperAdmin = User.IsInRole("SuperAdmin");

        var events = isSuperAdmin
            ? (await _unitOfWork.Events.GetAllAsync()).ToList()
            : (await _unitOfWork.Events.FindAsync(e => e.OrganiserId == userId)).ToList();

        var bookings = (await _unitOfWork.Bookings.GetAllAsync()).ToList();

        var report = events.OrderByDescending(e => e.StartDateTime).Select(ev =>
        {
            var evBookings = bookings.Where(b => b.EventId == ev.Id).ToList();
            var confirmed = evBookings.Count(b => b.Status == BookingStatus.Confirmed);
            var attended = evBookings.Count(b => b.Status == BookingStatus.Attended);
            var cancelled = evBookings.Count(b => b.Status == BookingStatus.Cancelled);

            return new
            {
                ev.Id,
                ev.Title,
                Category = ev.Category.ToString(),
                Status = ev.Status.ToString(),
                ev.StartDateTime,
                ev.Capacity,
                Confirmed = confirmed,
                Attended = attended,
                Cancelled = cancelled,
                OccupancyRatePercent = ev.Capacity > 0
                    ? Math.Round((double)(confirmed + attended) / ev.Capacity * 100, 1)
                    : 0
            };
        });

        return Ok(report);
    }
}