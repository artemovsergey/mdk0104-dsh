using Payments;

namespace Payments.Tests;

public class PaymentsTests
{
    [Fact]
    public void Cash_has_no_fee()
    {
        var cash = new CashPayment("Оплата обучения", 12000m);

        Assert.Equal(0m, cash.Fee());
        Assert.Equal(12000m, cash.Total());
    }

    [Fact]
    public void Card_fee_is_acquiring_percent()
    {
        var card = new CardPayment("Учебники", 2450m);

        Assert.Equal(36.75m, card.Fee());
    }

    [Fact]
    public void Card_fee_rounds_to_kopecks()
    {
        var card = new CardPayment("Учебники", 1999.90m);

        Assert.Equal(30.00m, card.Fee());
    }

    [Fact]
    public void Online_fee_adds_service_fee_to_card_fee()
    {
        var online = new OnlinePayment("Доступ к курсу", 3990m);

        Assert.Equal(79.85m, online.Fee());
    }

    [Fact]
    public void Transfer_fee_uses_percent_above_minimum()
    {
        var transfer = new TransferPayment("Оплата общежития", 5000m);

        Assert.Equal(50.00m, transfer.Fee());
    }

    [Fact]
    public void Transfer_fee_keeps_minimum_for_small_sum()
    {
        var transfer = new TransferPayment("Оплата общежития", 1500m);

        Assert.Equal(30.00m, transfer.Fee());
    }

    [Fact]
    public void Total_is_amount_plus_fee()
    {
        var card = new CardPayment("Учебники", 2450m);

        Assert.Equal(2486.75m, card.Total());
    }

    [Fact]
    public void Report_uses_kind_of_actual_type()
    {
        var transfer = new TransferPayment("Оплата общежития", 1500m);

        Assert.Equal(
            "переводом «Оплата общежития»: 1530.00 "
            + "(сумма 1500.00, комиссия 30.00)",
            transfer.Report());
    }

    [Fact]
    public void List_of_payments_is_total_of_actual_types()
    {
        var payments = new List<Payment>
        {
            new CashPayment("Оплата обучения", 12000m),
            new CardPayment("Учебники", 2450m),
            new OnlinePayment("Доступ к курсу", 3990m),
            new TransferPayment("Оплата общежития", 1500m),
        };

        Assert.Equal(20086.60m, payments.Sum(payment => payment.Total()));
    }

    [Fact]
    public void Contract_is_visible_through_interface()
    {
        IPriceable item = new CardPayment("Учебники", 2450m);

        Assert.Equal("Учебники", item.Title);
        Assert.Equal(2450m, item.Amount());
        Assert.IsType<CardPayment>(item);
    }

    [Fact]
    public void Debt_is_priceable_without_inheriting_payment()
    {
        IPriceable item = new Debt("Задолженность по общежитию", 3200m);

        Assert.Equal(3200m, item.Amount());
        Assert.IsType<Debt>(item);
        Assert.False(item is Payment);
    }

    [Fact]
    public void Abstract_payment_rejects_empty_title()
    {
        Assert.Throws<ArgumentException>(
            () => new CashPayment("   ", 12000m));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-250)]
    public void Abstract_payment_rejects_bad_amount(decimal amount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new CardPayment("Учебники", amount));
    }

    [Fact]
    public void Debt_rejects_bad_amount()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new Debt("Задолженность по общежитию", 0m));
    }

    [Fact]
    public void TryCreate_builds_card_from_line()
    {
        IPriceable? item = Ledger.TryCreate(
            "карта;Учебники;2450", out string error);

        Assert.NotNull(item);
        Assert.Equal(string.Empty, error);
        Assert.IsType<CardPayment>(item);
        Assert.Equal(2450m, item!.Amount());
    }

    [Fact]
    public void TryCreate_builds_debt_from_line()
    {
        IPriceable? item = Ledger.TryCreate(
            "долг;Задолженность по общежитию;3200", out _);

        Assert.NotNull(item);
        Assert.IsType<Debt>(item);
    }

    [Fact]
    public void TryCreate_parses_comma_sum()
    {
        IPriceable? item = Ledger.TryCreate(
            "онлайн;Доступ к курсу;3990,50", out _);

        Assert.NotNull(item);
        Assert.Equal(3990.50m, item!.Amount());
    }

    [Theory]
    [InlineData("чек;Оплата кружка;700")]
    [InlineData("карта;Учебники;2,4,5")]
    [InlineData("карта;Учебники")]
    [InlineData("долг;;100")]
    [InlineData("наличные;Оплата обучения;-5")]
    public void TryCreate_reports_bad_line(string line)
    {
        IPriceable? item = Ledger.TryCreate(line, out string error);

        Assert.Null(item);
        Assert.NotEmpty(error);
    }
}
