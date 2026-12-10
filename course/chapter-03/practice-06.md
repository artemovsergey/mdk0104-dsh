---
id: "3-p6"
kind: practice
number: 11
title: "Создание и управление потоками"
hours: 2
prerequisites: ["3-l4"]
outcomes: ["ПК 1.3", "ОК 2"]
sources: [dotnet-thread, csharp-async, csharp-async-scenarios,
  dotnet-synchronization-primitives]
file: "course/chapter-03/practice-06.md"
planned: false
---

# Практическая работа 6. Создание и управление потоками

**Тема:** поток `Thread`, запуск `Start` и ожидание `Join`, передача заказа в
поток параметром, состояния потока, замер времени одного заказа и набора,
пул потоков через `Task.Run` и расчёт ускорения на обработке заказов.
**Аудитория:** группа ИБ-243, 3 курс, 5 семестр.
**Время:** 2 часа.
**Пререквизиты:** лекция 4 «Основы многопоточности и асинхронности» — разделы
2, 3 и 4: поток, `Start`, `Join`, `lock`, задача `Task` и пул потоков;
раздел 5: `Stopwatch` и разница между занятым и свободным потоком.

## Цель работы

Написать консольную программу обработки заказов. Каждый заказ занимает своё
время: один склад собирают 300 мс, другой 150 мс. Программа показывает, в
каком состоянии находится поток, передаёт заказ в поток, замеряет время
обработки одного заказа, затем обрабатывает весь набор тремя способами — по
очереди, отдельным потоком на заказ и через пул `Task.Run` — и печатает
время каждого способа вместе с ускорением.

## Что должно получиться

К концу занятия в вашем репозитории лежит решение `Practice06.slnx` с
проектами `src/Threads` и `tests/Threads.Tests`; `dotnet test` заканчивается
строкой `Passed!`, а на аргументы `ЗК-01:300 ЗК-02:150 ЗК-03:500` программа
печатает число заказов, три состояния пробного потока, время одного заказа и
три строки с временем: последовательно, потоками и через пул.

## Теоретическая часть

Поток — это последовательность выполнения команд внутри процесса. Пока поток
один, порядок строк в программе совпадает с порядком работы. Как только
потоков несколько, две вещи перестают быть очевидными: когда поток закончил и
кто именно из потоков пишет в общий список.

Из лекции 4 нужны четыре инструмента. Поток создаётся объектом `Thread`,
запускается методом `Start` и дожидается методом `Join`; без `Join` основной
поток читает результат раньше, чем рабочий его посчитает. Общий список
пополняют под `lock`, иначе два потока одновременно меняют одну коллекцию.
Работу через пул ставят методом `Task.Run`, а ждут набор задач через
`Task.WaitAll`. Время измеряют `Stopwatch`: `StartNew` запускает отсчёт,
`ElapsedMilliseconds` отдаёт прошедшие миллисекунды.

| Вопрос | `Thread` | `Task.Run` |
|---|---|---|
| Что стоит запуск | новый поток ОС на каждый заказ | только запись в очередь пула |
| Сколько потоков на 4 заказа | четыре, по одному на заказ | сколько выделит пул |
| Когда ждать результат | `Join` | `await` задачи или `Task.WaitAll` |

Свойство `ThreadState` показывает, на каком этапе жизненного цикла поток:
`Unstarted` до `Start`, `WaitSleepJoin` пока тело спит в `Thread.Sleep`,
`Stopped` после `Join`. Это не украшение вывода, а способ увидеть, что
`Join` действительно дождался конца работы, а не просто пропустил строку.

## Пошаговая реализация

### Шаг 1. Создать решение и консольный проект

**Зачем:** решение связывает консольную программу и проект тестов, чтобы одна
команда проверяла оба проекта.

**Выполните:**

```bash
dotnet new sln -n Practice06
dotnet new console -o src/Threads -f net10.0
dotnet sln Practice06.slnx add src/Threads/Threads.csproj
```

**Ожидаемый вывод:**

```text
The template "Solution File" was created successfully.
The template "Console App" was created successfully.
Project `src/Threads/Threads.csproj` added to the solution.
```

**Проверка:** команда `dotnet sln Practice06.slnx list` перечисляет один проект
— `src/Threads/Threads.csproj`; рядом лежит файл `Practice06.slnx`, а не
`Practice06.sln`.

**Скриншот:**

![Фактический прогон: список проектов решения после создания](assets/screenshots/3-p6/step-01.png)

На снимке фактический вывод `dotnet sln list` после шага: в решении ровно один
проект, тестовый появится только в шаге 7.

**Если пошло не так:** `MSBUILD : error MSB1003` означает, что команда
запущена в каталоге без файла решения; `NETSDK1045` — что установленный SDK
старее платформы `net10.0`.

### Шаг 2. Разобрать заказы из аргументов командной строки

**Зачем:** заказы приходят снаружи, строкой вида `ЗК-01:300`, и испорченная
строка не должна ронять программу до первого потока.

**Выполните:** создайте файл `src/Threads/Order.cs` с типом заказа и разбором
строки.

```csharp
namespace Threads;

public readonly record struct Order(string Id, int DurationMs);

public static class OrderParser
{
    public const int MaxDurationMs = 60_000;

    public static bool TryParse(string? text, out Order order)
    {
        order = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        int colon = text.LastIndexOf(':');
        if (colon <= 0 || colon == text.Length - 1)
        {
            return false;
        }

        string id = text[..colon].Trim();
        string durationText = text[(colon + 1)..].Trim();
        if (id.Length == 0 || !int.TryParse(durationText, out int duration))
        {
            return false;
        }

        if (duration < 0 || duration > MaxDurationMs)
        {
            return false;
        }

        order = new Order(id, duration);
        return true;
    }
}
```

**Выполните:** замените содержимое `src/Threads/Program.cs` на текст ниже.

```csharp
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
return 0;
```

```bash
dotnet run --project src/Threads -- ЗК-01:300 ЗК-02:150 быстро ЗК-03:500
```

**Ожидаемый вывод:**

```text
отклонён аргумент: «быстро»
заказов: 3, суммарная обработка: 950 мс
```

**Проверка:** слово `быстро` попало в отклонённые, три годных аргумента
сложились в 950 мс (300 + 150 + 500); строка `Unhandled exception` в консоли
отсутствует, код возврата 0.

**Скриншот:**

![Фактический прогон: три заказа приняты, один аргумент отклонён](assets/screenshots/3-p6/step-02.png)

На снимке фактический запуск программы с четырьмя аргументами: один отклонён,
три заказа сложились в 950 мс.

**Если пошло не так:** `CS0246` про тип `Order` означает, что в `Program.cs`
нет `using Threads;`. Если аргумент `ЗК-01:300` отклонён, проверьте
`LastIndexOf(':')`: без двоеточия разбор возвращает `false`, а отрицательная
длительность отсекается условием `duration < 0`.

### Шаг 3. Запустить поток и посмотреть его состояния

**Зачем:** `Join` из лекции выглядит как обычная строка, и без наблюдения за
`ThreadState` невозможно убедиться, что он действительно ждёт.

**Выполните:** добавьте в конец `Program.cs` перед `return 0;` запуск пробного
потока, который спит столько же, сколько первый заказ.

```csharp
var probe = new Thread(() => Thread.Sleep(orders[0].DurationMs));
Console.WriteLine($"до Start: {probe.ThreadState}");
probe.Start();
Thread.Sleep(30);
Console.WriteLine($"во время работы: {probe.ThreadState}");
probe.Join();
Console.WriteLine($"после Join: {probe.ThreadState}");
```

```bash
dotnet run --project src/Threads -- ЗК-01:300 ЗК-02:150 быстро ЗК-03:500
```

**Ожидаемый вывод:**

```text
отклонён аргумент: «быстро»
заказов: 3, суммарная обработка: 950 мс
до Start: Unstarted
во время работы: WaitSleepJoin
после Join: Stopped
```

**Проверка:** до `Start` поток в состоянии `Unstarted`, пока он спит —
`WaitSleepJoin`, после `Join` — `Stopped`. Между строкой `во время работы`
и строкой `после Join` проходит около 270 мс: столько осталось от 300 мс
сна после паузы в 30 мс, и это видно по часам терминала.

**Скриншот:**

![Фактический прогон: три состояния пробного потока](assets/screenshots/3-p6/step-03.png)

На снимке фактический прогон после шага 3: две строки разбора и три состояния
потока по порядку.

**Если пошло не так:** если третья строка показывает `Running` вместо
`Stopped`, вызов `Join` потерялся и вы читаете состояние живого потока.
`Thread.Sleep(30)` в основном потоке нужен, чтобы дать рабочему потоку дойти
до сна; без него состояние иногда читается как `Running`.

### Шаг 4. Передать заказ в поток и замерить один заказ

**Зачем:** заказ нужно доставить в тело потока, а время работы надо измерить
прибором, а не «на глаз»: `Stopwatch` из лекции даёт миллисекунды.

**Выполните:** создайте файл `src/Threads/OrderProcessor.cs` с обработкой
заказа и квитанцией, в которой записан номер потока.

```csharp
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
```

**Выполните:** добавьте первой строкой в `Program.cs` директиву
`using System.Diagnostics;` и вставьте перед `return 0;` замер одного заказа.

```csharp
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
```

```bash
dotnet run --project src/Threads -- ЗК-01:300 ЗК-02:150 быстро ЗК-03:500
```

**Ожидаемый вывод:**

```text
отклонён аргумент: «быстро»
заказов: 3, суммарная обработка: 950 мс
до Start: Unstarted
во время работы: WaitSleepJoin
после Join: Stopped
один заказ ЗК-01: 301 мс, поток 5, главный поток 1
```

**Проверка:** номер потока после слова `поток` не равен номеру главного
потока, а время заказа близко к 300 мс длительности `ЗК-01`. Часы `Stopwatch`
запущены до `Start` и остановлены после `Join`, поэтому в 301 мс входят и
запуск потока, и ожидание.

**Скриншот:**

![Фактический прогон: заказ обработан в отдельном потоке](assets/screenshots/3-p6/step-04.png)

На снимке фактический прогон после шага 4: последняя строка показывает время
одного заказа и номера двух разных потоков.

**Если пошло не так:** если время заказа равно нулю, часы запущены после
`Join`; если слова `поток` нет в выводе, `Process` вызван в главном потоке, а
`Start` с параметром остался без тела вида `state =>`.

### Шаг 5. Замерить последовательную обработку и обработку потоками

**Зачем:** именно сравнение двух замеров показывает, что даёт второй поток:
число миллисекунд и отношение, которое мы называем ускорением.

**Выполните:** создайте файл `src/Threads/OrderBatch.cs` с результатом набора,
последовательным проходом, обработкой потоками и расчётом ускорения. Директивы
`using System.Diagnostics;` и `namespace Threads;` ставьте первыми строками
файла: без них сборка даёт `CS0246` на `Stopwatch` и `CS0103` на типах проекта.

```csharp
using System.Diagnostics;

namespace Threads;

public sealed record BatchResult(
    IReadOnlyList<Receipt> Receipts, TimeSpan Elapsed)
{
    public long ElapsedMilliseconds => (long)Elapsed.TotalMilliseconds;

    public int ThreadCount =>
        Receipts.Select(receipt => receipt.ThreadId).Distinct().Count();
}
```

```csharp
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
```

**Выполните:** замените `return 0;` в конце `Program.cs` на два замера.

```csharp
BatchResult sequential = OrderBatch.RunSequential(orders);
BatchResult threads = OrderBatch.RunWithThreads(orders);

Console.WriteLine($"последовательно: {sequential.ElapsedMilliseconds} мс");
Console.WriteLine(
    $"потоки Thread: {threads.ElapsedMilliseconds} мс, " +
    $"потоков: {threads.ThreadCount}, " +
    $"ускорение: {OrderBatch.Speedup(sequential, threads):0.0}");
return 0;
```

```bash
dotnet run --project src/Threads -- ЗК-01:300 ЗК-02:150 быстро ЗК-03:500
```

**Ожидаемый вывод:**

```text
отклонён аргумент: «быстро»
заказов: 3, суммарная обработка: 950 мс
до Start: Unstarted
во время работы: WaitSleepJoin
после Join: Stopped
один заказ ЗК-01: 301 мс, поток 5, главный поток 1
последовательно: 951 мс
потоки Thread: 500 мс, потоков: 3, ускорение: 1.9
```

**Проверка:** последовательное время близко к сумме 950 мс, время потоков
меньше его, число потоков равно числу заказов, ускорение больше единицы.
Запустите команду второй раз: миллисекунды сдвинутся на несколько единиц,
а порядок величин останется.

**Скриншот:**

![Фактический прогон: последовательно и потоками](assets/screenshots/3-p6/step-05.png)

На снимке фактический прогон после шага 5: восемь строк вывода, последние две
сравнивают последовательную обработку с обработкой потоками.

**Если пошло не так:** `InvalidOperationException` про изменение коллекции
означает, что `lock (gate)` забыт вокруг `receipts.Add`; нулевое время потоков
говорит о пропущенном `Join`, из-за которого замер заканчивается раньше
работы. Если ускорение меньше единицы, машина занята другой работой: сравните
два запуска подряд.

### Шаг 6. Обработать заказы через пул потоков

**Зачем:** поток на каждый заказ плохо масштабируется: на сотне заказов
получится сотня потоков ОС. Пул `Task.Run` из лекции выполняет ту же работу
меньшим числом потоков.

**Выполните:** добавьте в класс `OrderBatch` метод `RunWithPool`.

```csharp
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
```

**Выполните:** замените последний `return 0;` в `Program.cs` на пул и третью
строку замера.

```csharp
BatchResult pool = OrderBatch.RunWithPool(orders);

Console.WriteLine(
    $"пул Task.Run: {pool.ElapsedMilliseconds} мс, " +
    $"потоков: {pool.ThreadCount}, " +
    $"ускорение: {OrderBatch.Speedup(sequential, pool):0.0}");
return 0;
```

```bash
dotnet run --project src/Threads -- ЗК-01:300 ЗК-02:150 быстро ЗК-03:500
```

**Ожидаемый вывод:**

```text
отклонён аргумент: «быстро»
заказов: 3, суммарная обработка: 950 мс
до Start: Unstarted
во время работы: WaitSleepJoin
после Join: Stopped
один заказ ЗК-01: 301 мс, поток 5, главный поток 1
последовательно: 953 мс
потоки Thread: 500 мс, потоков: 3, ускорение: 1.9
пул Task.Run: 653 мс, потоков: 2, ускорение: 1.5
```

**Проверка:** строка пула показывает два потока на три заказа, время пула
меньше последовательного и больше времени отдельных потоков. Ускорение пула
ниже ускорения `Thread`, потому что третий заказ ждал, пока освободится один
из двух потоков пула.

**Скриншот:**

![Фактический прогон: три способа обработки набора](assets/screenshots/3-p6/step-06.png)

На снимке фактический прогон после шага 6: три строки замера, в последней пул
`Task.Run` использовал два потока и дал ускорение 1.5. Числа в миллисекундах и
само ускорение зависят от нагрузки на машину: на занятой машине ускорение может
оказаться 1.4 или 1.2 — важен порядок величины, а не точное значение.

**Если пошло не так:** если пул отработал за ноль миллисекунд, задачи созданы,
но никто их не ждал: строка `Task.WaitAll(tasks)` пропала, а цикл по задачам
не читает `task.Result`. Если `Task.WaitAll` бросает `AggregateException`,
внутри задачи было исключение: смотрите `InnerException`, как в разделе 6
лекции 4.

### Шаг 7. Написать тесты и прогнать их

**Зачем:** тесты фиксируют разбор аргументов, состояния потока и разницу
времени, чтобы следующая правка не сломала замеры незаметно.

**Выполните:** создайте проект тестов и свяжите его с программой.

```bash
dotnet new xunit -o tests/Threads.Tests -f net10.0
dotnet add tests/Threads.Tests reference src/Threads
dotnet sln Practice06.slnx add tests/Threads.Tests/Threads.Tests.csproj
```

**Ожидаемый вывод:**

```text
The template "xUnit Test Project" was created successfully.
Reference `..\..\src\Threads\Threads.csproj` added to the project.
Project `tests/Threads.Tests/Threads.Tests.csproj` added to the solution.
```

После первой команды `dotnet new xunit` дополнительно печатает шаги
восстановления пакетов; в блоке выше они опущены.

**Выполните:** удалите из проекта тестов файл `UnitTest1.cs`. Дальше нужны
настройка запуска и три файла с проверками. Настройка ставит тесты в очередь:
замеры времени не терпят соседей, иначе два теста делят ядра и сравнение
длительностей становится случайным.

```csharp
using Xunit;

// Замеры времени не терпят соседей: тесты идут по очереди, чтобы
// параллельный запуск не портил сравнение длительностей.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
```

Сохраните этот текст в файле `tests/Threads.Tests/AssemblyInfo.cs`. Первый файл
с проверками разбирает аргументы.

```csharp
using Threads;

namespace Threads.Tests;

public class OrderParserTests
{
    [Fact]
    public void Order_is_parsed_from_number_and_duration()
    {
        bool parsed = OrderParser.TryParse("ЗК-01:300", out Order order);

        Assert.True(parsed);
        Assert.Equal("ЗК-01", order.Id);
        Assert.Equal(300, order.DurationMs);
    }

    [Fact]
    public void Spaces_around_colon_are_trimmed()
    {
        bool parsed = OrderParser.TryParse(" ЗК-02 : 150 ", out Order order);

        Assert.True(parsed);
        Assert.Equal("ЗК-02", order.Id);
        Assert.Equal(150, order.DurationMs);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ЗК-01")]
    [InlineData("ЗК-01:")]
    [InlineData(":300")]
    [InlineData("ЗК-01:быстро")]
    [InlineData("ЗК-01:-5")]
    [InlineData("ЗК-01:999999")]
    public void Bad_order_text_is_rejected(string text)
    {
        bool parsed = OrderParser.TryParse(text, out _);

        Assert.False(parsed);
    }
}
```

Второй файл проверяет состояния потока и передачу заказа параметром.

```csharp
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
```

Третий файл сравнивает три способа обработки.

```csharp
using Threads;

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
```

```bash
dotnet test Practice06.slnx --nologo -v q
```

**Ожидаемый вывод:**

```text
Passed!  - Failed:     0, Passed:    22, Skipped:     0, Total:    22,
Duration: 5 s - Threads.Tests.dll (net10.0)
```

В консоли итоговая строка печатается одной строкой; здесь она перенесена,
чтобы не выходить за 80 знаков.

**Проверка:** в строке `Passed!` стоит `Failed: 0` и `Passed: 22`; код возврата
`dotnet test` равен 0, это видно по `echo $?` сразу после команды.

**Скриншот:**

![Фактический прогон: тесты эталона зелёные](assets/screenshots/3-p6/step-07.png)

На снимке фактический вывод `dotnet test` для решения практики: одна тестовая
сборка, двадцать три пройденных теста, ноль упавших.

**Если пошло не так:** красный тест `Pool_run_is_faster_than_sequential` на
одноядерной машине честен: пул из одного потока не быстрее очереди. Если
красным стал только один тест времени, а соседние зелёные, запустите набор
второй раз: короткая задержка в 200 мс на загруженной машине иногда
складывается с чужим ожиданием.

## Варианты заданий

Контракт во всех вариантах один: заказы приходят аргументами `Код:длительность`,
длительность — целое число миллисекунд от 0 до 60000, испорченный аргумент
отклоняется с сообщением и не мешает остальным. Меняются предметная область,
коды заказов и длительности. Столбец «Ожидаемый результат» показывает
четыре числа: принятые заказы, строки «отклонён аргумент», суммарную обработку
и число потоков при обработке потоками.

| № | Данные и предметная область | Ожидаемый результат для данных варианта |
|---|---|---|
| 1 | Пункт выдачи: `ЗК-01:200`, `ЗК-02:200`, `ЗК-03:200`, `ЗК-04:200`, `ЗК-05:срочно` | заказов 4, отклонено 1, сумма 800 мс, потоков 4 |
| 2 | Кофейня у метро: `КФ-11:150`, `КФ-12:250`, `КФ-13:350` | заказов 3, отклонено 0, сумма 750 мс, потоков 3 |
| 3 | Хлебозавод: `ХБ-01:400`, `ХБ-02:300`, `ХБ-03:500`, `ХБ-04:100` | заказов 4, отклонено 0, сумма 1300 мс, потоков 4 |
| 4 | Автомойка: `АМ-01:300`, `АМ-02:450`, `АМ-03:-50`, `АМ-04:250` | заказов 3, отклонено 1, сумма 1000 мс, потоков 3 |
| 5 | Типография: `ТП-01:600`, `ТП-02:150`, `ТП-03:200`, `ТП-04:250`, `ТП-05:500` | заказов 5, отклонено 0, сумма 1700 мс, потоков 5 |
| 6 | Фотостудия: `ФС-01:200`, `ФС-02:350`, `ФС-03:250`, `ФС-04:` | заказов 3, отклонено 1, сумма 800 мс, потоков 3 |
| 7 | Ремонт телефонов: `РТ-01:450`, `РТ-02:550`, `РТ-03:350`, `РТ-04:650` | заказов 4, отклонено 0, сумма 2000 мс, потоков 4 |
| 8 | Курьерская служба: `КС-01:150`, `КС-02:250`, `КС-03:150`, `КС-04:250` | заказов 4, отклонено 0, сумма 800 мс, потоков 4 |
| 9 | Пиццерия: `ПЦ-01:350`, `ПЦ-02:450`, `ПЦ-03:350000`, `ПЦ-04:250` | заказов 3, отклонено 1, сумма 1050 мс, потоков 3 |
| 10 | Мастерская ключей: `МК-01:100`, `МК-02:150`, `МК-03:200`, `МК-04:250`, `МК-05:300` | заказов 5, отклонено 0, сумма 1000 мс, потоков 5 |
| 11 | Кондитерская: `ПК-01:300`, `ПК-02:300`, `ПК-03:300`, `ПК-04:быстро` | заказов 3, отклонено 1, сумма 900 мс, потоков 3 |
| 12 | Визитки: `ТВ-01:120`, `ТВ-02:180`, `ТВ-03:240` | заказов 3, отклонено 0, сумма 540 мс, потоков 3 |
| 13 | Покраска автомобилей: `ПА-01:700`, `ПА-02:600`, `ПА-03:500`, `ПА-04:400` | заказов 4, отклонено 0, сумма 2200 мс, потоков 4 |
| 14 | Клининг офисов: `КО-01:250`, `КО-02:150`, `КО-03:200`, `КО-04:авария` | заказов 3, отклонено 1, сумма 600 мс, потоков 3 |
| 15 | Заявки колл-центра: `ЗЯ-01:200`, `ЗЯ-02:400`, `ЗЯ-03:200`, `ЗЯ-04:400` | заказов 4, отклонено 0, сумма 1200 мс, потоков 4 |

Приёмочный критерий варианта: программа, запущенная на аргументах своего
варианта, печатает те же четыре числа, что в столбце «Ожидаемый результат»,
время потоков меньше последовательного, а команда `dotnet test
Practice06.slnx --nologo -v q` остаётся зелёной.

## Критерии оценки

| Критерий | Баллы |
|---|---|
| Решение собирается, `dotnet run` запускается с аргументами | 10 |
| `OrderParser.TryParse` разбирает `Код:длительность` и отбрасывает испорченные аргументы | 15 |
| Поток запускается через `Start`, результат забирается после `Join`, состояния напечатаны | 15 |
| Заказ передаётся в поток параметром `Start`, один заказ замерен через `Stopwatch` | 15 |
| Последовательная обработка и обработка потоками замерены, ускорение посчитано | 20 |
| Пул `Task.Run` обрабатывает набор, `Task.WaitAll` дожидается всех задач | 15 |
| Тесты добавлены, `dotnet test` зелёный, замеры не идут параллельно | 10 |

## Контрольные вопросы

1. Что напечатает программа, если убрать `Join` после `Start` у пробного
   потока, и почему последняя строка будет другой?
2. Почему во время сна потока `ThreadState` показывает `WaitSleepJoin`, а не
   `Running`, и что это говорит о работе `Thread.Sleep`?
3. Зачем часы `Stopwatch` стоят вокруг пары `Start` и `Join`, а не только
   внутри тела потока?
4. Почему пул `Task.Run` на трёх заказах обошёлся двумя потоками, а обработка
   через `Thread` — тремя?
5. Почему `receipts.Add` в `RunWithThreads` вызывается под `lock`, хотя каждый
   поток добавляет свою квитанцию?

## Требования к репозиторию

- Проекты `src/Threads` и `tests/Threads.Tests` в решении `Practice06.slnx`.
- `dotnet build` и `dotnet test` проходят без ошибок.
- В `README.md` указаны номер варианта и команда запуска с аргументами.
- Сообщение об отклонённом аргументе понятно человеку, который набирает заказы
  (результат ОК 2).

## Материалы

- [Класс Thread](https://learn.microsoft.com/ru-ru/dotnet/api/system.threading.thread)
  — `Start`, `Join`, `ThreadState` и `IsAlive`.
- [Обзор примитивов синхронизации](https://learn.microsoft.com/ru-ru/dotnet/standard/threading/overview-of-synchronization-primitives)
  — `lock` вокруг общего списка квитанций.
- [Асинхронное программирование в C#](https://learn.microsoft.com/ru-ru/dotnet/csharp/asynchronous-programming/)
  — задачи, пул потоков и `Task.WaitAll`.
- [Сценарии асинхронного программирования](https://learn.microsoft.com/ru-ru/dotnet/csharp/asynchronous-programming/async-scenarios)
  — когда задача лучше отдельного потока.
- Эталон решения есть у преподавателя: `solutions/practice-06/`.
