using UnitCalc;
using Xunit;

namespace UnitCalc.Tests;

public class ConversionsTests
{
    [Fact]
    public void Body_temperature_matches_formula()
    {
        double fahrenheit = Conversions.CelsiusToFahrenheit(36.6);

        Assert.Equal(97.88, fahrenheit, 2);
    }

    [Fact]
    public void Negative_temperature_keeps_sign()
    {
        double fahrenheit = Conversions.CelsiusToFahrenheit(-40);

        Assert.Equal(-40, fahrenheit, 2);
    }

    [Fact]
    public void Kilometers_convert_to_whole_meters()
    {
        long meters = Conversions.KilometersToMeters(12.5);

        Assert.Equal(12_500, meters);
    }

    [Theory]
    [InlineData("1499.90", 1499.90)]
    [InlineData("1499,90", 1499.90)]
    [InlineData("1 499,90", 1499.90)]
    public void Price_parses_in_russian_and_english_format(string text, decimal expected)
    {
        bool parsed = Conversions.TryParsePrice(text, out decimal price);

        Assert.True(parsed);
        Assert.Equal(expected, price);
    }

    [Fact]
    public void Broken_price_returns_false()
    {
        bool parsed = Conversions.TryParsePrice("сто рублей", out decimal price);

        Assert.False(parsed);
        Assert.Equal(0m, price);
    }

    [Fact]
    public void Discount_rounds_to_kopecks()
    {
        decimal total = Conversions.ApplyDiscount(1499.90m, 15);

        Assert.Equal(1274.92m, total);
    }

    [Fact]
    public void Too_big_discount_is_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => Conversions.ApplyDiscount(100m, 150));
    }

    [Fact]
    public void Scores_sum_overflows_loudly()
    {
        int[] scores = { int.MaxValue, 1 };

        Assert.Throws<OverflowException>(() => Conversions.SumScores(scores));
    }
}
