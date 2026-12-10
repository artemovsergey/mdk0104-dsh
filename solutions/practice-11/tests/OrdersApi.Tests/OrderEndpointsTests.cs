using Microsoft.AspNetCore.Http;
using OrdersApi;

namespace OrdersApi.Tests;

public class OrderEndpointsTests
{
    [Fact]
    public void List_returns_empty_array_for_empty_database()
    {
        using TestDatabase database = new();
        using OrdersContext db = database.NewContext();

        IResult result = OrderEndpoints.List(db);

        IValueHttpResult payload =
            Assert.IsAssignableFrom<IValueHttpResult>(result);
        Assert.Empty(Assert.IsAssignableFrom<List<OrderDto>>(payload.Value));
    }

    [Fact]
    public void List_returns_orders_in_id_order()
    {
        using TestDatabase database = new();
        using OrdersContext db = database.NewContext();
        OrderEndpoints.Create(db, TestDatabase.Request(number: "ORD-3003"));
        OrderEndpoints.Create(db, TestDatabase.Request(number: "ORD-2002"));

        IResult result = OrderEndpoints.List(db);

        List<OrderDto> orders = Assert.IsAssignableFrom<List<OrderDto>>(
            Assert.IsAssignableFrom<IValueHttpResult>(result).Value);
        Assert.Equal(2, orders.Count);
        Assert.Equal("ORD-3003", orders[0].Number);
        Assert.Equal("ORD-2002", orders[1].Number);
    }

    [Fact]
    public void Create_answers_with_201_and_created_order()
    {
        using TestDatabase database = new();
        using OrdersContext db = database.NewContext();

        IResult result = OrderEndpoints.Create(db, TestDatabase.Request());

        IStatusCodeHttpResult status =
            Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        OrderDto created = Assert.IsType<OrderDto>(
            Assert.IsAssignableFrom<IValueHttpResult>(result).Value);
        Assert.Equal(201, status.StatusCode);
        Assert.Equal("ORD-2002", created.Number);
        Assert.Equal(540.50m, created.Amount);
        Assert.True(created.Id > 0);
    }

    [Fact]
    public void Create_saves_order_to_database()
    {
        using TestDatabase database = new();
        using OrdersContext db = database.NewContext();

        OrderEndpoints.Create(db, TestDatabase.Request());

        using OrdersContext check = database.NewContext();
        Order saved = Assert.Single(check.Orders.ToList());
        Assert.Equal("ООО «Ромашка»", saved.Customer);
        Assert.Equal(540.50m, saved.Amount);
    }

    [Fact]
    public void Create_trims_spaces_around_text()
    {
        using TestDatabase database = new();
        using OrdersContext db = database.NewContext();

        CreateOrderRequest request = TestDatabase.Request(
            number: " ORD-4004 ", customer: " ИП Сидоров ");

        IResult result = OrderEndpoints.Create(db, request);

        OrderDto created = Assert.IsType<OrderDto>(
            Assert.IsAssignableFrom<IValueHttpResult>(result).Value);
        Assert.Equal("ORD-4004", created.Number);
        Assert.Equal("ИП Сидоров", created.Customer);
    }

    [Fact]
    public void Create_answers_with_400_for_bad_request()
    {
        using TestDatabase database = new();
        using OrdersContext db = database.NewContext();

        IResult result = OrderEndpoints.Create(
            db, TestDatabase.Request(customer: " "));

        IStatusCodeHttpResult status =
            Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        ErrorDto error = Assert.IsType<ErrorDto>(
            Assert.IsAssignableFrom<IValueHttpResult>(result).Value);
        Assert.Equal(400, status.StatusCode);
        Assert.Equal("заказчик не указан", error.Error);
    }

    [Fact]
    public void Bad_request_does_not_add_a_row()
    {
        using TestDatabase database = new();
        using OrdersContext db = database.NewContext();

        OrderEndpoints.Create(db, TestDatabase.Request(amount: 0m));

        using OrdersContext check = database.NewContext();
        Assert.Empty(check.Orders.ToList());
    }
}
