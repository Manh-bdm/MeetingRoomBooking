using MeetingRoom.Api.Models;

namespace MeetingRoom.Api.Services;

// Quy tắc trùng lịch dùng chung cho người B và C
public static class BookingRules
{
    public static IQueryable<Booking> Overlapping(
        this IQueryable<Booking> bookings, DateTime start, DateTime end, int? ignoreId = null) =>
        bookings.Where(b => b.Status == BookingStatus.Active
                            && b.Id != ignoreId
                            && start < b.EndTime && end > b.StartTime);
}
