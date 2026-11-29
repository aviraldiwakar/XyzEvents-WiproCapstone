using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using XyzEvents.Application.DTOs;
using XyzEvents.Application.Interfaces;
using XyzEvents.Domain.Enums;

namespace XyzEvents.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EventsController : ControllerBase
{
    private readonly IEventService _eventService;

    public EventsController(IEventService eventService)
    {
        _eventService = eventService;
    }

    [HttpGet]
    public async Task<IActionResult> GetPublished([FromQuery] EventCategory? category, [FromQuery] string? search)
    {
        var events = await _eventService.GetPublishedEventsAsync(category, search);
        return Ok(events);
    }

    [Authorize(Roles = "Organiser,SuperAdmin")]
    [HttpGet("manage")]
    public async Task<IActionResult> GetManaged()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isSuperAdmin = User.IsInRole("SuperAdmin");
        var events = await _eventService.GetManagedEventsAsync(userId, isSuperAdmin);
        return Ok(events);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var ev = await _eventService.GetByIdAsync(id);
        return ev is null ? NotFound(new { message = "Event not found." }) : Ok(ev);
    }

    [Authorize(Roles = "Organiser,SuperAdmin")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateEventRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var (success, error, data) = await _eventService.CreateAsync(request, userId);

        if (!success) return BadRequest(new { message = error });
        return CreatedAtAction(nameof(GetById), new { id = data!.Id }, data);
    }

    [Authorize(Roles = "Organiser,SuperAdmin")]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateEventRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isSuperAdmin = User.IsInRole("SuperAdmin");
        var (success, error, data) = await _eventService.UpdateAsync(id, request, userId, isSuperAdmin);

        if (!success) return BadRequest(new { message = error });
        return Ok(data);
    }

    [Authorize(Roles = "Organiser,SuperAdmin")]
    [HttpPatch("{id:guid}/publish")]
    public async Task<IActionResult> Publish(Guid id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isSuperAdmin = User.IsInRole("SuperAdmin");
        var (success, error) = await _eventService.PublishAsync(id, userId, isSuperAdmin);

        if (!success) return BadRequest(new { message = error });
        return Ok(new { message = "Event published successfully." });
    }

    [Authorize(Roles = "Organiser,SuperAdmin")]
    [HttpPatch("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isSuperAdmin = User.IsInRole("SuperAdmin");
        var (success, error) = await _eventService.CancelAsync(id, userId, isSuperAdmin);

        if (!success) return BadRequest(new { message = error });
        return Ok(new { message = "Event cancelled and participants notified." });
    }

    [Authorize(Roles = "Organiser,SuperAdmin")]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isSuperAdmin = User.IsInRole("SuperAdmin");
        var (success, error) = await _eventService.DeleteAsync(id, userId, isSuperAdmin);

        if (!success) return BadRequest(new { message = error });
        return NoContent();
    }
}