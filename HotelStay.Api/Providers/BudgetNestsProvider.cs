using HotelStay.Api.Models;

namespace HotelStay.Api.Providers;

public class BudgetNestsProvider : IHotelProvider
{
    public Task<IEnumerable<HotelRoom>> SearchAsync(string destination, DateTime checkIn, DateTime checkOut, string? roomType)
    {
        var nights = (checkOut - checkIn).Days;
        var raw = new[] {
            new { room_type = "Standard", per_night_rate = 60m, total_price = 60m * nights, cancellation_policy = "FreeCancellation up to 24h", provider_name = "BudgetNests", available = true, amenities = new []{"WiFi"}, star_rating = 3 },
            new { room_type = "Suite", per_night_rate = 200m, total_price = 200m * nights, cancellation_policy = "NonRefundable", provider_name = "BudgetNests", available = false, amenities = new []{"WiFi","Breakfast"}, star_rating = 5 }
        };
        var list = new List<HotelRoom>();
        foreach (var r in raw)
        {
            if (!r.available) continue;
            list.Add(new HotelRoom { RoomType = r.room_type, PerNightRate = r.per_night_rate, TotalPrice = r.total_price, CancellationPolicy = r.cancellation_policy, ProviderName = r.provider_name, Amenities = r.amenities, StarRating = r.star_rating });
        }
        if (!string.IsNullOrWhiteSpace(roomType))
            list = list.Where(x => x.RoomType.Equals(roomType, StringComparison.OrdinalIgnoreCase)).ToList();
        return Task.FromResult<IEnumerable<HotelRoom>>(list);
    }
}
