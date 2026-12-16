namespace Payments.Domain;

public class PaymentOperation
{
    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public string UserId { get; private set; } = "";
    public decimal Amount { get; private set; }
    public bool Success { get; private set; }
    public string Reason { get; private set; } = "";
    public DateTime CreatedAt { get; private set; }

    private PaymentOperation()
    {
    }

    private PaymentOperation(Guid orderId, string userId, decimal amount, bool success, string reason)
    {
        Id = Guid.NewGuid();
        OrderId = orderId;
        UserId = userId;
        Amount = amount;
        Success = success;
        Reason = reason;
        CreatedAt = DateTime.UtcNow;
    }

    public static PaymentOperation Succeeded(Guid orderId, string userId, decimal amount)
    {
        return new PaymentOperation(orderId, userId, amount, true, "Оплачено");
    }

    public static PaymentOperation Failed(Guid orderId, string userId, decimal amount, string reason)
    {
        return new PaymentOperation(orderId, userId, amount, false, reason);
    }
}
