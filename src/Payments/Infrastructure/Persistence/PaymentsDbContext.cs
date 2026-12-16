using Microsoft.EntityFrameworkCore;
using Payments.Domain;

namespace Payments.Infrastructure.Persistence;

public class PaymentsDbContext : DbContext
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<PaymentOperation> Payments => Set<PaymentOperation>();
    public DbSet<InboxMessage> Inbox => Set<InboxMessage>();
    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();

    public PaymentsDbContext(DbContextOptions<PaymentsDbContext> options) : base(options){}

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Account>(e =>
        {
            e.ToTable("accounts");
            e.HasKey(a => a.Id);
            e.HasIndex(a => a.UserId).IsUnique();
            e.Property(a => a.Balance).HasPrecision(18, 2);
            e.Property(a => a.Version).IsConcurrencyToken();
        });

        model.Entity<PaymentOperation>(e =>
        {
            e.ToTable("payments");
            e.HasKey(p => p.Id);
            e.HasIndex(p => p.OrderId).IsUnique();
            e.Property(p => p.Amount).HasPrecision(18, 2);
        });

        model.Entity<InboxMessage>(e =>
        {
            e.ToTable("inbox_messages");
            e.HasKey(m => m.Id);
            e.HasIndex(m => m.ProcessedAt);
        });

        model.Entity<OutboxMessage>(e =>
        {
            e.ToTable("outbox_messages");
            e.HasKey(m => m.Id);
            e.HasIndex(m => m.SentAt);
        });
    }
}
