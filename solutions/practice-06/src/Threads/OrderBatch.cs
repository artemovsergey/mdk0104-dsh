using System.Diagnostics;

namespace Threads;

public sealed record BatchResult(
    IReadOnlyList<Receipt> Receipts, TimeSpan Elapsed)
{
    public long ElapsedMilliseconds => (long)Elapsed.TotalMilliseconds;

    public int ThreadCount =>
        Receipts.Select(receipt => receipt.ThreadId).Distinct().Count();
}

public static class OrderBatch
{
    public static BatchResult RunSequential(IReadOnlyList<Order> orders)
    {
        var watch = Stopwatch.StartNew();
        var receipts = new List<Receipt>(orders.Count);
        foreach (Order order in orders)
        {
            receipts.Add(OrderProcessor.Process(order));
        }

        watch.Stop();
        return new BatchResult(receipts, watch.Elapsed);
    }

    public static BatchResult RunWithThreads(IReadOnlyList<Order> orders)
    {
        var watch = Stopwatch.StartNew();
        var receipts = new List<Receipt>(orders.Count);
        var gate = new object();
        var workers = new List<Thread>(orders.Count);

        foreach (Order order in orders)
        {
            Order current = order;
            var worker = new Thread(() =>
            {
                Receipt receipt = OrderProcessor.Process(current);
                lock (gate)
                {
                    receipts.Add(receipt);
                }
            });
            workers.Add(worker);
            worker.Start();
        }

        foreach (Thread worker in workers)
        {
            worker.Join();
        }

        watch.Stop();
        receipts.Sort((left, right) =>
            string.CompareOrdinal(left.Id, right.Id));
        return new BatchResult(receipts, watch.Elapsed);
    }

    public static BatchResult RunWithPool(IReadOnlyList<Order> orders)
    {
        var watch = Stopwatch.StartNew();
        var tasks = new Task<Receipt>[orders.Count];
        for (int i = 0; i < orders.Count; i++)
        {
            Order current = orders[i];
            tasks[i] = Task.Run(() => OrderProcessor.Process(current));
        }

        Task.WaitAll(tasks);
        watch.Stop();

        var receipts = new List<Receipt>(tasks.Length);
        foreach (Task<Receipt> task in tasks)
        {
            receipts.Add(task.Result);
        }

        return new BatchResult(receipts, watch.Elapsed);
    }

    public static double Speedup(BatchResult baseline, BatchResult faster)
    {
        double slow = baseline.Elapsed.TotalMilliseconds;
        double fast = faster.Elapsed.TotalMilliseconds;
        if (fast <= 0)
        {
            return 0;
        }

        return Math.Round(slow / fast, 1, MidpointRounding.AwayFromZero);
    }
}
