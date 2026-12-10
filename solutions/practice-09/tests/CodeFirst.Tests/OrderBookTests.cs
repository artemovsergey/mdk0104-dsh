using CodeFirst;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CodeFirst.Tests;

public class OrderBookTests
{
    private static OrdersContext NewContext()
    {
        var options = new DbContextOptionsBuilder<OrdersContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new OrdersContext(options);
    }

    [Fact]
    public void Added_order_is_stored()
    {
        using OrdersContext context = NewContext();
        var book = new OrderBook(context);

        book.Add("Иванов", "Ручка", 10, 45.50m);

        Assert.Equal(1, book.Count());
    }

    [Fact]
    public void Total_is_sum_of_quantity_times_price()
    {
        using OrdersContext context = NewContext();
        var book = new OrderBook(context);
        book.Add("Иванов", "Ручка", 10, 45.50m);
        book.Add("Иванов", "Тетрадь", 3, 89.00m);

        Assert.Equal(722.00m, book.TotalFor("Иванов"));
    }

    [Fact]
    public void Total_for_unknown_customer_is_zero()
    {
        using OrdersContext context = NewContext();
        var book = new OrderBook(context);
        book.Add("Иванов", "Ручка", 1, 45.50m);

        Assert.Equal(0m, book.TotalFor("Петров"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public void Non_positive_quantity_is_rejected(int quantity)
    {
        using OrdersContext context = NewContext();
        var book = new OrderBook(context);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => book.Add("Иванов", "Ручка", quantity, 45.50m));
    }

    [Fact]
    public void Quantity_multiplies_total()
    {
        var order = new Order { Price = 10.00m, Quantity = 4 };

        Assert.Equal(40.00m, order.Total);
    }
}
