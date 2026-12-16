using Orders.Domain;

namespace Orders.Application;

public class OrderService
{
    private readonly IOrderRepository _orders;
    private readonly IOutbox _outbox;
    private readonly IUnitOfWork _uow;

    public OrderService(IOrderRepository orders, IOutbox outbox, IUnitOfWork uow)
    {
        _orders = orders;
        _outbox = outbox;
        _uow = uow;
    }

    public async Task<OrderView> CreateAsync(string userId, decimal amount, string? description)
    {
        var order = new Order(userId, amount, description ?? "");

        _orders.Add(order);
        _outbox.Add(MessageTypes.PaymentRequested, new PaymentRequested(order.Id, order.UserId, order.Amount));
        await _uow.SaveChangesAsync();

        return ToView(order);
    }

    public async Task<List<OrderView>> GetAllAsync(string userId)
    {
        var orders = await _orders.GetByUserAsync(userId.Trim());
        var result = new List<OrderView>();

        for (int idx = 0; idx < orders.Count; idx++)
        {
            result.Add(ToView(orders[idx]));
        }

        return result;
    }

    public async Task<OrderView> GetAsync(string userId, Guid orderId)
    {
        var order = await _orders.GetByIdAsync(orderId);

        if (order == null || order.UserId != userId.Trim())
        {
            throw new NotFoundException("Заказ не найден");
        }

        return ToView(order);
    }

    public static OrderView ToView(Order order)
    {
        return new OrderView(
            order.Id,
            order.UserId,
            order.Amount,
            order.Description,
            order.Status.ToString().ToUpperInvariant(),
            order.PaymentComment,
            order.CreatedAt,
            order.UpdatedAt);
    }
}
