using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrdersApi;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<OrdersContext>(options =>
    options.UseSqlite("Data Source=orders.db"));

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Encoder =
        JavaScriptEncoder.UnsafeRelaxedJsonEscaping);

WebApplication app = builder.Build();

using (IServiceScope scope = app.Services.CreateScope())
{
    OrdersContext db = scope.ServiceProvider
        .GetRequiredService<OrdersContext>();
    db.Database.EnsureCreated();

    if (!db.Orders.Any())
    {
        db.Orders.Add(new Order
        {
            Number = "ORD-1001",
            Customer = "ИП Петров",
            Amount = 1250.00m,
            ManagerComment = "срочная отгрузка",
        });
        db.SaveChanges();
    }
}

app.MapGet("/api/orders", (OrdersContext db) => OrderEndpoints.List(db));

app.MapPost("/api/orders",
    (OrdersContext db, CreateOrderRequest? request) =>
        OrderEndpoints.Create(db, request));

app.Run();
