using DbConfig;
using Microsoft.EntityFrameworkCore;

Console.OutputEncoding = System.Text.Encoding.UTF8;

string databasePath = Path.Combine(AppContext.BaseDirectory, "shop.db");
File.Delete(databasePath);

bool showSql = args.Contains("--sql");
DbContextOptions<ShopContext> options = ShopOptions.ForFile(
    databasePath, showSql ? Console.WriteLine : null);

using (ShopContext schemaSource = new(options))
{
    schemaSource.Database.EnsureCreated();
    foreach (string line in ModelReport.Describe(schemaSource.Model))
    {
        Console.WriteLine(line);
    }
}

ProductStore store = new(options);
foreach (Product product in Batch())
{
    AddOrReport(store, product);
}

Console.WriteLine($"в каталоге: {store.Count()}");
foreach (Product product in store.All())
{
    Console.WriteLine(
        $"#{product.Id} {product.Sku} {product.Name} {product.Price:0.00}");
}

static void AddOrReport(ProductStore store, Product product)
{
    if (!ProductRules.IsValid(product, out string problem))
    {
        Console.WriteLine($"отклонено: {problem}");
        return;
    }

    try
    {
        store.Add(product);
        Console.WriteLine($"добавлено: {product.Sku}");
    }
    catch (DbUpdateException failure)
    {
        Exception? inner = failure.InnerException;
        string reason = inner?.Message ?? failure.Message;
        Console.WriteLine($"отклонено базой: {reason}");
    }
}

static Product[] Batch()
{
    return new[]
    {
        Row("SKU-1001", "Ручка шариковая", "Канцтовары", 45.50m, 120),
        Row("SKU-1002", "Тетрадь 48 листов", "Канцтовары", 89.00m, 60),
        Row("SKU-1003", "Калькулятор", "Техника", 1250.00m, 7),
        Row("SKU-1001", "Ручка гелевая", "Канцтовары", 65.00m, 40),
        Row("SKU-1004", new string('Я', 120), "Канцтовары", 10.00m, 5),
    };
}

static Product Row(string sku, string name, string category,
    decimal price, int quantity)
{
    return new Product
    {
        Sku = sku,
        Name = name,
        Category = category,
        Price = price,
        Quantity = quantity,
    };
}
