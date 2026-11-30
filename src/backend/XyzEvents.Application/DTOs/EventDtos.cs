using System.ComponentModel.DataAnnotations;
using XyzEvents.Domain.Enums;

namespace XyzEvents.Application.DTOs;

public record CreateEventRequest(
    [Required, MaxLength(200)] string Title,
    [Required] string Description,
    [Required] EventCategory Category,
    [Required, MaxLength(250)] string Location,
    [Required] DateTime StartDateTime,
    [Required] DateTime EndDateTime,
    [Range(1, 100000)] int Capacity
);

public record UpdateEventRequest(
    [Required, MaxLength(200)] string Title,
    [Required] string Description,
    [Required] EventCategory Category,
    [Required, MaxLength(250)] string Location,
    [Required] DateTime StartDateTime,
    [Required] DateTime EndDateTime,
    [Range(1, 100000)] int Capacity
);

public record EventResponse(
    Guid Id,
    string Title,
    string Description,
    string Category,
    string Location,
    DateTime StartDateTime,
    DateTime EndDateTime,
    int Capacity,
    int ConfirmedBookings,
    int AvailableSeats,
    string Status,
    string OrganiserId,
    DateTime CreatedAt
);