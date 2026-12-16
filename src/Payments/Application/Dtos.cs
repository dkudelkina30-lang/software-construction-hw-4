namespace Payments.Application;

public record DepositRequest(decimal Amount);

public record AccountView(Guid Id, string UserId, decimal Balance);
