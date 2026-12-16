namespace Payments.Application;

public interface IInbox
{
    void Add(IncomingMessage message);
    Task<List<IncomingMessage>> GetPendingAsync(int limit);
    Task MarkProcessedAsync(Guid messageId);
}
