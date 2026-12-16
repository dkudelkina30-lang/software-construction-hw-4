namespace Payments.Domain;

public interface IAccountRepository
{
    Task<Account?> GetByUserIdAsync(string userId);
    Task<bool> ExistsAsync(string userId);
    void Add(Account account);
}
