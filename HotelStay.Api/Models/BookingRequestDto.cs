namespace HotelStay.Api.Models;

public record BookingRequestDto(string PassengerName, string DocumentType, string DocumentNumber, string Destination, DateTime CheckIn, DateTime CheckOut, string? RoomType);
