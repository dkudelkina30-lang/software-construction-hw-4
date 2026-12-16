namespace Payments.Application;

public static class MessageTypes
{
    public const string PaymentRequested = "PaymentRequested";
    public const string PaymentResult = "PaymentResult";
}

public record PaymentRequested(Guid OrderId, string UserId, decimal Amount);

public record PaymentResult(Guid OrderId, bool Success, string Reason);

public record IncomingMessage(Guid Id, string Type, string Payload);
