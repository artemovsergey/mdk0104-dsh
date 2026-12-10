using Inventory;

namespace Inventory.Tests;

public class ProductTests
{
    [Fact]
    public void Name_is_trimmed()
    {
        var product = new Product("  Мука  ", 89.90m, 12);

        Assert.Equal("Мука", product.Name);
    }

    [Fact]
    public void Empty_name_is_rejected()
    {
        Assert.Throws<ArgumentException>(
            () => new Product("   ", 10m, 1));
    }

    [Fact]
    public void Price_is_rounded_to_kopecks()
    {
        var product = new Product("Мука", 89.899m, 1);

        Assert.Equal(89.90m, product.Price);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-250)]
    public void Non_positive_price_is_rejected(decimal price)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new Product("Мука", price, 1));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(10001)]
    public void Quantity_out_of_range_is_rejected(int quantity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new Product("Соль", 19m, quantity));
    }

    [Fact]
    public void WriteOff_reduces_quantity_and_total()
    {
        var product = new Product("Мука", 89.90m, 12);

        product.WriteOff(5);

        Assert.Equal(7, product.Quantity);
        Assert.Equal(629.30m, product.Total);
    }

    [Fact]
    public void WriteOff_more_than_stock_is_rejected()
    {
        var product = new Product("Мука", 89.90m, 12);

        Assert.Throws<InvalidOperationException>(() => product.WriteOff(13));
        Assert.Equal(12, product.Quantity);
    }

    [Fact]
    public void Receive_raises_quantity()
    {
        var product = new Product("Сахар", 120m, 5);

        product.Receive(8);

        Assert.Equal(13, product.Quantity);
    }

    [Fact]
    public void TryCreate_parses_comma_price()
    {
        Product? product = Product.TryCreate(
            "Мука;89,90;12", out string error);

        Assert.NotNull(product);
        Assert.Equal(string.Empty, error);
        Assert.Equal(89.90m, product!.Price);
        Assert.Equal(12, product.Quantity);
    }

    [Theory]
    [InlineData("Мука;89,90")]
    [InlineData("Мука;дорого;12")]
    [InlineData("Мука;89,90;много")]
    [InlineData(";89,90;12")]
    public void TryCreate_reports_bad_line(string line)
    {
        Product? product = Product.TryCreate(line, out string error);

        Assert.Null(product);
        Assert.NotEmpty(error);
    }

    [Fact]
    public void Warehouse_sums_product_totals()
    {
        var warehouse = new Warehouse();
        warehouse.Add(new Product("Мука", 89.90m, 12));
        warehouse.Add(new Product("Сахар", 120m, 5));

        Assert.Equal(1678.80m, warehouse.Total);
        Assert.Equal(2, warehouse.Count);
    }

    [Fact]
    public void Warehouse_rejects_duplicate_name()
    {
        var warehouse = new Warehouse();
        warehouse.Add(new Product("Мука", 89.90m, 12));

        Assert.Throws<InvalidOperationException>(
            () => warehouse.Add(new Product("мука", 100m, 1)));
    }
}
