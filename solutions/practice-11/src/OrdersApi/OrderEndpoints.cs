using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace OrdersApi;

public static class OrderEndpoints
{
    public static IResult List(OrdersContext db)
    {
        List<OrderDto> orders = db.Orders
            .OrderBy(order => order.Id)
            .Select(order => new OrderDto(
                order.Id,
                order.Number,
                order.Customer,
                order.Amount))
            .ToList();

        return Results.Ok(orders);
    }

    public static IResult Create(
        OrdersContext db, CreateOrderRequest? request)
    {
        if (!OrderRules.TryValidate(request, out string error))
        {
            return Results.BadRequest(new ErrorDto(error));
        }

        Order order = new()
        {
            Number = request!.Number!.Trim(),
            Customer = request.Customer!.Trim(),
            Amount = request.Amount,
        };

        db.Orders.Add(order);
        db.SaveChanges();

        OrderDto created = new(
            order.Id, order.Number, order.Customer, order.Amount);

        return Results.Created($"/api/orders/{order.Id}", created);
    }
}
