namespace Payments.Domain;

public interface IPaymentRepository
{
    Task<bool> ExistsForOrderAsync(Guid orderId);
    void Add(PaymentOperation operation);
}
