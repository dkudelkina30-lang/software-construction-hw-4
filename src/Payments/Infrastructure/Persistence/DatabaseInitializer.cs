using Microsoft.EntityFrameworkCore;

namespace Payments.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    public static void Initialize(IServiceProvider services)
    {
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("Database");

        for (int attempt = 1; attempt <= 30; attempt++)
        {
            try
            {
                using var scope = services.CreateScope();
                scope.ServiceProvider.GetRequiredService<PaymentsDbContext>().Database.EnsureCreated();
                return;
            }
            catch (Exception ex)
            {
                logger.LogWarning("База данных недоступна (попытка {Attempt}): {Message}", attempt, ex.Message);
                Thread.Sleep(2000);
            }
        }

        throw new InvalidOperationException("Не удалось подключиться к базе данных");
    }
}
