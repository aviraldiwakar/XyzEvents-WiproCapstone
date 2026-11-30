using XyzEvents.Application.DTOs;
using XyzEvents.Domain.Enums;

namespace XyzEvents.Application.Interfaces;

public interface IEventService
{
    Task<IEnumerable<EventResponse>> GetPublishedEventsAsync(EventCategory? category, string? search);
    Task<IEnumerable<EventResponse>> GetManagedEventsAsync(string userId, bool isSuperAdmin);
    Task<EventResponse?> GetByIdAsync(Guid id);
    Task<(bool Success, string? Error, EventResponse? Data)> CreateAsync(CreateEventRequest request, string organiserId);
    Task<(bool Success, string? Error, EventResponse? Data)> UpdateAsync(Guid id, UpdateEventRequest request, string userId, bool isSuperAdmin);
    Task<(bool Success, string? Error)> PublishAsync(Guid id, string userId, bool isSuperAdmin);
    Task<(bool Success, string? Error)> CancelAsync(Guid id, string userId, bool isSuperAdmin);
    Task<(bool Success, string? Error)> DeleteAsync(Guid id, string userId, bool isSuperAdmin);
}