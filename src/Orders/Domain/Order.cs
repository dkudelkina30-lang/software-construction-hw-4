namespace Orders.Domain;

public class Order
{
    public Guid Id { get; private set; }
    public string UserId { get; private set; } = "";
    public decimal Amount { get; private set; }
    public string Description { get; private set; } = "";
    public OrderStatus Status { get; private set; }
    public string? PaymentComment { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Order()
    {
    }

    public Order(string userId, decimal amount, string description)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new DomainException("user_id не может быть пустым");
        }

        if (amount <= 0)
        {
            throw new DomainException("Сумма заказа должна быть больше нуля");
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("Описание заказа не может быть пустым");
        }

        Id = Guid.NewGuid();
        UserId = userId.Trim();
        Amount = amount;
        Description = description.Trim();
        Status = OrderStatus.New;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public bool ApplyPaymentResult(bool success, string comment)
    {
        if (Status != OrderStatus.New)
        {
            return false;
        }

        Status = success ? OrderStatus.Finished : OrderStatus.Cancelled;
        PaymentComment = comment;
        UpdatedAt = DateTime.UtcNow;
        
        return true;
    }
}
