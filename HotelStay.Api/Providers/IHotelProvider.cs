using HotelStay.Api.Models;

namespace HotelStay.Api.Providers;

public interface IHotelProvider
{
    Task<IEnumerable<HotelRoom>> SearchAsync(string destination, DateTime checkIn, DateTime checkOut, string? roomType);
}
