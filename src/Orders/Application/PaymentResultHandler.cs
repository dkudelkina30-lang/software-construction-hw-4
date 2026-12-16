using Orders.Domain;

namespace Orders.Application;

public class PaymentResultHandler
{
    private readonly IOrderRepository _orders;
    private readonly IUnitOfWork _uow;

    public PaymentResultHandler(IOrderRepository orders, IUnitOfWork uow)
    {
        _orders = orders;
        _uow = uow;
    }

    public async Task<bool> HandleAsync(PaymentResult result)
    {
        var order = await _orders.GetByIdAsync(result.OrderId);

        if (order == null || !order.ApplyPaymentResult(result.Success, result.Reason))
        {
            return false;
        }

        await _uow.SaveChangesAsync();
        return true;
    }
}
