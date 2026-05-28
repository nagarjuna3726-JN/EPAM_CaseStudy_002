namespace HotelStay.Api.Repos;

public class EfUnitOfWork : IUnitOfWork
{
    private readonly HotelStayDbContext _ctx;
    public EfUnitOfWork(HotelStayDbContext ctx) { _ctx = ctx; }
    public Task CommitAsync() => _ctx.SaveChangesAsync();
}
