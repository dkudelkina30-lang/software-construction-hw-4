using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Payments.Application;
using Payments.Domain;
using Payments.Infrastructure;
using Payments.Infrastructure.Messaging;
using Payments.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<PaymentsDbContext>(o => o.UseNpgsql(builder.Configuration.GetConnectionString("Db")));
builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection("RabbitMq"));

builder.Services.AddScoped<IAccountRepository, AccountRepository>();
builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();
builder.Services.AddScoped<IInbox, EfInbox>();
builder.Services.AddScoped<IOutbox, EfOutbox>();
builder.Services.AddScoped<IUnitOfWork, EfUnitOfWork>();
builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<PaymentProcessor>();

builder.Services.AddSingleton<RabbitMqConnection>();
builder.Services.AddHostedService<PaymentRequestConsumer>();
builder.Services.AddHostedService<InboxProcessor>();
builder.Services.AddHostedService<OutboxPublisher>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c => c.SwaggerDoc("v1", new() { Title = "ВышМаркет Payments Service", Version = "v1" }));

var app = builder.Build();

DatabaseInitializer.Initialize(app.Services);

app.UseMiddleware<ErrorHandlingMiddleware>();
app.UseSwagger();
app.UseSwaggerUI();

app.MapPost("/accounts", async ([FromHeader(Name = "X-User-Id")] string userId, AccountService service) =>
{
    var account = await service.CreateAsync(userId);
    return Results.Created("/accounts/balance", account);
})

.WithTags("Accounts")
.WithSummary("Создать счёт (у пользователя может быть только один счёт)");

app.MapPost("/accounts/deposit", async ([FromHeader(Name = "X-User-Id")] string userId, DepositRequest request, AccountService service) =>
    Results.Ok(await service.DepositAsync(userId, request.Amount)))
    .WithTags("Accounts")
    .WithSummary("Пополнить счёт");

app.MapGet("/accounts/balance", async ([FromHeader(Name = "X-User-Id")] string userId, AccountService service) =>
    Results.Ok(await service.GetAsync(userId)))
    .WithTags("Accounts")
    .WithSummary("Посмотреть баланс");

app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "payments" })).WithTags("Health");

app.Run();
