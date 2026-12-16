using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Orders.Application;
using Orders.Domain;
using Orders.Infrastructure;
using Orders.Infrastructure.Messaging;
using Orders.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<OrdersDbContext>(o => o.UseNpgsql(builder.Configuration.GetConnectionString("Db")));
builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection("RabbitMq"));

builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IOutbox, EfOutbox>();
builder.Services.AddScoped<IUnitOfWork, EfUnitOfWork>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<PaymentResultHandler>();

builder.Services.AddSingleton<RabbitMqConnection>();
builder.Services.AddHostedService<OutboxPublisher>();
builder.Services.AddHostedService<PaymentResultConsumer>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c => c.SwaggerDoc("v1", new() { Title = "ВышМаркет Orders Service", Version = "v1" }));

var app = builder.Build();

DatabaseInitializer.Initialize(app.Services);

app.UseMiddleware<ErrorHandlingMiddleware>();
app.UseSwagger();
app.UseSwaggerUI();

app.MapPost("/orders", async ([FromHeader(Name = "X-User-Id")] string userId, CreateOrderRequest request, OrderService service) =>
{
    var order = await service.CreateAsync(userId, request.Amount, request.Description);
    return Results.Accepted($"/orders/{order.Id}", order);
})
.WithTags("Orders")
.WithSummary("Создать заказ (оплата запускается асинхронно)");

app.MapGet("/orders", async ([FromHeader(Name = "X-User-Id")] string userId, OrderService service) =>
    Results.Ok(await service.GetAllAsync(userId)))
    .WithTags("Orders")
    .WithSummary("Список заказов пользователя");

app.MapGet("/orders/{orderId:guid}", async ([FromHeader(Name = "X-User-Id")] string userId, Guid orderId, OrderService service) =>
    Results.Ok(await service.GetAsync(userId, orderId)))
    .WithTags("Orders")
    .WithSummary("Статус заказа");

app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "orders" })).WithTags("Health");

app.Run();
