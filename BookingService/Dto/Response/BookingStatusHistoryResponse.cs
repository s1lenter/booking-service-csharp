using BookingService.Entities;

namespace BookingService.Dto.Response;

public class BookingStatusHistoryResponse
{
    public long Id { get; set; }
    public long BookingId { get; set; }
    public BookingStatus? StatusFrom { get; set; }
    public BookingStatus StatusTo { get; set; }
    public DateTimeOffset ChangedAt { get; set; }
}