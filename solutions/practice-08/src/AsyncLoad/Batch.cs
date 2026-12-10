using System.Diagnostics;

namespace AsyncLoad;

public sealed record BatchResult(
    IReadOnlyList<LoadedReport> Files, long ElapsedMs)
{
    public int TotalRows => Files.Sum(file => file.Rows);

    public int TotalSum => Files.Sum(file => file.Sum);
}

public static class Batch
{
    public static async Task<BatchResult> SequentialAsync(
        IReadOnlyList<Report> reports, CancellationToken token)
    {
        var watch = Stopwatch.StartNew();
        var loaded = new List<LoadedReport>();
        foreach (Report report in reports)
        {
            loaded.Add(await ReportLoader.LoadAsync(report, token));
        }

        return new BatchResult(loaded, watch.ElapsedMilliseconds);
    }

    public static async Task<BatchResult> ParallelAsync(
        IReadOnlyList<Report> reports, CancellationToken token)
    {
        var watch = Stopwatch.StartNew();
        Task<LoadedReport>[] tasks = reports
            .Select(report => ReportLoader.LoadAsync(report, token))
            .ToArray();
        LoadedReport[] loaded = await Task.WhenAll(tasks);
        return new BatchResult(loaded, watch.ElapsedMilliseconds);
    }

    public static async Task<LoadedReport> FirstLoadedAsync(
        IReadOnlyList<Report> reports, CancellationToken token)
    {
        var pending = reports
            .Select(report => ReportLoader.LoadAsync(report, token))
            .ToList();
        Task<LoadedReport> first = await Task.WhenAny(pending);
        return await first;
    }
}
