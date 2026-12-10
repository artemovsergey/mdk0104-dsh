using AsyncLoad;

Report[] reports = Reports.CreateDefault();
string mode = args.Length > 0 ? args[0] : "sequential";

switch (mode)
{
    case "manifest":
    {
        foreach (Report report in reports)
        {
            string rows = report.IsBroken
                ? "ошибка"
                : string.Join(",", report.Rows!);
            Console.WriteLine($"{report.Name}: задержка {report.DelayMs} мс, " +
                $"строки {rows}");
        }

        break;
    }

    case "sequential":
    {
        BatchResult result =
            await Batch.SequentialAsync(reports, CancellationToken.None);
        Console.WriteLine(Describe("последовательно", result));
        break;
    }

    case "parallel":
    {
        BatchResult sequential =
            await Batch.SequentialAsync(reports, CancellationToken.None);
        BatchResult parallel =
            await Batch.ParallelAsync(reports, CancellationToken.None);
        Console.WriteLine(Describe("последовательно", sequential));
        Console.WriteLine(Describe("параллельно", parallel));
        Console.WriteLine($"ускорение: {Ratio(sequential, parallel):0.0}");
        break;
    }

    case "first":
    {
        LoadedReport first =
            await Batch.FirstLoadedAsync(reports, CancellationToken.None);
        Console.WriteLine(
            $"первым загружен: {first.Name}, строк: {first.Rows}");
        break;
    }

    case "cancel":
    {
        Report slow = Require("archive.csv:2000:7,8");
        using var source = new CancellationTokenSource(250);
        try
        {
            await ReportLoader.LoadAsync(slow, source.Token);
            Console.WriteLine("отмена не сработала");
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine(
                $"отменено: {slow.Name} не загружен за 250 мс");
        }

        break;
    }

    case "broken":
    {
        Report broken = Require("broken.csv:50:ошибка");
        try
        {
            await ReportLoader.LoadAsync(broken, CancellationToken.None);
        }
        catch (InvalidDataException error)
        {
            Console.WriteLine($"await: {error.Message}");
        }

        try
        {
            _ = ReportLoader.LoadAsync(broken, CancellationToken.None).Result;
        }
        catch (AggregateException error)
        {
            Console.WriteLine(
                $"Result: {error.GetType().Name}, внутри " +
                $"{error.InnerException?.GetType().Name}");
        }

        break;
    }

    default:
    {
        Console.WriteLine($"неизвестный режим: {mode}");
        return 1;
    }
}

return 0;

static string Describe(string label, BatchResult result)
{
    return $"{label}: около {Round(result.ElapsedMs)} мс, " +
        $"файлов: {result.Files.Count}, " +
        $"строк: {result.TotalRows}, сумма: {result.TotalSum}";
}

static long Round(long milliseconds)
{
    return (milliseconds + 50) / 100 * 100;
}

static double Ratio(BatchResult sequential, BatchResult parallel)
{
    long sequentialMs = Round(sequential.ElapsedMs);
    long parallelMs = Math.Max(Round(parallel.ElapsedMs), 1);
    return (double)sequentialMs / parallelMs;
}

static Report Require(string line)
{
    return Report.TryParse(line, out Report report)
        ? report
        : throw new InvalidDataException($"строка не разобрана: {line}");
}
