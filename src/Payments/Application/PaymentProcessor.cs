using System.Text.Json;
using Payments.Domain;

namespace Payments.Application;

public class PaymentProcessor
{
    private readonly IAccountRepository _accounts;
    private readonly IPaymentRepository _payments;
    private readonly IInbox _inbox;
    private readonly IOutbox _outbox;
    private readonly IUnitOfWork _uow;

    public PaymentProcessor(IAccountRepository accounts, IPaymentRepository payments, IInbox inbox, IOutbox outbox, IUnitOfWork uow)
    {
        _accounts = accounts;
        _payments = payments;
        _inbox = inbox;
        _outbox = outbox;
        _uow = uow;
    }

    public async Task ProcessAsync(IncomingMessage message)
    {
        var request = JsonSerializer.Deserialize<PaymentRequested>(message.Payload);

        if (request == null || await _payments.ExistsForOrderAsync(request.OrderId))
        {
            await _inbox.MarkProcessedAsync(message.Id);
            await _uow.SaveChangesAsync();
            return;
        }

        var operation = Pay(request, await _accounts.GetByUserIdAsync(request.UserId));

        _payments.Add(operation);
        _outbox.Add(MessageTypes.PaymentResult, new PaymentResult(request.OrderId, operation.Success, operation.Reason));
        await _inbox.MarkProcessedAsync(message.Id);
        await _uow.SaveChangesAsync();
    }

    private static PaymentOperation Pay(PaymentRequested request, Account? account)
    {
        if (account == null)
        {
            return PaymentOperation.Failed(request.OrderId, request.UserId, request.Amount, "Счёт пользователя не найден");
        }

        if (!account.CanPay(request.Amount))
        {
            return PaymentOperation.Failed(request.OrderId, request.UserId, request.Amount, "Недостаточно средств");
        }

        account.Withdraw(request.Amount);
        
        return PaymentOperation.Succeeded(request.OrderId, request.UserId, request.Amount);
    }
}
