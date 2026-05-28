using HotelStay.Api.Models;

namespace HotelStay.Api.Providers;

public class BoutiqueCollectionProvider : IHotelProvider
{
    public Task<IEnumerable<HotelRoom>> SearchAsync(string destination, DateTime checkIn, DateTime checkOut, string? roomType)
    {
        var nights = (checkOut - checkIn).Days;
        var list = new List<HotelRoom>
        {
            new HotelRoom { RoomType = "Deluxe", PerNightRate = 180 + 15, TotalPrice = (180+15) * nights, CancellationPolicy = "FreeCancellation up to 72h", ProviderName = "BoutiqueCollection", Amenities = new[] { "WiFi", "Breakfast", "Spa" }, StarRating = 5 },
            new HotelRoom { RoomType = "Suite", PerNightRate = 300 + 15, TotalPrice = (300+15) * nights, CancellationPolicy = "FreeCancellation up to 72h", ProviderName = "BoutiqueCollection", Amenities = new[] { "WiFi", "Breakfast", "Spa", "Butler" }, StarRating = 5 }
        };
        if (!string.IsNullOrWhiteSpace(roomType))
            list = list.Where(x => x.RoomType.Equals(roomType, StringComparison.OrdinalIgnoreCase)).ToList();
        return Task.FromResult<IEnumerable<HotelRoom>>(list);
    }
}
