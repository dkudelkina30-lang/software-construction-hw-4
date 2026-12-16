using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Payments.Application;
using Payments.Domain;

namespace Payments.Infrastructure.Persistence;

public class AccountRepository : IAccountRepository
{
    private readonly PaymentsDbContext _db;

    public AccountRepository(PaymentsDbContext db)
    {
        _db = db;
    }

    public Task<Account?> GetByUserIdAsync(string userId)
    {
        return _db.Accounts.FirstOrDefaultAsync(a => a.UserId == userId);
    }

    public Task<bool> ExistsAsync(string userId)
    {
        return _db.Accounts.AnyAsync(a => a.UserId == userId);
    }

    public void Add(Account account)
    {
        _db.Accounts.Add(account);
    }
}

public class PaymentRepository : IPaymentRepository
{
    private readonly PaymentsDbContext _db;

    public PaymentRepository(PaymentsDbContext db)
    {
        _db = db;
    }

    public Task<bool> ExistsForOrderAsync(Guid orderId)
    {
        return _db.Payments.AnyAsync(p => p.OrderId == orderId);
    }

    public void Add(PaymentOperation operation)
    {
        _db.Payments.Add(operation);
    }
}

public class EfInbox : IInbox
{
    private readonly PaymentsDbContext _db;

    public EfInbox(PaymentsDbContext db)
    {
        _db = db;
    }

    public void Add(IncomingMessage message)
    {
        _db.Inbox.Add(new InboxMessage
        {
            Id = message.Id,
            Type = message.Type,
            Payload = message.Payload,
            ReceivedAt = DateTime.UtcNow
        });
    }

    public async Task<List<IncomingMessage>> GetPendingAsync(int limit)
    {
        var pending = await _db.Inbox
            .Where(m => m.ProcessedAt == null)
            .OrderBy(m => m.ReceivedAt)
            .Take(limit)
            .AsNoTracking()
            .ToListAsync();

        var result = new List<IncomingMessage>();

        for (int idx = 0; idx < pending.Count; idx++)
        {
            result.Add(new IncomingMessage(pending[idx].Id, pending[idx].Type, pending[idx].Payload));
        }

        return result;
    }

    public async Task MarkProcessedAsync(Guid messageId)
    {
        var message = await _db.Inbox.FirstAsync(m => m.Id == messageId);
        message.ProcessedAt = DateTime.UtcNow;
    }
}

public class EfOutbox : IOutbox
{
    private readonly PaymentsDbContext _db;

    public EfOutbox(PaymentsDbContext db)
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
    private readonly PaymentsDbContext _db;

    public EfUnitOfWork(PaymentsDbContext db)
    {
        _db = db;
    }

    public async Task SaveChangesAsync()
    {
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrencyException();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new DuplicateException();
        }
    }

    public void Reset()
    {
        _db.ChangeTracker.Clear();
    }
}
