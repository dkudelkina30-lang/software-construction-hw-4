using Payments.Application;

namespace Payments.Infrastructure.Messaging;

public class InboxProcessor : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<InboxProcessor> _logger;

    public InboxProcessor(IServiceScopeFactory scopes, ILogger<InboxProcessor> logger)
    {
        _scopes = scopes;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessBatchAsync();
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Inbox: ошибка чтения: {Message}", ex.Message);
            }

            await Task.Delay(1000, stoppingToken);
        }
    }

    private async Task ProcessBatchAsync()
    {
        List<IncomingMessage> pending;

        using (var scope = _scopes.CreateScope())
        {
            pending = await scope.ServiceProvider.GetRequiredService<IInbox>().GetPendingAsync(20);
        }

        for (int idx = 0; idx < pending.Count; idx++)
        {
            using var scope = _scopes.CreateScope();

            try
            {
                await scope.ServiceProvider.GetRequiredService<PaymentProcessor>().ProcessAsync(pending[idx]);
                _logger.LogInformation("Inbox: обработано сообщение {Id}", pending[idx].Id);
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Inbox: сообщение {Id} будет обработано повторно: {Message}", pending[idx].Id, ex.Message);
            }
        }
    }
}
