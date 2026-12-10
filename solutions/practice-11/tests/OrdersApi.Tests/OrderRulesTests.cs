using OrdersApi;

namespace OrdersApi.Tests;

public class OrderRulesTests
{
    [Fact]
    public void Correct_request_is_accepted()
    {
        bool valid = OrderRules.TryValidate(
            TestDatabase.Request(), out string error);

        Assert.True(valid);
        Assert.Equal(string.Empty, error);
    }

    [Fact]
    public void Request_without_number_is_rejected()
    {
        bool valid = OrderRules.TryValidate(
            TestDatabase.Request(number: "  "), out string error);

        Assert.False(valid);
        Assert.Equal("номер заказа не указан", error);
    }

    [Fact]
    public void Request_without_customer_is_rejected()
    {
        bool valid = OrderRules.TryValidate(
            TestDatabase.Request(customer: null), out string error);

        Assert.False(valid);
        Assert.Equal("заказчик не указан", error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-15)]
    public void Request_without_money_is_rejected(decimal amount)
    {
        bool valid = OrderRules.TryValidate(
            TestDatabase.Request(amount: amount), out string error);

        Assert.False(valid);
        Assert.Equal("сумма должна быть больше нуля", error);
    }

    [Fact]
    public void Missing_body_is_rejected()
    {
        bool valid = OrderRules.TryValidate(null, out string error);

        Assert.False(valid);
        Assert.Equal("тело запроса не разобрано", error);
    }
}
