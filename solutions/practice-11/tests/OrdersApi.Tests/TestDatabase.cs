using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace OrdersApi.Tests;

public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;

    public TestDatabase()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        Options = new DbContextOptionsBuilder<OrdersContext>()
            .UseSqlite(_connection)
            .Options;

        using OrdersContext db = NewContext();
        db.Database.EnsureCreated();
    }

    public DbContextOptions<OrdersContext> Options { get; }

    public OrdersContext NewContext()
    {
        return new OrdersContext(Options);
    }

    public void Dispose()
    {
        _connection.Dispose();
    }

    public static CreateOrderRequest Request(
        string? number = "ORD-2002",
        string? customer = "ООО «Ромашка»",
        decimal amount = 540.50m)
    {
        return new CreateOrderRequest(number, customer, amount);
    }
}
