using Microsoft.EntityFrameworkCore;

namespace CatalogQuery;

public class CatalogContext : DbContext
{
    public CatalogContext(DbContextOptions<CatalogContext> options)
        : base(options) { }

    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Product>()
            .Property(product => product.Price)
            .HasPrecision(10, 2);
    }
}
