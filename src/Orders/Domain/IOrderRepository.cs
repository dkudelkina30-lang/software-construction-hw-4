namespace Orders.Domain;

public interface IOrderRepository
{
    void Add(Order order);
    Task<Order?> GetByIdAsync(Guid id);
    Task<List<Order>> GetByUserAsync(string userId);
}
