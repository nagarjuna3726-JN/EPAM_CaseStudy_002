namespace HotelStay.Api.Repos;

public interface IUnitOfWork
{
    Task CommitAsync();
}
