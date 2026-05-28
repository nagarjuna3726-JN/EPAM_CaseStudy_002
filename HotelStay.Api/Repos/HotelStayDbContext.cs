using Microsoft.EntityFrameworkCore;

namespace HotelStay.Api.Repos;

public class HotelStayDbContext : DbContext
{
    public HotelStayDbContext(DbContextOptions<HotelStayDbContext> opts) : base(opts) { }
    public DbSet<BookingEntity> Bookings => Set<BookingEntity>();
}
