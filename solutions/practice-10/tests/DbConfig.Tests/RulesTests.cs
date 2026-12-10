namespace DbConfig.Tests;

public class RulesTests
{
    [Fact]
    public void Valid_row_passes()
    {
        bool valid = ProductRules.IsValid(TestDatabase.Row(), out string error);

        Assert.True(valid);
        Assert.Equal(string.Empty, error);
    }

    [Fact]
    public void Empty_name_is_rejected()
    {
        Product product = TestDatabase.Row(name: "   ");

        bool valid = ProductRules.IsValid(product, out string error);

        Assert.False(valid);
        Assert.Equal("название не заполнено", error);
    }

    [Fact]
    public void Long_name_is_rejected()
    {
        Product product = TestDatabase.Row(name: new string('Я', 101));

        bool valid = ProductRules.IsValid(product, out string error);

        Assert.False(valid);
        Assert.Equal("название длиннее 100 символов", error);
    }

    [Fact]
    public void Long_sku_is_rejected()
    {
        Product product = TestDatabase.Row(sku: "SKU-1001-7777");

        bool valid = ProductRules.IsValid(product, out string error);

        Assert.False(valid);
        Assert.Equal("артикул длиннее 12 символов", error);
    }

    [Fact]
    public void Negative_price_is_rejected()
    {
        Product product = TestDatabase.Row(price: -1m);

        bool valid = ProductRules.IsValid(product, out string error);

        Assert.False(valid);
        Assert.Equal("цена отрицательная", error);
    }
}
