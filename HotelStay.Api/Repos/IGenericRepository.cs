using System.Linq.Expressions;

namespace HotelStay.Api.Repos;

public interface IGenericRepository<T> where T : class
{
    Task AddAsync(T entity);
    Task<T?> GetAsync(Expression<Func<T, bool>> predicate);
}
