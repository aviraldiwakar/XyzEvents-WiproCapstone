using System.Linq.Expressions;
using Moq;
using XyzEvents.Application.DTOs;
using XyzEvents.Application.Services;
using XyzEvents.Domain.Entities;
using XyzEvents.Domain.Enums;
using XyzEvents.Domain.Interfaces;

namespace XyzEvents.UnitTests;

public class EventServiceTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly Mock<IGenericRepository<Event>> _eventsRepoMock = new();
    private readonly Mock<IGenericRepository<Booking>> _bookingsRepoMock = new();
    private readonly EventService _service;

    public EventServiceTests()
    {
        _unitOfWorkMock.Setup(u => u.Events).Returns(_eventsRepoMock.Object);
        _unitOfWorkMock.Setup(u => u.Bookings).Returns(_bookingsRepoMock.Object);

        _service = new EventService(_unitOfWorkMock.Object);
    }

    [Fact]
    public async Task CreateAsync_WhenEndDateBeforeStartDate_ShouldFail()
    {
        var request = new CreateEventRequest(
            "Invalid Event",
            "Description",
            EventCategory.Workshop,
            "Bengaluru",
            DateTime.UtcNow.AddDays(5),
            DateTime.UtcNow.AddDays(4),
            50
        );

        var (success, error, data) = await _service.CreateAsync(request, "organiser-1");

        Assert.False(success);
        Assert.Equal("End date/time must be after start date/time.", error);
        Assert.Null(data);
    }

    [Fact]
    public async Task PublishAsync_WhenCalledByDifferentOrganiser_ShouldFail()
    {
        var ev = new Event
        {
            Id = Guid.NewGuid(),
            OrganiserId = "organiser-1",
            Status = EventStatus.Draft
        };

        _eventsRepoMock.Setup(r => r.GetByIdAsync(ev.Id)).ReturnsAsync(ev);

        var (success, error) = await _service.PublishAsync(ev.Id, "organiser-2", isSuperAdmin: false);

        Assert.False(success);
        Assert.Equal("You are not authorised to publish this event.", error);
    }

    [Fact]
    public async Task UpdateAsync_WhenCapacityLowerThanConfirmedBookings_ShouldFail()
    {
        var ev = new Event
        {
            Id = Guid.NewGuid(),
            OrganiserId = "organiser-1",
            Capacity = 10,
            Status = EventStatus.Published
        };

        var confirmedBookings = new List<Booking>
        {
            new() { EventId = ev.Id, Status = BookingStatus.Confirmed },
            new() { EventId = ev.Id, Status = BookingStatus.Confirmed },
            new() { EventId = ev.Id, Status = BookingStatus.Confirmed }
        };

        _eventsRepoMock.Setup(r => r.GetByIdAsync(ev.Id)).ReturnsAsync(ev);
        _bookingsRepoMock.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Booking, bool>>>()))
            .ReturnsAsync((Expression<Func<Booking, bool>> pred) => confirmedBookings.Where(pred.Compile()).ToList());

        var request = new UpdateEventRequest(
            "Updated Event",
            "Desc",
            EventCategory.Conference,
            "Pune",
            DateTime.UtcNow.AddDays(2),
            DateTime.UtcNow.AddDays(3),
            Capacity: 2
        );

        var (success, error, _) = await _service.UpdateAsync(ev.Id, request, "organiser-1", isSuperAdmin: false);

        Assert.False(success);
        Assert.Contains("cannot be lower than current confirmed bookings", error);
    }
}