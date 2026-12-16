namespace Payments.Infrastructure.Messaging;

public class RabbitMqOptions
{
    public string Host { get; set; } = "localhost";
    public string User { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string RequestsQueue { get; set; } = "payment.requests";
    public string ResultsQueue { get; set; } = "payment.results";
}
