using CatalogQuery;
using Microsoft.EntityFrameworkCore;

var options = new DbContextOptionsBuilder<CatalogContext>()
    .UseSqlite("Data Source=catalog.db")
    .Options;

using var context = new CatalogContext(options);
context.Database.EnsureCreated();
if (!context.Products.Any())
{
    context.Products.AddRange(
        new Product { Name = "Ручка синяя", Price = 45.50m },
        new Product { Name = "Тетрадь 48 листов", Price = 89.00m },
        new Product { Name = "Ручка красная", Price = 52.00m },
        new Product { Name = "Блокнот", Price = 150.00m });
    context.SaveChanges();
}

var catalog = new Catalog(context);
Console.WriteLine($"всего: {catalog.Count()}");
Console.WriteLine($"найдено по «Ручка»: {catalog.Count("Ручка")}");

foreach (Product product in catalog.Page("Ручка", 1, 1))
{
    Console.WriteLine($"стр. 1: {product.Name} — {product.Price:0.00}");
}

foreach (Product product in catalog.Page("Ручка", 2, 1))
{
    Console.WriteLine($"стр. 2: {product.Name} — {product.Price:0.00}");
}
