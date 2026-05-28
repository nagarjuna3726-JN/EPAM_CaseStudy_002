namespace HotelStay.Api.Repos;

public class BookingEntity
{
    public int Id { get; set; }
    public string Reference { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
    public decimal TotalPrice { get; set; }
    public string CancellationPolicy { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}
