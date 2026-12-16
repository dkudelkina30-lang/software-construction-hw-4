namespace Orders.Application;

public interface IUnitOfWork
{
    Task SaveChangesAsync();
}
