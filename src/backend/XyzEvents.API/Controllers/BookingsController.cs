using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using XyzEvents.Application.Interfaces;

namespace XyzEvents.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BookingsController : ControllerBase
{
    private readonly IBookingService _bookingService;

    public BookingsController(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    [HttpPost("event/{eventId:guid}")]
    public async Task<IActionResult> BookEvent(Guid eventId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var (success, error, data) = await _bookingService.BookEventAsync(eventId, userId);

        if (!success) return BadRequest(new { message = error });
        return Ok(data);
    }

    [HttpPatch("{bookingId:guid}/cancel")]
    public async Task<IActionResult> CancelBooking(Guid bookingId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isAdminOrOrganiser = User.IsInRole("SuperAdmin") || User.IsInRole("Organiser");
        var (success, error) = await _bookingService.CancelBookingAsync(bookingId, userId, isAdminOrOrganiser);

        if (!success) return BadRequest(new { message = error });
        return Ok(new { message = "Booking cancelled successfully." });
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMyBookings()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var bookings = await _bookingService.GetMyBookingsAsync(userId);
        return Ok(bookings);
    }

    [HttpGet("my-waitlist")]
    public async Task<IActionResult> GetMyWaitlist()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var waitlist = await _bookingService.GetMyWaitlistAsync(userId);
        return Ok(waitlist);
    }

    [Authorize(Roles = "Organiser,SuperAdmin")]
    [HttpGet("event/{eventId:guid}")]
    public async Task<IActionResult> GetEventBookings(Guid eventId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isSuperAdmin = User.IsInRole("SuperAdmin");
        var (success, error, data) = await _bookingService.GetEventBookingsAsync(eventId, userId, isSuperAdmin);

        if (!success) return BadRequest(new { message = error });
        return Ok(data);
    }

    [Authorize(Roles = "Organiser,SuperAdmin")]
    [HttpPatch("{bookingId:guid}/attend")]
    public async Task<IActionResult> MarkAttended(Guid bookingId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isSuperAdmin = User.IsInRole("SuperAdmin");
        var (success, error) = await _bookingService.MarkAttendedAsync(bookingId, userId, isSuperAdmin);

        if (!success) return BadRequest(new { message = error });
        return Ok(new { message = "Participant marked as attended." });
    }
}