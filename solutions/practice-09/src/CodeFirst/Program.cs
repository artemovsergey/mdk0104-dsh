using CodeFirst;
using Microsoft.EntityFrameworkCore;

var options = new DbContextOptionsBuilder<OrdersContext>()
    .UseSqlite("Data Source=orders.db")
    .Options;

using var context = new OrdersContext(options);
context.Database.EnsureCreated();

var book = new OrderBook(context);
book.Add("Иванов", "Ручка", 10, 45.50m);
book.Add("Иванов", "Тетрадь", 3, 89.00m);
book.Add("Петров", "Блокнот", 1, 150.00m);

Console.WriteLine($"заказов: {book.Count()}");
Console.WriteLine($"итог Иванова: {book.TotalFor("Иванов"):0.00}");
