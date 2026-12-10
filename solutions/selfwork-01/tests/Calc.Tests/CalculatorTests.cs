using Calc;
using Xunit;

namespace Calc.Tests;

public class CalculatorTests
{
    [Theory]
    [InlineData(12, 4, "+", 16)]
    [InlineData(12, 4, "-", 8)]
    [InlineData(12, 4, "*", 48)]
    [InlineData(12, 4, "/", 3)]
    public void Four_operations_are_supported(double left, double right,
        string operation, double expected)
    {
        Assert.Equal(expected, Calculator.Apply(left, right, operation), 6);
    }

    [Fact]
    public void Division_by_zero_is_reported()
    {
        Assert.Throws<DivideByZeroException>(
            () => Calculator.Apply(1, 0, "/"));
    }

    [Fact]
    public void Unknown_operation_is_reported()
    {
        Assert.Throws<ArgumentException>(
            () => Calculator.Apply(1, 2, "^"));
    }

    [Theory]
    [InlineData("12 / 4", true)]
    [InlineData("12/4", false)]
    [InlineData("12 / ", false)]
    [InlineData("a / 4", false)]
    public void Expression_is_parsed_with_spaces(string text, bool expected)
    {
        Assert.Equal(expected,
            Calculator.TryParseExpression(text, out _, out _, out _));
    }
}
