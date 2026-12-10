using Microsoft.EntityFrameworkCore;

namespace DbConfig;

public sealed class ProductStore
{
    private readonly DbContextOptions<ShopContext> _options;

    public ProductStore(DbContextOptions<ShopContext> options)
    {
        _options = options;
    }

    public void Add(Product product)
    {
        using ShopContext db = new(_options);
        db.Products.Add(product);
        db.SaveChanges();
    }

    public IReadOnlyList<Product> All()
    {
        using ShopContext db = new(_options);
        return db.Products
            .OrderBy(p => p.Price)
            .ThenBy(p => p.Sku)
            .ToList();
    }

    public int Count()
    {
        using ShopContext db = new(_options);
        return db.Products.Count();
    }
}
