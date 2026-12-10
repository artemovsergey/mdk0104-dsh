using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace DbConfig.Tests;

public class ModelConfigTests
{
    [Fact]
    public void Name_is_required_and_limited_to_hundred_chars()
    {
        using TestDatabase database = new();
        using ShopContext db = database.NewContext();
        IProperty name = Property(db, nameof(Product.Name));

        Assert.False(name.IsNullable);
        Assert.Equal(100, name.GetMaxLength());
    }

    [Fact]
    public void Sku_has_unique_index()
    {
        using TestDatabase database = new();
        using ShopContext db = database.NewContext();
        IIndex index = db.Model
            .FindEntityType(typeof(Product))!
            .GetIndexes()
            .Single(i => i.Properties.Single().Name == nameof(Product.Sku));

        Assert.True(index.IsUnique);
        Assert.Equal("IX_Products_Sku", index.GetDatabaseName());
    }

    [Fact]
    public void Price_has_precision_ten_and_scale_two()
    {
        using TestDatabase database = new();
        using ShopContext db = database.NewContext();
        IProperty price = Property(db, nameof(Product.Price));

        Assert.Equal(10, price.GetPrecision());
        Assert.Equal(2, price.GetScale());
    }

    [Fact]
    public void Model_report_shows_column_rules()
    {
        using TestDatabase database = new();
        using ShopContext db = database.NewContext();

        IReadOnlyList<string> report = ModelReport.Describe(db.Model);

        Assert.Contains("Name, TEXT, обязательное, длина 100", report);
        Assert.Contains("уникальный индекс: Sku", report);
    }

    [Fact]
    public void Duplicate_sku_is_rejected_by_database()
    {
        using TestDatabase database = new();
        ProductStore store = new(database.Options);
        store.Add(TestDatabase.Row("SKU-1001"));

        DbUpdateException failure = Assert.Throws<DbUpdateException>(
            () => store.Add(TestDatabase.Row("SKU-1001", "Ручка гелевая")));

        Assert.Contains("UNIQUE constraint failed", failure.InnerException!.Message);
        Assert.Equal(1, store.Count());
    }

    private static IProperty Property(ShopContext db, string name)
    {
        return db.Model
            .FindEntityType(typeof(Product))!
            .FindProperty(name)!;
    }
}
