namespace CodeFirst;

/// <summary>Работа с заказами поверх контекста.</summary>
public class OrderBook
{
    private readonly OrdersContext _context;

    public OrderBook(OrdersContext context) => _context = context;

    public void Add(string customer, string product, int quantity, decimal price)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity),
                "Количество должно быть положительным");
        }

        _context.Orders.Add(new Order
        {
            Customer = customer,
            Product = product,
            Quantity = quantity,
            Price = price,
        });
        _context.SaveChanges();
    }

    public decimal TotalFor(string customer)
    {
        return _context.Orders
            .Where(order => order.Customer == customer)
            .Sum(order => order.Price * order.Quantity);
    }

    public int Count() => _context.Orders.Count();
}
