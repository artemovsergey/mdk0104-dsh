using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DbConfig.Tests;

public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;

    public TestDatabase()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        Options = new DbContextOptionsBuilder<ShopContext>()
            .UseSqlite(_connection)
            .Options;

        using ShopContext db = NewContext();
        db.Database.EnsureCreated();
    }

    public DbContextOptions<ShopContext> Options { get; }

    public ShopContext NewContext()
    {
        return new ShopContext(Options);
    }

    public void Dispose()
    {
        _connection.Dispose();
    }

    public static Product Row(string sku = "SKU-1001",
        string name = "Ручка шариковая", decimal price = 45.50m)
    {
        return new Product
        {
            Sku = sku,
            Name = name,
            Category = "Канцтовары",
            Price = price,
            Quantity = 10,
        };
    }
}
