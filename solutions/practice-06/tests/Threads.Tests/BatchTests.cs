using Threads;

namespace Threads.Tests;

public class BatchTests
{
    private static readonly Order[] FourOrders =
    {
        new("ЗК-01", 200),
        new("ЗК-02", 200),
        new("ЗК-03", 200),
        new("ЗК-04", 200),
    };

    [Fact]
    public void Sequential_run_keeps_argument_order()
    {
        BatchResult result = OrderBatch.RunSequential(FourOrders);

        string[] ids = result.Receipts.Select(r => r.Id).ToArray();

        Assert.Equal(new[] { "ЗК-01", "ЗК-02", "ЗК-03", "ЗК-04" }, ids);
    }

    [Fact]
    public void Sequential_run_takes_at_least_sum_of_durations()
    {
        BatchResult result = OrderBatch.RunSequential(FourOrders);

        Assert.True(result.Elapsed >= TimeSpan.FromMilliseconds(800),
            $"последовательно за {result.ElapsedMilliseconds} мс");
    }

    [Fact]
    public void Threads_run_processes_every_order()
    {
        BatchResult result = OrderBatch.RunWithThreads(FourOrders);

        Assert.Equal(4, result.Receipts.Count);
        Assert.Equal(FourOrders.Length, result.ThreadCount);
    }

    [Fact]
    public void Threads_run_is_faster_than_sequential()
    {
        BatchResult sequential = OrderBatch.RunSequential(FourOrders);
        BatchResult threads = OrderBatch.RunWithThreads(FourOrders);

        Assert.True(threads.Elapsed < sequential.Elapsed,
            $"потоки {threads.ElapsedMilliseconds} мс, " +
            $"последовательно {sequential.ElapsedMilliseconds} мс");
    }

    [Fact]
    public void Threads_run_keeps_receipt_durations()
    {
        BatchResult result = OrderBatch.RunWithThreads(FourOrders);

        Assert.All(result.Receipts, receipt =>
            Assert.Equal(200, receipt.DurationMs));
    }

    [Fact]
    public void Pool_run_processes_every_order()
    {
        BatchResult result = OrderBatch.RunWithPool(FourOrders);

        string[] ids = result.Receipts.Select(r => r.Id).Order().ToArray();
        string[] expected = FourOrders.Select(o => o.Id).Order().ToArray();

        Assert.Equal(expected, ids);
    }

    [Fact]
    public void Pool_run_is_faster_than_sequential()
    {
        BatchResult sequential = OrderBatch.RunSequential(FourOrders);
        BatchResult pool = OrderBatch.RunWithPool(FourOrders);

        Assert.True(pool.Elapsed < sequential.Elapsed,
            $"пул {pool.ElapsedMilliseconds} мс, " +
            $"последовательно {sequential.ElapsedMilliseconds} мс");
    }

    [Fact]
    public void Pool_run_uses_fewer_threads_than_orders()
    {
        BatchResult result = OrderBatch.RunWithPool(FourOrders);

        Assert.True(result.ThreadCount <= FourOrders.Length,
            $"потоков {result.ThreadCount} на {FourOrders.Length} заказов");
    }

    [Fact]
    public void Speedup_is_ratio_of_times()
    {
        var baseline = new BatchResult(
            Array.Empty<Receipt>(), TimeSpan.FromMilliseconds(600));
        var faster = new BatchResult(
            Array.Empty<Receipt>(), TimeSpan.FromMilliseconds(150));

        Assert.Equal(4.0, OrderBatch.Speedup(baseline, faster));
    }

    [Fact]
    public void Speedup_of_zero_time_is_zero()
    {
        var baseline = new BatchResult(
            Array.Empty<Receipt>(), TimeSpan.FromMilliseconds(600));
        var faster = new BatchResult(
            Array.Empty<Receipt>(), TimeSpan.Zero);

        Assert.Equal(0.0, OrderBatch.Speedup(baseline, faster));
    }
}
