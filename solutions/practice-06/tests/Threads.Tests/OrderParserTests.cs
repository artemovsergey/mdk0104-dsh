using Threads;

namespace Threads.Tests;

public class OrderParserTests
{
    [Fact]
    public void Order_is_parsed_from_number_and_duration()
    {
        bool parsed = OrderParser.TryParse("ЗК-01:300", out Order order);

        Assert.True(parsed);
        Assert.Equal("ЗК-01", order.Id);
        Assert.Equal(300, order.DurationMs);
    }

    [Fact]
    public void Spaces_around_colon_are_trimmed()
    {
        bool parsed = OrderParser.TryParse(" ЗК-02 : 150 ", out Order order);

        Assert.True(parsed);
        Assert.Equal("ЗК-02", order.Id);
        Assert.Equal(150, order.DurationMs);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ЗК-01")]
    [InlineData("ЗК-01:")]
    [InlineData(":300")]
    [InlineData("ЗК-01:быстро")]
    [InlineData("ЗК-01:-5")]
    [InlineData("ЗК-01:999999")]
    public void Bad_order_text_is_rejected(string text)
    {
        bool parsed = OrderParser.TryParse(text, out _);

        Assert.False(parsed);
    }
}
