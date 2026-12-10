using Microsoft.EntityFrameworkCore;

namespace OrdersApi;

public class OrdersContext : DbContext
{
    public OrdersContext(DbContextOptions<OrdersContext> options)
        : base(options)
    {
    }

    public DbSet<Order> Orders => Set<Order>();
}
