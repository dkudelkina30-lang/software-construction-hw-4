using System.Text;
using Payments.Application;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Payments.Infrastructure.Messaging;

public class PaymentRequestConsumer : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly RabbitMqConnection _rabbit;
    private readonly ILogger<PaymentRequestConsumer> _logger;
    private IModel? _channel;

    public PaymentRequestConsumer(IServiceScopeFactory scopes, RabbitMqConnection rabbit, ILogger<PaymentRequestConsumer> logger)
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
        _channel.BasicConsume(_rabbit.Options.RequestsQueue, false, consumer);
    }

    private async Task OnReceivedAsync(object sender, BasicDeliverEventArgs args)
    {
        try
        {
            var message = new IncomingMessage(Guid.Parse(args.BasicProperties.MessageId), args.BasicProperties.Type ?? "", Encoding.UTF8.GetString(args.Body.ToArray()));

            using var scope = _scopes.CreateScope();
            var inbox = scope.ServiceProvider.GetRequiredService<IInbox>();
            var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

            try
            {
                inbox.Add(message);
                await uow.SaveChangesAsync();
                _logger.LogInformation("Inbox: сохранено сообщение {Id}", message.Id);
            }
            catch (DuplicateException)
            {
                _logger.LogInformation("Inbox: дубликат сообщения {Id} пропущен", message.Id);
            }

            _channel!.BasicAck(args.DeliveryTag, false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Inbox: ошибка сохранения, сообщение вернётся в очередь: {Message}", ex.Message);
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
