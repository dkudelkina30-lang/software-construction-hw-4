using System.Text;
using Microsoft.EntityFrameworkCore;
using Payments.Infrastructure.Persistence;
using RabbitMQ.Client;

namespace Payments.Infrastructure.Messaging;

public class OutboxPublisher : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly RabbitMqConnection _rabbit;
    private readonly ILogger<OutboxPublisher> _logger;

    public OutboxPublisher(IServiceScopeFactory scopes, RabbitMqConnection rabbit, ILogger<OutboxPublisher> logger)
    {
        _scopes = scopes;
        _rabbit = rabbit;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PublishBatchAsync();
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Outbox: не удалось отправить сообщения: {Message}", ex.Message);
            }

            await Task.Delay(1000, stoppingToken);
        }
    }

    private async Task PublishBatchAsync()
    {
        using var scope = _scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var batch = await db.Outbox.Where(m => m.SentAt == null).OrderBy(m => m.CreatedAt).Take(50).ToListAsync();

        if (batch.Count == 0)
        {
            return;
        }

        using var channel = _rabbit.CreateChannel();
        channel.ConfirmSelect();

        for (int idx = 0; idx < batch.Count; idx++)
        {
            var properties = channel.CreateBasicProperties();
            properties.Persistent = true;
            properties.MessageId = batch[idx].Id.ToString();
            properties.Type = batch[idx].Type;
            channel.BasicPublish("", _rabbit.Options.ResultsQueue, properties, Encoding.UTF8.GetBytes(batch[idx].Payload));
        }

        channel.WaitForConfirmsOrDie(TimeSpan.FromSeconds(5));

        for (int idx = 0; idx < batch.Count; idx++)
        {
            batch[idx].SentAt = DateTime.UtcNow;
        }

        await db.SaveChangesAsync();
        _logger.LogInformation("Outbox: отправлено сообщений: {Count}", batch.Count);
    }
}
