namespace Payments.Domain;

public class Account
{
    public Guid Id { get; private set; }
    public string UserId { get; private set; } = "";
    public decimal Balance { get; private set; }
    public long Version { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Account()
    {
    }

    public Account(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new DomainException("user_id не может быть пустым");
        }

        Id = Guid.NewGuid();
        UserId = userId.Trim();
        Balance = 0;
        Version = 0;
        CreatedAt = DateTime.UtcNow;
    }

    public void Deposit(decimal amount)
    {
        if (amount <= 0)
        {
            throw new DomainException("Сумма пополнения должна быть больше нуля");
        }

        Balance += amount;
        Version++;
    }

    public bool CanPay(decimal amount)
    {
        return amount > 0 && Balance >= amount;
    }

    public void Withdraw(decimal amount)
    {
        if (!CanPay(amount))
        {
            throw new DomainException("Недостаточно средств на счёте");
        }

        Balance -= amount;
        Version++;
    }
}
