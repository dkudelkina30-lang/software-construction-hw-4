using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Orders.Application;
using Orders.Domain;

namespace Orders.Infrastructure.Persistence;

public class OrderRepository : IOrderRepository
{
    private readonly OrdersDbContext _db;

    public OrderRepository(OrdersDbContext db)
    {
        _db = db;
    }

    public void Add(Order order)
    {
        _db.Orders.Add(order);
    }

    public Task<Order?> GetByIdAsync(Guid id)
    {
        return _db.Orders.FirstOrDefaultAsync(o => o.Id == id);
    }

    public Task<List<Order>> GetByUserAsync(string userId)
    {
        return _db.Orders.Where(o => o.UserId == userId).OrderByDescending(o => o.CreatedAt).ToListAsync();
    }
}

public class EfOutbox : IOutbox
{
    private readonly OrdersDbContext _db;

    public EfOutbox(OrdersDbContext db)
    {
        _db = db;
    }

    public void Add(string type, object payload)
    {
        _db.Outbox.Add(new OutboxMessage
        {
            Id = Guid.NewGuid(),
            Type = type,
            Payload = JsonSerializer.Serialize(payload),
            CreatedAt = DateTime.UtcNow
        });
    }
}

public class EfUnitOfWork : IUnitOfWork
{
    private readonly OrdersDbContext _db;

    public EfUnitOfWork(OrdersDbContext db)
    {
        _db = db;
    }

    public Task SaveChangesAsync()
    {
        return _db.SaveChangesAsync();
    }
}
