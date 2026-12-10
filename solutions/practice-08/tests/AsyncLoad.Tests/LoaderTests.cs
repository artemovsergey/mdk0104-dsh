using AsyncLoad;

namespace AsyncLoad.Tests;

public class LoaderTests
{
    [Fact]
    public async Task Load_returns_rows_and_sum()
    {
        Report report = Parse("sales.csv:10:10,20,30");

        LoadedReport loaded =
            await ReportLoader.LoadAsync(report, CancellationToken.None);

        Assert.Equal("sales.csv", loaded.Name);
        Assert.Equal(3, loaded.Rows);
        Assert.Equal(60, loaded.Sum);
    }

    [Fact]
    public async Task Await_throws_original_exception()
    {
        Report report = Parse("broken.csv:10:ошибка");

        await Assert.ThrowsAsync<InvalidDataException>(
            () => ReportLoader.LoadAsync(report, CancellationToken.None));
    }

    [Fact]
    public async Task Result_wraps_exception_into_aggregate()
    {
        Report broken = Parse("broken.csv:10:ошибка");
        Task<LoadedReport> task =
            ReportLoader.LoadAsync(broken, CancellationToken.None);

        try
        {
            // .Result здесь — предмет проверки, а не способ ждать.
#pragma warning disable xUnit1031
            _ = task.Result;
#pragma warning restore xUnit1031
            Assert.Fail("ожидали AggregateException");
        }
        catch (AggregateException error)
        {
            Assert.IsType<InvalidDataException>(error.InnerException);
        }
    }

    [Fact]
    public async Task Load_honours_cancellation()
    {
        Report report = Parse("archive.csv:5000:1,2");
        using var source = new CancellationTokenSource(50);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => ReportLoader.LoadAsync(report, source.Token));
    }

    private static Report Parse(string line)
    {
        return Report.TryParse(line, out Report report)
            ? report
            : throw new ArgumentException($"строка не разобрана: {line}");
    }
}
