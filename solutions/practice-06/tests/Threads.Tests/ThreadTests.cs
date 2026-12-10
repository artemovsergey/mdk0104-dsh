using Threads;

namespace Threads.Tests;

public class ThreadTests
{
    [Fact]
    public void Thread_is_unstarted_before_start()
    {
        var worker = new Thread(() => Thread.Sleep(10));

        Assert.Equal(ThreadState.Unstarted, worker.ThreadState);
    }

    [Fact]
    public void Thread_is_stopped_after_join()
    {
        var worker = new Thread(() => Thread.Sleep(10));

        worker.Start();
        worker.Join();

        Assert.True(worker.ThreadState.HasFlag(ThreadState.Stopped));
        Assert.False(worker.IsAlive);
    }

    [Fact]
    public void Thread_receives_order_through_parameter()
    {
        Order order = new("ЗК-07", 20);
        Receipt? captured = null;

        var worker = new Thread(state =>
        {
            captured = OrderProcessor.Process((Order)state!);
        });

        worker.Start(order);
        worker.Join();

        Assert.NotNull(captured);
        Assert.Equal("ЗК-07", captured.Value.Id);
        Assert.Equal(20, captured.Value.DurationMs);
    }

    [Fact]
    public void Processed_order_reports_another_thread()
    {
        Receipt? fromWorker = null;

        var worker = new Thread(() =>
        {
            fromWorker = OrderProcessor.Process(new Order("ЗК-08", 10));
        });

        worker.Start();
        worker.Join();

        Assert.NotNull(fromWorker);
        Assert.NotEqual(
            Environment.CurrentManagedThreadId, fromWorker.Value.ThreadId);
    }
}
