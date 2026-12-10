namespace CatalogQuery;

public static class CatalogSeed
{
    public static IReadOnlyList<Product> Products() =>
        new List<Product>
        {
            new() { Name = "Чехол", Category = "Аксессуары", Price = 850m },
            new() { Name = "Сумка", Category = "Аксессуары", Price = 1990m },
            new() { Name = "Карандаш", Category = "Канцтовары", Price = 32m },
            new() { Name = "Ручка", Category = "Канцтовары", Price = 45.50m },
            new() { Name = "Тетрадь", Category = "Канцтовары", Price = 89m },
            new() { Name = "Полка", Category = "Мебель", Price = 1890m },
            new() { Name = "Стул", Category = "Мебель", Price = 4500m },
            new() { Name = "Лампа", Category = "Освещение", Price = 1150m },
            new() { Name = "Бумага", Category = "Расходники", Price = 320m },
            new() { Name = "Картридж", Category = "Расходники", Price = 2750m },
            new() { Name = "Мышь", Category = "Техника", Price = 990m },
            new() { Name = "Клавиатура", Category = "Техника", Price = 1050m },
        };

    public static void Fill(CatalogContext db)
    {
        db.Products.AddRange(Products());
        db.SaveChanges();
    }
}
