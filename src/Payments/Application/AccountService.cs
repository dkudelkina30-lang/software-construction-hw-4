using Payments.Domain;

namespace Payments.Application;

public class AccountService
{
    private const int MaxAttempts = 20;

    private readonly IAccountRepository _accounts;
    private readonly IUnitOfWork _uow;

    public AccountService(IAccountRepository accounts, IUnitOfWork uow)
    {
        _accounts = accounts;
        _uow = uow;
    }

    public async Task<AccountView> CreateAsync(string userId)
    {
        var account = new Account(userId);

        if (await _accounts.ExistsAsync(account.UserId))
        {
            throw new ConflictException("Счёт для этого пользователя уже создан");
        }

        _accounts.Add(account);

        try
        {
            await _uow.SaveChangesAsync();
        }
        catch (DuplicateException)
        {
            throw new ConflictException("Счёт для этого пользователя уже создан");
        }

        return ToView(account);
    }

    public async Task<AccountView> DepositAsync(string userId, decimal amount)
    {
        for (int attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            var account = await Find(userId);
            account.Deposit(amount);

            try
            {
                await _uow.SaveChangesAsync();
                return ToView(account);
            }
            catch (ConcurrencyException)
            {
                _uow.Reset();
                await Task.Delay(Random.Shared.Next(5, 30));
            }
        }

        throw new ConflictException("Счёт сейчас изменяется другим запросом, повторите попытку");
    }

    public async Task<AccountView> GetAsync(string userId)
    {
        return ToView(await Find(userId));
    }

    private async Task<Account> Find(string userId)
    {
        var account = await _accounts.GetByUserIdAsync(userId.Trim());

        if (account == null)
        {
            throw new NotFoundException("Счёт не найден, сначала создайте его");
        }

        return account;
    }

    private static AccountView ToView(Account account)
    {
        return new AccountView(account.Id, account.UserId, account.Balance);
    }
}
