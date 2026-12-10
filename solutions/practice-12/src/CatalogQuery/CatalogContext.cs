using Microsoft.EntityFrameworkCore;

namespace CatalogQuery;

public class CatalogContext : DbContext
{
    public CatalogContext(DbContextOptions<CatalogContext> options)
        : base(options) { }

    public DbSet<Product> Products => Set<Product>();
}
