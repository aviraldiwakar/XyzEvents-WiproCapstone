namespace XyzEvents.Domain.Enums;

public enum EventCategory
{
    Conference,
    Workshop,
    Webinar,
    Hackathon,
    Cultural,
    Training
}

public enum EventStatus
{
    Draft,
    Published,
    Cancelled,
    Completed
}

public enum BookingStatus
{
    Confirmed,
    Cancelled,
    Attended
}

public enum NotificationType
{
    BookingConfirmation,
    EventReminder,
    CancellationAlert,
    WaitlistPromotion
}