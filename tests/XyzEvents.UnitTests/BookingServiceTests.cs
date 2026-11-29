using System.Linq.Expressions;
using Moq;
using XyzEvents.Application.Services;
using XyzEvents.Domain.Entities;
using XyzEvents.Domain.Enums;
using XyzEvents.Domain.Interfaces;

namespace XyzEvents.UnitTests;

public class BookingServiceTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly Mock<IGenericRepository<Event>> _eventsRepoMock = new();
    private readonly Mock<IGenericRepository<Booking>> _bookingsRepoMock = new();
    private readonly Mock<IGenericRepository<WaitlistEntry>> _waitlistRepoMock = new();
    private readonly Mock<IGenericRepository<Notification>> _notificationsRepoMock = new();
    private readonly BookingService _service;

    public BookingServiceTests()
    {
        _unitOfWorkMock.Setup(u => u.Events).Returns(_eventsRepoMock.Object);
        _unitOfWorkMock.Setup(u => u.Bookings).Returns(_bookingsRepoMock.Object);
        _unitOfWorkMock.Setup(u => u.WaitlistEntries).Returns(_waitlistRepoMock.Object);
        _unitOfWorkMock.Setup(u => u.Notifications).Returns(_notificationsRepoMock.Object);

        _service = new BookingService(_unitOfWorkMock.Object);
    }

    [Fact]
    public async Task BookEventAsync_WhenSeatsAvailable_ShouldConfirmBookingAndNotify()
    {
        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Title = "DotNet Conf India",
            Status = EventStatus.Published,
            Capacity = 2,
            StartDateTime = DateTime.UtcNow.AddDays(5),
            EndDateTime = DateTime.UtcNow.AddDays(6)
        };

        var bookings = new List<Booking>();
        _eventsRepoMock.Setup(r => r.GetByIdAsync(ev.Id)).ReturnsAsync(ev);
        _bookingsRepoMock.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Booking, bool>>>()))
            .ReturnsAsync((Expression<Func<Booking, bool>> pred) => bookings.Where(pred.Compile()).ToList());

        var (success, error, data) = await _service.BookEventAsync(ev.Id, "user-1");

        Assert.True(success);
        Assert.Null(error);
        Assert.NotNull(data);
        Assert.False(data!.IsWaitlisted);
        Assert.NotNull(data.Booking);
        _bookingsRepoMock.Verify(r => r.AddAsync(It.IsAny<Booking>()), Times.Once);
        _notificationsRepoMock.Verify(r => r.AddAsync(It.IsAny<Notification>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task BookEventAsync_WhenDuplicateBookingExists_ShouldFail()
    {
        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Title = "Cloud Workshop",
            Status = EventStatus.Published,
            Capacity = 10,
            StartDateTime = DateTime.UtcNow.AddDays(2),
            EndDateTime = DateTime.UtcNow.AddDays(3)
        };

        var bookings = new List<Booking>
        {
            new() { EventId = ev.Id, ParticipantId = "user-1", Status = BookingStatus.Confirmed }
        };

        _eventsRepoMock.Setup(r => r.GetByIdAsync(ev.Id)).ReturnsAsync(ev);
        _bookingsRepoMock.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Booking, bool>>>()))
            .ReturnsAsync((Expression<Func<Booking, bool>> pred) => bookings.Where(pred.Compile()).ToList());

        var (success, error, data) = await _service.BookEventAsync(ev.Id, "user-1");

        Assert.False(success);
        Assert.Contains("already have a confirmed booking", error);
        Assert.Null(data);
    }

    [Fact]
    public async Task BookEventAsync_WhenEventIsFull_ShouldAddToWaitlist()
    {
        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Title = "AI Hackathon",
            Status = EventStatus.Published,
            Capacity = 1,
            StartDateTime = DateTime.UtcNow.AddDays(3),
            EndDateTime = DateTime.UtcNow.AddDays(4)
        };

        var bookings = new List<Booking>
        {
            new() { EventId = ev.Id, ParticipantId = "user-1", Status = BookingStatus.Confirmed }
        };
        var waitlist = new List<WaitlistEntry>();

        _eventsRepoMock.Setup(r => r.GetByIdAsync(ev.Id)).ReturnsAsync(ev);
        _bookingsRepoMock.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Booking, bool>>>()))
            .ReturnsAsync((Expression<Func<Booking, bool>> pred) => bookings.Where(pred.Compile()).ToList());
        _waitlistRepoMock.Setup(r => r.FindAsync(It.IsAny<Expression<Func<WaitlistEntry, bool>>>()))
            .ReturnsAsync((Expression<Func<WaitlistEntry, bool>> pred) => waitlist.Where(pred.Compile()).ToList());

        var (success, error, data) = await _service.BookEventAsync(ev.Id, "user-2");

        Assert.True(success);
        Assert.Null(error);
        Assert.NotNull(data);
        Assert.True(data!.IsWaitlisted);
        Assert.Equal(1, data.WaitlistEntry!.Position);
        _waitlistRepoMock.Verify(r => r.AddAsync(It.IsAny<WaitlistEntry>()), Times.Once);
    }

    [Fact]
    public async Task BookEventAsync_WhenEventIsDraft_ShouldFail()
    {
        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Title = "Draft Event",
            Status = EventStatus.Draft,
            Capacity = 50,
            StartDateTime = DateTime.UtcNow.AddDays(5),
            EndDateTime = DateTime.UtcNow.AddDays(6)
        };

        _eventsRepoMock.Setup(r => r.GetByIdAsync(ev.Id)).ReturnsAsync(ev);

        var (success, error, _) = await _service.BookEventAsync(ev.Id, "user-1");

        Assert.False(success);
        Assert.Equal("Only published events can be booked.", error);
    }

    [Fact]
    public async Task CancelBookingAsync_WhenWaitlistExists_ShouldAutoPromoteNextParticipant()
    {
        var eventId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();

        var ev = new Event
        {
            Id = eventId,
            Title = "Azure Summit",
            Status = EventStatus.Published,
            Capacity = 1
        };

        var booking = new Booking
        {
            Id = bookingId,
            EventId = eventId,
            ParticipantId = "user-1",
            Status = BookingStatus.Confirmed
        };

        var waitlistEntry = new WaitlistEntry
        {
            Id = Guid.NewGuid(),
            EventId = eventId,
            ParticipantId = "user-2",
            Position = 1,
            IsPromoted = false
        };

        var waitlist = new List<WaitlistEntry> { waitlistEntry };

        _bookingsRepoMock.Setup(r => r.GetByIdAsync(bookingId)).ReturnsAsync(booking);
        _eventsRepoMock.Setup(r => r.GetByIdAsync(eventId)).ReturnsAsync(ev);
        _waitlistRepoMock.Setup(r => r.FindAsync(It.IsAny<Expression<Func<WaitlistEntry, bool>>>()))
            .ReturnsAsync((Expression<Func<WaitlistEntry, bool>> pred) => waitlist.Where(pred.Compile()).ToList());

        var (success, error) = await _service.CancelBookingAsync(bookingId, "user-1", false);

        Assert.True(success);
        Assert.Null(error);
        Assert.Equal(BookingStatus.Cancelled, booking.Status);
        Assert.True(waitlistEntry.IsPromoted);
        _bookingsRepoMock.Verify(
            r => r.AddAsync(It.Is<Booking>(b => b.ParticipantId == "user-2" && b.Status == BookingStatus.Confirmed)),
            Times.Once);
        _notificationsRepoMock.Verify(
            r => r.AddAsync(It.Is<Notification>(n => n.UserId == "user-2" && n.Type == NotificationType.WaitlistPromotion)),
            Times.Once);
    }
}