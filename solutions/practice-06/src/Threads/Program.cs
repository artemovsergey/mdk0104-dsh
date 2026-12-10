using System.Diagnostics;
using Threads;

Console.OutputEncoding = System.Text.Encoding.UTF8;

var orders = new List<Order>();
foreach (string argument in args)
{
    if (OrderParser.TryParse(argument, out Order order))
    {
        orders.Add(order);
    }
    else
    {
        Console.WriteLine($"отклонён аргумент: «{argument}»");
    }
}

if (orders.Count == 0)
{
    Console.WriteLine("Заказы задаются аргументами вида «ЗК-01:300».");
    return 1;
}

int total = 0;
foreach (Order order in orders)
{
    total += order.DurationMs;
}

Console.WriteLine(
    $"заказов: {orders.Count}, суммарная обработка: {total} мс");

var probe = new Thread(() => Thread.Sleep(orders[0].DurationMs));
Console.WriteLine($"до Start: {probe.ThreadState}");
probe.Start();
Thread.Sleep(30);
Console.WriteLine($"во время работы: {probe.ThreadState}");
probe.Join();
Console.WriteLine($"после Join: {probe.ThreadState}");

Receipt? first = null;
var timer = Stopwatch.StartNew();
var worker = new Thread(state =>
{
    first = OrderProcessor.Process((Order)state!);
});
worker.Start(orders[0]);
worker.Join();
timer.Stop();
Console.WriteLine(
    $"один заказ {first!.Value.Id}: {timer.ElapsedMilliseconds} мс, " +
    $"поток {first.Value.ThreadId}, " +
    $"главный поток {Environment.CurrentManagedThreadId}");

BatchResult sequential = OrderBatch.RunSequential(orders);
BatchResult threads = OrderBatch.RunWithThreads(orders);

Console.WriteLine($"последовательно: {sequential.ElapsedMilliseconds} мс");
Console.WriteLine(
    $"потоки Thread: {threads.ElapsedMilliseconds} мс, " +
    $"потоков: {threads.ThreadCount}, " +
    $"ускорение: {OrderBatch.Speedup(sequential, threads):0.0}");

BatchResult pool = OrderBatch.RunWithPool(orders);

Console.WriteLine(
    $"пул Task.Run: {pool.ElapsedMilliseconds} мс, " +
    $"потоков: {pool.ThreadCount}, " +
    $"ускорение: {OrderBatch.Speedup(sequential, pool):0.0}");
return 0;
