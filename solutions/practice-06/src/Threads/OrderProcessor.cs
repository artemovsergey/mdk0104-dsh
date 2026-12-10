namespace Threads;

public readonly record struct Receipt(
    string Id, int DurationMs, int ThreadId);

public static class OrderProcessor
{
    public static Receipt Process(Order order)
    {
        if (order.DurationMs < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(order));
        }

        Thread.Sleep(order.DurationMs);
        return new Receipt(
            order.Id,
            order.DurationMs,
            Environment.CurrentManagedThreadId);
    }
}
