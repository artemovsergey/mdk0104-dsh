using AsyncLoad;

namespace AsyncLoad.Tests;

public class ReportTests
{
    [Fact]
    public void Valid_line_is_parsed()
    {
        bool parsed =
            Report.TryParse("sales.csv:300:10,20,30", out Report report);

        Assert.True(parsed);
        Assert.Equal("sales.csv", report.Name);
        Assert.Equal(300, report.DelayMs);
        Assert.Equal(new[] { 10, 20, 30 }, report.Rows);
        Assert.False(report.IsBroken);
    }

    [Theory]
    [InlineData("")]
    [InlineData("sales.csv")]
    [InlineData("sales.csv:x:10")]
    [InlineData("sales.csv:0:10")]
    [InlineData("sales.csv:100:")]
    [InlineData("sales.csv:100:10,x")]
    [InlineData("sales.csv:100:-5")]
    [InlineData(":100:10")]
    public void Broken_line_is_rejected(string line)
    {
        Assert.False(Report.TryParse(line, out _));
    }

    [Fact]
    public void Error_marker_marks_report_as_broken()
    {
        bool parsed =
            Report.TryParse("broken.csv:50:ошибка", out Report report);

        Assert.True(parsed);
        Assert.True(report.IsBroken);
        Assert.Null(report.Rows);
    }
}
