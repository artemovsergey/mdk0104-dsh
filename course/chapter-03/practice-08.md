---
id: "3-p8"
kind: practice
number: 13
title: "Использование Task и async/await"
hours: 2
prerequisites: ["3-p7"]
outcomes: ["ПК 1.3", "ОК 5"]
sources: [csharp-async, csharp-async-scenarios, dotnet-thread]
file: "course/chapter-03/practice-08.md"
planned: false
---

# Практическая работа 8. Использование Task и async/await

**Тема:** задачи, `async`/`await`, `Task.WhenAll` и `Task.WhenAny`, отмена через
`CancellationTokenSource` и обработка исключений в асинхронном коде на примере
загрузки файлов отчётов.
**Аудитория:** группа ИБ-243, 3 курс, 5 семестр.
**Время:** 2 часа.
**Пререквизиты:** практика 7 «Синхронизация потоков» — потоки и общее
состояние; лекция 4 «Основы многопоточности и асинхронности» — `Task`,
`Task.Run`, пул потоков, `WhenAll`, `await` против `.Result`, отмена.

## Цель работы

Собрать консольную программу загрузки и обработки файлов отчётов: программа
разбирает манифест, загружает отчёты по очереди и параллельно, показывает
первый готовый файл, отменяет долгую загрузку по таймауту и объясняет разницу
между `await` и `.Result` на повреждённом отчёте.

## Что должно получиться

К концу занятия в вашем репозитории лежит решение `Practice08.slnx` с
проектами `src/AsyncLoad` и `tests/AsyncLoad.Tests`; `dotnet test` заканчивается
словом `Passed!`, а команда `dotnet run --project src/AsyncLoad -- parallel`
печатает три строки: время последовательной загрузки около 600 мс, время
параллельной около 300 мс и ускорение 2.0.

## Теоретическая часть

Для работы нужны четыре факта из лекции 4. Первый: `Task` — единица работы,
которую выполняет пул потоков, поэтому создавать поток на каждую мелкую
операцию не нужно. Второй: `await` освобождает поток на время ожидания, и
несколько ожиданий можно вести одновременно; `Task.WhenAll` ждёт весь набор,
`Task.WhenAny` — только первый завершившийся. Третий: отмена строится на
`CancellationTokenSource`, а токен передают в `Task.Delay` и в `Task.Run`.
Четвёртый: `await` пробрасывает исходное исключение, а `.Result` заворачивает
его в `AggregateException`.

Задержка загрузки в работе имитируется через `Task.Delay`, как в разделе 5
лекции: реальная сеть в аудитории не нужна, а поведение задач от этого не
меняется. Суммирование строк отчёта — вычисление, поэтому оно уходит на пул
через `Task.Run`: вычислению нужен поток, а ожиданию файла поток не нужен.

## Пошаговая реализация

### Шаг 1. Создать решение и консольный проект

**Зачем:** решение связывает программу и проект тестов, чтобы одна команда
проверяла оба проекта.

**Выполните:**

```bash
dotnet new sln -n Practice08
dotnet new console -o src/AsyncLoad -f net10.0
dotnet sln Practice08.slnx add src/AsyncLoad/AsyncLoad.csproj
```

**Ожидаемый вывод:**

```text
The template "Solution File" was created successfully.
The template "Console App" was created successfully.
Project `src/AsyncLoad/AsyncLoad.csproj` added to the solution.
```

После второй команды `dotnet new console` дополнительно печатает шаги
восстановления пакетов; в блоке выше они опущены.

**Проверка:** команда `dotnet sln Practice08.slnx list` перечисляет ровно один
проект — `src/AsyncLoad/AsyncLoad.csproj`; рядом лежит файл `Practice08.slnx`,
а не `Practice08.sln`.

**Скриншот:**

![Фактический прогон: список проектов решения после создания](assets/screenshots/3-p8/step-01.png)

На снимке фактический вывод `dotnet sln list` сразу после шага 1: в решении
один проект, тестовый появится только в шаге 8.

**Если пошло не так:** `MSBUILD : error MSB1003` означает, что команда
запущена в каталоге без файла решения; `NETSDK1045` — что установленный SDK
старее целевой платформы `net10.0`.

### Шаг 2. Разобрать строки манифеста отчётов

**Зачем:** список файлов приходит из внешней системы одной строкой на файл, и
опечатка в такой строке не должна превращаться в исключение внутри задачи, где
её труднее найти.

**Выполните:** создайте файл `src/AsyncLoad/Report.cs` с разбором строки.

```csharp
namespace AsyncLoad;

public sealed record Report(string Name, int DelayMs, int[]? Rows)
{
    public bool IsBroken => Rows is null;

    public static bool TryParse(string? line, out Report report)
    {
        report = default!;
        if (string.IsNullOrWhiteSpace(line))
        {
            return false;
        }

        string[] parts = line.Split(':');
        if (parts.Length != 3)
        {
            return false;
        }

        string name = parts[0].Trim();
        if (name.Length == 0)
        {
            return false;
        }

        if (!int.TryParse(parts[1], out int delay) || delay <= 0)
        {
            return false;
        }

        string rowsText = parts[2].Trim();
        if (rowsText == "ошибка")
        {
            report = new Report(name, delay, null);
            return true;
        }

        string[] tokens = rowsText.Split(',');
        int[] rows = new int[tokens.Length];
        for (int i = 0; i < tokens.Length; i++)
        {
            if (!int.TryParse(tokens[i], out int value) || value < 0)
            {
                return false;
            }

            rows[i] = value;
        }

        report = new Report(name, delay, rows);
        return true;
    }
}
```

**Выполните:** создайте файл `src/AsyncLoad/Reports.cs` со списком отчётов.

```csharp
namespace AsyncLoad;

public static class Reports
{
    public static Report[] CreateDefault()
    {
        string[] lines =
        {
            "sales.csv:300:10,20,30",
            "stock.csv:100:5,5",
            "visits.csv:200:1,2,3",
        };

        var reports = new List<Report>();
        foreach (string line in lines)
        {
            if (!Report.TryParse(line, out Report report))
            {
                throw new InvalidDataException($"строка не разобрана: {line}");
            }

            reports.Add(report);
        }

        return reports.ToArray();
    }
}
```

**Выполните:** замените содержимое `src/AsyncLoad/Program.cs` на программу с
режимами; пока в ней один режим `manifest`.

```csharp
using AsyncLoad;

Report[] reports = Reports.CreateDefault();
string mode = args.Length > 0 ? args[0] : "manifest";

switch (mode)
{
    case "manifest":
    {
        foreach (Report report in reports)
        {
            string rows = report.IsBroken
                ? "ошибка"
                : string.Join(",", report.Rows!);
            Console.WriteLine(
                $"{report.Name}: задержка {report.DelayMs} мс, " +
                $"строки {rows}");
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
```

```bash
dotnet run --project src/AsyncLoad -- manifest
```

**Ожидаемый вывод:**

```text
sales.csv: задержка 300 мс, строки 10,20,30
stock.csv: задержка 100 мс, строки 5,5
visits.csv: задержка 200 мс, строки 1,2,3
```

**Проверка:** в консоли три строки по числу файлов манифеста, и у каждого файла
видны задержка и строки. Замените третью строку в `Reports.cs` на
`visits.csv:200:ошибка` и убедитесь, что программа печатает
`visits.csv: задержка 200 мс, строки ошибка`: пометка сохраняется, а разбор не
падает.

**Скриншот:**

![Фактический прогон: манифест разобран в режиме manifest](assets/screenshots/3-p8/step-02.png)

На снимке фактический запуск режима `manifest`: три файла, у каждого своя
задержка и свой набор строк.

**Если пошло не так:** если `dotnet run` печатает `неизвестный режим:`,
аргумент не дошёл до программы: режим передают после `--`, как в команде
выше. Ошибка `CS0246` про тип `Report` означает, что файл `Report.cs` лежит не
в каталоге `src/AsyncLoad`.

### Шаг 3. Загрузить отчёты последовательно через await в цикле

**Зачем:** последовательная версия — точка отсчёта: она складывает все задержки
и показывает, сколько времени уходит, если ждать каждый файл по очереди.

**Выполните:** создайте файл `src/AsyncLoad/ReportLoader.cs`.

```csharp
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
```

`await Task.Delay` освобождает поток на время ожидания файла, а `Task.Run`
отправляет суммирование строк в пул: вычисление занимает поток, ожидание — нет.

**Выполните:** создайте файл `src/AsyncLoad/Batch.cs` с итогом пакета и
последовательной загрузкой.

```csharp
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
}
```

**Выполните:** добавьте в `Program.cs` новый блок `case` перед `default:` и
поменяйте режим по умолчанию на `sequential`.

```csharp
    case "sequential":
    {
        BatchResult result =
            await Batch.SequentialAsync(reports, CancellationToken.None);
        Console.WriteLine(Describe("последовательно", result));
        break;
    }
```

```csharp
string mode = args.Length > 0 ? args[0] : "sequential";
```

**Выполните:** допишите в конец `Program.cs`, после строки `return 0;`, две
функции вывода.

```csharp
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
```

Округление до 100 мс нужно, чтобы время на разных машинах было сопоставимо:
точное значение от запуска к запуску гуляет на десятки миллисекунд.

```bash
dotnet run --project src/AsyncLoad -- sequential
```

**Ожидаемый вывод:**

```text
последовательно: около 600 мс, файлов: 3, строк: 8, сумма: 76
```

**Проверка:** число миллисекунд близко к сумме задержек манифеста:
300 плюс 100 плюс 200 даёт около 600. Строк в сумме 8, сумма значений 76;
сверьте с манифестом из шага 2.

**Скриншот:**

![Фактический прогон: последовательная загрузка трёх отчётов](assets/screenshots/3-p8/step-03.png)

На снимке фактический запуск режима `sequential`: одна строка с временем,
количеством файлов, строк и суммой.

**Если пошло не так:** если время вышло меньше 100 мс, `LoadAsync` не ждёт
файл: проверьте, что первой строкой тела стоит
`await Task.Delay(report.DelayMs, token)`, а не сразу обработка строк. Ошибка
`CS0161` про отсутствие возвращаемого значения означает, что из
`SequentialAsync` пропала `return`.

### Шаг 4. Запустить загрузку параллельно через Task.WhenAll

**Зачем:** каждая загрузка ждёт свой файл, и ждать их можно одновременно;
вместо суммы задержек остаётся самая долгая из них.

**Выполните:** добавьте в класс `Batch` метод параллельной загрузки.

```csharp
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
```

**Выполните:** добавьте в `Program.cs` режим `parallel` и функцию отношения
времен.

```csharp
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
```

```csharp
static double Ratio(BatchResult sequential, BatchResult parallel)
{
    long sequentialMs = Round(sequential.ElapsedMs);
    long parallelMs = Math.Max(Round(parallel.ElapsedMs), 1);
    return (double)sequentialMs / parallelMs;
}
```

```bash
dotnet run --project src/AsyncLoad -- parallel
```

**Ожидаемый вывод:**

```text
последовательно: около 600 мс, файлов: 3, строк: 8, сумма: 76
параллельно: около 300 мс, файлов: 3, строк: 8, сумма: 76
ускорение: 2.0
```

**Проверка:** итоговая сумма в двух режимах совпала — 76, а время упало до
самой долгой загрузки, то есть до 300 мс. Если время не изменилось, задачи
создаются и ожидаются по одной: `await` стоит внутри цикла, а не после
`Task.WhenAll`.

**Скриншот:**

![Фактический прогон: параллельная и последовательная загрузка рядом](assets/screenshots/3-p8/step-04.png)

На снимке фактический запуск режима `parallel`: две строки с разным временем,
одинаковой суммой и посчитанное ускорение.

**Если пошло не так:** если `ускорение: 1.0`, а обе строки показывают по 600 мс,
`ParallelAsync` собирает задачи лениво и запускает их по очереди; проверьте,
что `Select` заканчивается `ToArray()` до `WhenAll`. Если программа печатает
`неизвестный режим: parallel`, блок `case "parallel"` попал внутрь другого
блока: все `case` идут на одном уровне, перед `default:`.

### Шаг 5. Дождаться первого готового отчёта через Task.WhenAny

**Зачем:** иногда нужен не весь набор, а первый готовый файл: показать
пользователю хоть что-то, пока остальные ещё загружаются.

**Выполните:** добавьте в `Batch` метод ожидания первого отчёта.

```csharp
    public static async Task<LoadedReport> FirstLoadedAsync(
        IReadOnlyList<Report> reports, CancellationToken token)
    {
        var pending = reports
            .Select(report => ReportLoader.LoadAsync(report, token))
            .ToList();
        Task<LoadedReport> first = await Task.WhenAny(pending);
        return await first;
    }
```

Второй `await` обязателен: `WhenAny` возвращает задачу-победителя, но не её
результат, а исключение победителя нужно пробросить в вызывающий код.

**Выполните:** добавьте в `Program.cs` режим `first`.

```csharp
    case "first":
    {
        LoadedReport first =
            await Batch.FirstLoadedAsync(reports, CancellationToken.None);
        Console.WriteLine(
            $"первым загружен: {first.Name}, строк: {first.Rows}");
        break;
    }
```

```bash
dotnet run --project src/AsyncLoad -- first
```

**Ожидаемый вывод:**

```text
первым загружен: stock.csv, строк: 2
```

**Проверка:** первым назван файл с самой короткой задержкой — `stock.csv`,
100 мс против 200 и 300 у остальных. Запустите режим дважды: имя не должно
меняться, потому что разрыв между задержками больше, чем разброс запуска.

**Скриншот:**

![Фактический прогон: первым загружен самый быстрый отчёт](assets/screenshots/3-p8/step-05.png)

На снимке фактический запуск режима `first`: одна строка с именем файла,
который завершился раньше остальных, и числом его строк.

**Если пошло не так:** если программа печатает имя `sales.csv`, задачи
создаются заново внутри `WhenAny` и порядок задаёт манифест; проверьте, что
список `pending` собран один раз, а `WhenAny` получает готовый список. Без
второго `await` компилятор не даст присвоить `Task<LoadedReport>` переменной
`LoadedReport` и сообщит `CS0029`.

### Шаг 6. Отменить загрузку через CancellationTokenSource

**Зачем:** долгую загрузку пользователь может закрыть, и программа обязана
остановиться сама, а не ждать недоступный файл до конца.

**Выполните:** добавьте в `Program.cs` режим `cancel` и функцию разбора одной
строки.

```csharp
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
```

```csharp
static Report Require(string line)
{
    return Report.TryParse(line, out Report report)
        ? report
        : throw new InvalidDataException($"строка не разобрана: {line}");
}
```

```bash
dotnet run --project src/AsyncLoad -- cancel
```

**Ожидаемый вывод:**

```text
отменено: archive.csv не загружен за 250 мс
```

**Проверка:** загрузка на 2000 мс прервалась через 250 мс, и в консоли нет
слова `Unhandled exception`: исключение отмены поймано. Код возврата команды
равен 0, это видно по `echo $?` сразу после запуска.

**Скриншот:**

![Фактический прогон: отмена долгой загрузки по таймауту](assets/screenshots/3-p8/step-06.png)

На снимке фактический запуск режима `cancel`: сообщение об отмене вместо
двухсекундного ожидания.

**Если пошло не так:** если программа молчит две секунды и печатает
`отмена не сработала`, токен не дошёл до `Task.Delay`; проверьте, что он
передаётся вторым аргументом. Если в консоли
`Unhandled exception: System.OperationCanceledException`, блок `catch` написан
для другого типа: `TaskCanceledException` наследуется от
`OperationCanceledException`, но не наоборот, поэтому ловить нужно базовый
класс, как в коде выше.

### Шаг 7. Сравнить await и .Result на повреждённом отчёте

**Зачем:** исключение из задачи появляется при ожидании, и вид ожидания решает,
что попадёт в `catch`: исходная ошибка или обёртка.

**Выполните:** добавьте в `Program.cs` режим `broken`.

```csharp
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
```

```bash
dotnet run --project src/AsyncLoad -- broken
```

**Ожидаемый вывод:**

```text
await: broken.csv: отчёт повреждён
Result: AggregateException, внутри InvalidDataException
```

**Проверка:** первая строка подтверждает, что `await` отдаёт
`InvalidDataException` напрямую, вторая — что `.Result` заворачивает ту же
ошибку в `AggregateException`, и исходный тип виден только в `InnerException`.

**Скриншот:**

![Фактический прогон: два способа ожидания одной задачи](assets/screenshots/3-p8/step-07.png)

На снимке фактический запуск режима `broken`: сообщение исходного исключения
от `await` и имя обёртки от `.Result` с типом вложенной ошибки.

**Если пошло не так:** если обе строки называют `InvalidDataException`, во
втором блоке остался `await` вместо `.Result`. Если программа печатает
`Unhandled exception: System.AggregateException`, блок `catch` написан для
`InvalidDataException` и обёртку не ловит.

### Шаг 8. Добавить тесты и прогнать их

**Зачем:** тесты фиксируют, что последовательный и параллельный режимы дают
одинаковый итог, а отмена и повреждённый отчёт не превращаются в молчаливый
сбой.

**Выполните:** создайте проект тестов и свяжите его с программой.

```bash
dotnet new xunit -o tests/AsyncLoad.Tests -f net10.0
dotnet add tests/AsyncLoad.Tests reference src/AsyncLoad
dotnet sln Practice08.slnx add \
    tests/AsyncLoad.Tests/AsyncLoad.Tests.csproj
```

**Ожидаемый вывод:**

```text
The template "xUnit Test Project" was created successfully.
Reference `..\..\src\AsyncLoad\AsyncLoad.csproj` added to the project.
Project `tests/AsyncLoad.Tests/AsyncLoad.Tests.csproj` added to the solution.
```

**Выполните:** удалите из проекта тестов файл `UnitTest1.cs` и создайте три
файла с проверками.

```csharp
using AsyncLoad;

namespace AsyncLoad.Tests;

public class ReportTests
{
    [Fact]
    public void Valid_line_is_parsed()
    {
        bool parsed =
            Report.TryParse("sales.csv:300:10,20,30", out Report report);

        Assert.True(parsed);
        Assert.Equal("sales.csv", report.Name);
        Assert.Equal(300, report.DelayMs);
        Assert.Equal(new[] { 10, 20, 30 }, report.Rows);
        Assert.False(report.IsBroken);
    }

    [Theory]
    [InlineData("")]
    [InlineData("sales.csv")]
    [InlineData("sales.csv:x:10")]
    [InlineData("sales.csv:0:10")]
    [InlineData("sales.csv:100:")]
    [InlineData("sales.csv:100:10,x")]
    [InlineData("sales.csv:100:-5")]
    [InlineData(":100:10")]
    public void Broken_line_is_rejected(string line)
    {
        Assert.False(Report.TryParse(line, out _));
    }

    [Fact]
    public void Error_marker_marks_report_as_broken()
    {
        bool parsed =
            Report.TryParse("broken.csv:50:ошибка", out Report report);

        Assert.True(parsed);
        Assert.True(report.IsBroken);
        Assert.Null(report.Rows);
    }
}
```

```csharp
using AsyncLoad;

namespace AsyncLoad.Tests;

public class LoaderTests
{
    [Fact]
    public async Task Load_returns_rows_and_sum()
    {
        Report report = Parse("sales.csv:10:10,20,30");

        LoadedReport loaded =
            await ReportLoader.LoadAsync(report, CancellationToken.None);

        Assert.Equal("sales.csv", loaded.Name);
        Assert.Equal(3, loaded.Rows);
        Assert.Equal(60, loaded.Sum);
    }

    [Fact]
    public async Task Await_throws_original_exception()
    {
        Report report = Parse("broken.csv:10:ошибка");

        await Assert.ThrowsAsync<InvalidDataException>(
            () => ReportLoader.LoadAsync(report, CancellationToken.None));
    }

    [Fact]
    public async Task Result_wraps_exception_into_aggregate()
    {
        Report broken = Parse("broken.csv:10:ошибка");
        Task<LoadedReport> task =
            ReportLoader.LoadAsync(broken, CancellationToken.None);

        try
        {
            // .Result здесь — предмет проверки, а не способ ждать.
#pragma warning disable xUnit1031
            _ = task.Result;
#pragma warning restore xUnit1031
            Assert.Fail("ожидали AggregateException");
        }
        catch (AggregateException error)
        {
            Assert.IsType<InvalidDataException>(error.InnerException);
        }
    }

    [Fact]
    public async Task Load_honours_cancellation()
    {
        Report report = Parse("archive.csv:5000:1,2");
        using var source = new CancellationTokenSource(50);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => ReportLoader.LoadAsync(report, source.Token));
    }

    private static Report Parse(string line)
    {
        return Report.TryParse(line, out Report report)
            ? report
            : throw new ArgumentException($"строка не разобрана: {line}");
    }
}
```

```csharp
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
```

Шаблон `net10.0` подключает пространство `Xunit` глобально, поэтому `[Fact]` и
`Assert` видны без отдельной директивы.

```bash
dotnet test Practice08.slnx --nologo -v q
```

**Ожидаемый вывод:**

```text
Passed!  - Failed:     0, Passed:    18, Skipped:     0, Total:    18,
Duration: 1 s - AsyncLoad.Tests.dll (net10.0)
```

В консоли итоговая строка печатается одной строкой; здесь она перенесена,
чтобы не выходить за 80 знаков.

**Проверка:** в строке `Passed!` стоит `Failed: 0` и `Passed: 18`; код возврата
`dotnet test` равен 0. Восемнадцать тестов складываются из восьми случаев
`[Theory]` и десяти `[Fact]`.

**Скриншот:**

![Фактический прогон: тесты эталона зелёные](assets/screenshots/3-p8/step-08.png)

На снимке фактический вывод `dotnet test` для решения практики: одна тестовая
сборка, восемнадцать пройденных тестов, ноль упавших.

**Если пошло не так:** сообщение `CS0246` про тип `Batch` означает, что не
выполнена команда `dotnet add` со словом `reference`; красный тест
`Parallel_finishes_faster_than_sequential` на быстрой машине говорит о том, что
задержки в `Small` слишком малы — увеличьте их до 100 мс. Если сборка выдаёт
предупреждение `xUnit1031` на `.Result`, в тесте нет строк
`#pragma warning disable xUnit1031` и `restore`: анализатор не знает, что
блокирующее ожидание здесь — предмет проверки.

## Варианты заданий

Контракт во всех вариантах один: манифест из трёх строк вида
`имя:задержка:строки`, загрузка через `Task.Delay`, суммирование через
`Task.Run`, отмена по таймауту 250 мс и сравнение `await` с `.Result`. Меняются
предметная область и набор файлов в манифесте. Столбец «Ожидаемый результат»
показывает итог последовательной загрузки и время параллельной.

| № | Данные и предметная область | Ожидаемый результат для данных варианта |
|---|---|---|
| 1 | Склад стройматериалов: `goods.csv:300:10,20,30`, `stock.csv:100:5,5`, `visits.csv:200:1,2,3` | строк 8, сумма 76; 600 мс и 300 мс |
| 2 | Аптека: `sales.csv:150:4,6`, `stock.csv:250:3`, `orders.csv:50:2,2,2` | строк 6, сумма 19; 450 мс и 250 мс |
| 3 | Библиотека: `books.csv:200:7,3`, `readers.csv:100:1`, `loans.csv:400:5,5,5` | строк 6, сумма 26; 700 мс и 400 мс |
| 4 | Автосервис: `work.csv:120:9,1`, `parts.csv:260:4`, `pay.csv:80:6,6` | строк 5, сумма 26; 460 мс и 260 мс |
| 5 | Кофейня: `day.csv:90:3,7`, `week.csv:310:5`, `month.csv:180:2,8,10` | строк 6, сумма 35; 580 мс и 310 мс |
| 6 | Поликлиника: `receipts.csv:240:2,4,6`, `visits.csv:60:1`, `plans.csv:300:9` | строк 5, сумма 22; 600 мс и 300 мс |
| 7 | Университет: `exams.csv:180:5,5`, `scores.csv:220:4,4`, `plans.csv:140:6` | строк 5, сумма 24; 540 мс и 220 мс |
| 8 | Логистика: `trips.csv:350:8`, `routes.csv:150:2,2`, `fuel.csv:200:3,4` | строк 5, сумма 19; 700 мс и 350 мс |
| 9 | Банк: `payments.csv:120:7,7,7`, `limits.csv:280:1`, `fees.csv:160:2` | строк 5, сумма 24; 560 мс и 280 мс |
| 10 | Типография: `orders.csv:210:4,4`, `paper.csv:90:6`, `ink.csv:130:5,5` | строк 5, сумма 24; 430 мс и 210 мс |
| 11 | Ферма: `milk.csv:300:12`, `feed.csv:120:3,3`, `herd.csv:180:4,4` | строк 5, сумма 26; 600 мс и 300 мс |
| 12 | Телеком: `calls.csv:160:9,1`, `sms.csv:240:2`, `traffic.csv:80:3,3,3` | строк 6, сумма 21; 480 мс и 240 мс |
| 13 | Школа: `grades.csv:140:5,4,3`, `classes.csv:260:2`, `parents.csv:100:1,1` | строк 6, сумма 16; 500 мс и 260 мс |
| 14 | Кинотеатр: `tickets.csv:220:6,6`, `halls.csv:340:1`, `snacks.csv:120:4,4` | строк 5, сумма 21; 680 мс и 340 мс |
| 15 | ЖКХ: `meters.csv:110:8,2`, `bills.csv:290:5`, `payments.csv:170:7,3` | строк 5, сумма 25; 570 мс и 290 мс |

Приёмочный критерий варианта: программа, запущенная на манифесте своего
варианта, печатает то же число строк и ту же сумму, а параллельное время
примерно равно самой долгой задержке набора; команда
`dotnet test Practice08.slnx --nologo -v q` остаётся зелёной.

## Критерии оценки

| Критерий | Баллы |
|---|---|
| Решение собирается, режим `manifest` печатает разбор манифеста | 10 |
| `TryParse` отклоняет испорченные строки и узнаёт пометку «ошибка» | 15 |
| Последовательная загрузка через `await` в цикле и `Stopwatch` | 15 |
| `Task.WhenAll` даёт тот же итог при меньшем времени | 20 |
| `Task.WhenAny` возвращает первым самый быстрый отчёт | 10 |
| Отмена через `CancellationTokenSource` даёт `OperationCanceledException` | 15 |
| Разница `await` и `.Result` показана на повреждённом отчёте | 5 |
| Тесты добавлены, `dotnet test` зелёный, не меньше шести тестов | 10 |

## Контрольные вопросы

1. Почему `await Task.Delay` не занимает поток пула, а `Thread.Sleep` занимает?
2. Почему параллельная загрузка трёх отчётов занимает около 300 мс, а не
   около 600?
3. Чем `Task.WhenAny` отличается от `Task.WhenAll` и когда нужен каждый?
4. Почему `await` пробрасывает `InvalidDataException`, а `.Result` —
   `AggregateException`, и чем опасно `.Result` в потоке интерфейса?
5. Что произойдёт, если передать в `LoadAsync` токен с уже истёкшим таймаутом,
   и почему отмена сработает раньше задержки?

## Требования к репозиторию

- Проекты `src/AsyncLoad` и `tests/AsyncLoad.Tests` в решении
  `Practice08.slnx`.
- `dotnet build` и `dotnet test` проходят без ошибок.
- В `README.md` указаны номер варианта, манифест варианта и команда запуска.
- Сообщения программы написаны по-русски и объясняют, что происходит с
  загрузкой; это результат ОК 5.

## Материалы

- [Асинхронное программирование в C#](https://learn.microsoft.com/ru-ru/dotnet/csharp/asynchronous-programming/)
  — `async`, `await` и возвращаемые типы.
- [Сценарии асинхронного программирования](https://learn.microsoft.com/ru-ru/dotnet/csharp/asynchronous-programming/async-scenarios)
  — когда ждать набор задач, а когда первую.
- [Класс Thread](https://learn.microsoft.com/ru-ru/dotnet/api/system.threading.thread)
  — сравнение потока с задачей из пула.
- Эталон: `solutions/practice-08/` — 18 тестов, `dotnet test` зелёный.
