using Microsoft.EntityFrameworkCore;

namespace DbConfig.Tests;

public class StoreTests
{
    [Fact]
    public void Row_saved_in_one_context_is_visible_in_another()
    {
        using TestDatabase database = new();
        ProductStore writer = new(database.Options);
        writer.Add(TestDatabase.Row());

        ProductStore reader = new(database.Options);
        IReadOnlyList<Product> rows = reader.All();

        Assert.Single(rows);
        Assert.Equal("SKU-1001", rows[0].Sku);
        Assert.Equal(45.50m, rows[0].Price);
    }

    [Fact]
    public void Catalog_is_sorted_by_price()
    {
        using TestDatabase database = new();
        ProductStore store = new(database.Options);
        store.Add(TestDatabase.Row("SKU-1002", "Тетрадь", 89.00m));
        store.Add(TestDatabase.Row("SKU-1001", "Ручка", 45.50m));

        IReadOnlyList<Product> rows = store.All();

        Assert.Equal(new[] { "SKU-1001", "SKU-1002" },
            rows.Select(p => p.Sku).ToArray());
    }

    [Fact]
    public void Duplicate_sku_is_rejected_by_database()
    {
        using TestDatabase database = new();
        ProductStore store = new(database.Options);
        store.Add(TestDatabase.Row("SKU-1001"));

        DbUpdateException failure = Assert.Throws<DbUpdateException>(
            () => store.Add(TestDatabase.Row("SKU-1001", "Ручка гелевая")));

        Assert.Contains("UNIQUE constraint failed",
            failure.InnerException!.Message);
        Assert.Equal(1, store.Count());
    }
}
