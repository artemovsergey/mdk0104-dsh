using AsyncLoad;

namespace AsyncLoad.Tests;

public class BatchTests
{
    private static readonly Report[] Small =
    {
        Parse("a.csv:40:1,2"),
        Parse("b.csv:40:3"),
        Parse("c.csv:40:4,5"),
    };

    [Fact]
    public async Task Sequential_sums_all_reports()
    {
        BatchResult result =
            await Batch.SequentialAsync(Small, CancellationToken.None);

        Assert.Equal(3, result.Files.Count);
        Assert.Equal(5, result.TotalRows);
        Assert.Equal(15, result.TotalSum);
    }

    [Fact]
    public async Task Parallel_gives_the_same_totals()
    {
        BatchResult result =
            await Batch.ParallelAsync(Small, CancellationToken.None);

        Assert.Equal(3, result.Files.Count);
        Assert.Equal(5, result.TotalRows);
        Assert.Equal(15, result.TotalSum);
    }

    [Fact]
    public async Task Parallel_finishes_faster_than_sequential()
    {
        BatchResult sequential =
            await Batch.SequentialAsync(Small, CancellationToken.None);
        BatchResult parallel =
            await Batch.ParallelAsync(Small, CancellationToken.None);

        Assert.True(parallel.ElapsedMs < sequential.ElapsedMs);
    }

    [Fact]
    public async Task WhenAny_returns_the_fastest_report()
    {
        Report[] reports =
        {
            Parse("slow.csv:300:1"),
            Parse("fast.csv:20:2"),
        };

        LoadedReport first =
            await Batch.FirstLoadedAsync(reports, CancellationToken.None);

        Assert.Equal("fast.csv", first.Name);
    }

    private static Report Parse(string line)
    {
        return Report.TryParse(line, out Report report)
            ? report
            : throw new ArgumentException($"строка не разобрана: {line}");
    }
}
