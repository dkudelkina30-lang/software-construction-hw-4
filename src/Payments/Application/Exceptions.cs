namespace Payments.Application;

public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message)
    {
    }
}

public class ConflictException : Exception
{
    public ConflictException(string message) : base(message)
    {
    }
}

public class ConcurrencyException : Exception
{
    public ConcurrencyException() : base("Запись изменена параллельно")
    {
    }
}

public class DuplicateException : Exception
{
    public DuplicateException() : base("Запись с таким ключом уже существует")
    {
    }
}
