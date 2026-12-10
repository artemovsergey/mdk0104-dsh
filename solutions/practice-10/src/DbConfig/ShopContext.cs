using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DbConfig;

public class ShopContext : DbContext
{
    public const int SkuMaxLength = 12;
    public const int NameMaxLength = 100;
    public const int CategoryMaxLength = 40;

    public ShopContext(DbContextOptions<ShopContext> options)
        : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        EntityTypeBuilder<Product> product = model.Entity<Product>();
        product.ToTable("Products");

        product.Property(p => p.Sku)
            .IsRequired()
            .HasMaxLength(SkuMaxLength);
        product.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(NameMaxLength);
        product.Property(p => p.Category)
            .IsRequired()
            .HasMaxLength(CategoryMaxLength);
        product.Property(p => p.Price)
            .HasPrecision(10, 2);

        product.HasIndex(p => p.Sku)
            .IsUnique()
            .HasDatabaseName("IX_Products_Sku");
        product.HasIndex(p => p.Name)
            .HasDatabaseName("IX_Products_Name");
    }
}
