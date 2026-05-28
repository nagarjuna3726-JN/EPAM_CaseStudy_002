namespace HotelStay.Api.Models;

public record BookingRecord
{
    public string Reference { get; init; } = string.Empty;
    public string Provider { get; init; } = string.Empty;
    public decimal TotalPrice { get; init; }
    public string CancellationPolicy { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
}
