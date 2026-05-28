using HotelStay.Api.Models;

namespace HotelStay.Api.Providers;

public class PremierStaysProvider : IHotelProvider
{
    public Task<IEnumerable<HotelRoom>> SearchAsync(string destination, DateTime checkIn, DateTime checkOut, string? roomType)
    {
        var nights = (checkOut - checkIn).Days;
        var list = new List<HotelRoom>
        {
            new HotelRoom { RoomType = "Standard", PerNightRate = 100, TotalPrice = 100 * nights, CancellationPolicy = "FreeCancellation up to 48h", ProviderName = "PremierStays", Amenities = new[] { "WiFi", "Breakfast" }, StarRating = 4 },
            new HotelRoom { RoomType = "Deluxe", PerNightRate = 150, TotalPrice = 150 * nights, CancellationPolicy = "NonRefundable", ProviderName = "PremierStays", Amenities = new[] { "WiFi", "Breakfast", "Pool" }, StarRating = 5 }
        };
        if (!string.IsNullOrWhiteSpace(roomType))
            list = list.Where(x => x.RoomType.Equals(roomType, StringComparison.OrdinalIgnoreCase)).ToList();
        return Task.FromResult<IEnumerable<HotelRoom>>(list);
    }
}
