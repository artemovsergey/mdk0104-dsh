namespace AsyncLoad;

public sealed record LoadedReport(string Name, int Rows, int Sum);

public static class ReportLoader
{
    public static async Task<LoadedReport> LoadAsync(
        Report report, CancellationToken token)
    {
        await Task.Delay(report.DelayMs, token);
        if (report.IsBroken)
        {
            throw new InvalidDataException($"{report.Name}: отчёт повреждён");
        }

        int[] rows = report.Rows!;
        int sum = await Task.Run(() => Sum(rows), token);
        return new LoadedReport(report.Name, rows.Length, sum);
    }

    private static int Sum(int[] rows)
    {
        int total = 0;
        foreach (int value in rows)
        {
            total += value;
        }

        return total;
    }
}
