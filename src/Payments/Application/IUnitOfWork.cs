namespace Payments.Application;

public interface IUnitOfWork
{
    Task SaveChangesAsync();
    void Reset();
}
