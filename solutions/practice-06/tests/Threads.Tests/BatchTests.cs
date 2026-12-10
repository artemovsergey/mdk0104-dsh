using Threads;

namespace Threads.Tests;

/// <summary>
/// Проверки пакетной обработки. Все утверждения детерминированные: время в
/// тестах не сравнивается, иначе результат зависит от скорости машины.
/// Арифметика ускорения проверяется на синтетических значениях.
/// </summary>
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
    public void Sequential_run_processes_every_order()
    {
        BatchResult result = OrderBatch.RunSequential(FourOrders);

        Assert.Equal(FourOrders.Length, result.Receipts.Count);
        Assert.All(result.Receipts, receipt =>
            Assert.Equal(200, receipt.DurationMs));
    }

    [Fact]
    public void Threads_run_processes_every_order()
    {
        BatchResult result = OrderBatch.RunWithThreads(FourOrders);

        string[] ids = result.Receipts.Select(r => r.Id).Order().ToArray();
        string[] expected = FourOrders.Select(o => o.Id).Order().ToArray();

        Assert.Equal(expected, ids);
        Assert.Equal(FourOrders.Length, result.ThreadCount);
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
    public void Pool_run_uses_at_most_one_thread_per_order()
    {
        BatchResult result = OrderBatch.RunWithPool(FourOrders);

        Assert.True(result.ThreadCount <= FourOrders.Length,
            $"потоков {result.ThreadCount} на {FourOrders.Length} заказов");
        Assert.True(result.ThreadCount >= 1);
    }

    [Fact]
    public void Speedup_is_ratio_of_times()
    {
        var baseline = new BatchResult(
            Array.Empty<Receipt>(), TimeSpan.FromMilliseconds(600));
        var faster = new BatchResult(
            Array.Empty<Receipt>(), TimeSpan.FromMilliseconds(150));

        Assert.Equal(4.0, OrderBatch.Speedup(baseline, faster), 1);
    }

    [Fact]
    public void Speedup_less_than_one_when_run_is_slower()
    {
        var baseline = new BatchResult(
            Array.Empty<Receipt>(), TimeSpan.FromMilliseconds(150));
        var slower = new BatchResult(
            Array.Empty<Receipt>(), TimeSpan.FromMilliseconds(600));

        Assert.Equal(0.3, OrderBatch.Speedup(baseline, slower), 1);
    }

    [Fact]
    public void Empty_batch_returns_empty_result()
    {
        BatchResult result = OrderBatch.RunSequential(Array.Empty<Order>());

        Assert.Empty(result.Receipts);
        Assert.Equal(0, result.ThreadCount);
    }
}
