namespace Orders.Application;

public record CreateOrderRequest(decimal Amount, string Description);

public record OrderView(Guid Id, string UserId, decimal Amount, string Description, string Status, string? PaymentComment, DateTime CreatedAt, DateTime UpdatedAt);
