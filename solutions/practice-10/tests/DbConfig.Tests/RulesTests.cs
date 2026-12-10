namespace DbConfig.Tests;

public class RulesTests
{
    [Fact]
    public void Long_name_is_rejected()
    {
        Product product = TestDatabase.Row(name: new string('Я', 101));

        bool valid = ProductRules.IsValid(product, out string error);

        Assert.False(valid);
        Assert.Equal("название длиннее 100 символов", error);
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
