using Microsoft.EntityFrameworkCore;

namespace CodeFirst;

public class OrdersContext : DbContext
{
    public OrdersContext(DbContextOptions<OrdersContext> options)
        : base(options) { }

    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Order>()
            .Property(order => order.Customer)
            .HasMaxLength(80)
            .IsRequired();

        model.Entity<Order>()
            .Property(order => order.Price)
            .HasPrecision(10, 2);
    }
}
