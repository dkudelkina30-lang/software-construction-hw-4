namespace Payments.Application;

public interface IOutbox
{
    void Add(string type, object payload);
}
