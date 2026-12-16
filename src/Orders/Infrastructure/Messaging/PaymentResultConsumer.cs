using System.Text;
using System.Text.Json;
using Orders.Application;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Orders.Infrastructure.Messaging;

public class PaymentResultConsumer : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly RabbitMqConnection _rabbit;
    private readonly ILogger<PaymentResultConsumer> _logger;
    private IModel? _channel;

    public PaymentResultConsumer(IServiceScopeFactory scopes, RabbitMqConnection rabbit, ILogger<PaymentResultConsumer> logger)
    {
        _scopes = scopes;
        _rabbit = rabbit;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (_channel == null && !stoppingToken.IsCancellationRequested)
        {
            try
            {
                _channel = _rabbit.CreateChannel();
            }
            catch (Exception ex)
            {
                _logger.LogWarning("RabbitMQ недоступен: {Message}", ex.Message);
                await Task.Delay(3000, stoppingToken);
            }
        }

        if (_channel == null)
        {
            return;
        }

        _channel.BasicQos(0, 10, false);
        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.Received += OnReceivedAsync;
        _channel.BasicConsume(_rabbit.Options.ResultsQueue, false, consumer);
    }

    private async Task OnReceivedAsync(object sender, BasicDeliverEventArgs args)
    {
        try
        {
            var result = JsonSerializer.Deserialize<PaymentResult>(Encoding.UTF8.GetString(args.Body.ToArray()));

            if (result != null)
            {
                using var scope = _scopes.CreateScope();
                bool changed = await scope.ServiceProvider.GetRequiredService<PaymentResultHandler>().HandleAsync(result);
                _logger.LogInformation("Заказ {OrderId}: оплата {Result}{Duplicate}", result.OrderId, result.Success ? "прошла" : "не прошла", changed ? "" : " (повтор, статус не изменён)");
            }

            _channel!.BasicAck(args.DeliveryTag, false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Ошибка обработки результата оплаты, сообщение вернётся в очередь: {Message}", ex.Message);
            await Task.Delay(1000);
            _channel!.BasicNack(args.DeliveryTag, false, true);
        }
    }

    public override void Dispose()
    {
        _channel?.Dispose();
        base.Dispose();
    }
}
