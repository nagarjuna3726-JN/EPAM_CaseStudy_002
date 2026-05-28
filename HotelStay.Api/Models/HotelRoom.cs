namespace HotelStay.Api.Models;

public record HotelRoom
{
    public string RoomType { get; init; } = "Standard";
    public decimal PerNightRate { get; init; }
    public decimal TotalPrice { get; init; }
    public string CancellationPolicy { get; init; } = "";
    public string ProviderName { get; init; } = "";
    public string[]? Amenities { get; init; }
    public int? StarRating { get; init; }
}
