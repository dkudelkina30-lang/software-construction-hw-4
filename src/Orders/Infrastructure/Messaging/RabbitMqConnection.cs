using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Orders.Infrastructure.Messaging;

public class RabbitMqConnection : IDisposable
{
    private readonly RabbitMqOptions _options;
    private readonly ILogger<RabbitMqConnection> _logger;
    private readonly object _lock = new();
    private IConnection? _connection;

    public RabbitMqConnection(IOptions<RabbitMqOptions> options, ILogger<RabbitMqConnection> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public RabbitMqOptions Options => _options;

    public IModel CreateChannel()
    {
        lock (_lock)
        {
            if (_connection == null || !_connection.IsOpen)
            {
                var factory = new ConnectionFactory
                {
                    HostName = _options.Host,
                    UserName = _options.User,
                    Password = _options.Password,
                    DispatchConsumersAsync = true,
                    AutomaticRecoveryEnabled = true
                };

                _connection = factory.CreateConnection("orders");
                _logger.LogInformation("Подключено к RabbitMQ {Host}", _options.Host);
            }

            var channel = _connection.CreateModel();
            channel.QueueDeclare(_options.RequestsQueue, true, false, false);
            channel.QueueDeclare(_options.ResultsQueue, true, false, false);
            
            return channel;
        }
    }

    public void Dispose()
    {
        _connection?.Dispose();
    }
}
