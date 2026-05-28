using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace HotelStay.Api.Repos;

public class EfRepository<T> : IGenericRepository<T> where T : class
{
    private readonly HotelStayDbContext _ctx;
    public EfRepository(HotelStayDbContext ctx) { _ctx = ctx; }
    public async Task AddAsync(T entity)
    {
        _ctx.Add(entity!);
        await _ctx.SaveChangesAsync();
    }

    public Task<T?> GetAsync(Expression<Func<T, bool>> predicate)
    {
        return _ctx.Set<T>().FirstOrDefaultAsync(predicate);
    }
}
