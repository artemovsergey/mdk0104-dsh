---
id: "3-p7"
kind: practice
number: 12
title: "Синхронизация потоков (lock, Monitor, Mutex)"
hours: 2
prerequisites: ["3-p6"]
outcomes: ["ПК 1.3", "ОК 1"]
sources: [dotnet-synchronization-primitives, dotnet-thread, csharp-async]
file: "course/chapter-03/practice-07.md"
planned: false
---

# Практическая работа 7. Синхронизация потоков (lock, Monitor, Mutex)

**Тема:** гонка данных, замок на отдельном объекте, `Interlocked`, `Monitor`,
`Mutex`.
**Аудитория:** группа ИБ-243, 3 курс, 5 семестр.
**Время:** 2 часа.
**Пререквизиты:** лекция 4 «Основы многопоточности и асинхронности», практика 6
«Создание и управление потоками».

## Цель работы

Собрать консольную программу кассы, где несколько потоков снимают деньги с
одного счёта; добиться, чтобы баланс никогда не уходил в минус, а журнал
операций совпадал с числом успешных списаний.

## Что должно получиться

Решение `Practice07.slnx` с проектами `src/Sync` и `tests/Sync.Tests`;
`dotnet test` зелёный; программа печатает остаток `0.00`, число операций и число
успешных списаний.

## Теоретическая часть

Из лекции 4 нужны три факта. Первый: `counter++` состоит из трёх шагов, поэтому
два потока теряют приращения. Второй: `lock` захватывает объект-замок и снимает
его при выходе из блока, поэтому проверка и изменение баланса должны быть в
одном блоке. Третий: `Interlocked.Increment` делает увеличение атомарным без
замка и подходит для одиночного счётчика.

## Пошаговая реализация

### Шаг 1. Создать решение и два проекта

**Зачем:** тесты должны запускаться одной командой вместе с программой, иначе
проверку инварианта придётся делать вручную.

**Выполните:**

```bash
dotnet new sln -n Practice07
dotnet new console -o src/Sync -f net10.0
dotnet new xunit -o tests/Sync.Tests -f net10.0
rm tests/Sync.Tests/UnitTest1.cs
dotnet add tests/Sync.Tests reference src/Sync
dotnet sln Practice07.slnx add src/Sync/Sync.csproj \
    tests/Sync.Tests/Sync.Tests.csproj
```

**Ожидаемый вывод:** команда `dotnet sln Practice07.slnx list` печатает два
проекта: `src/Sync/Sync.csproj` и `tests/Sync.Tests/Sync.Tests.csproj`.

**Проверка:** список содержит ровно два проекта, а каталоги `src/Sync` и
`tests/Sync.Tests` существуют.

**Скриншот:**

![Фактический прогон: список проектов решения](assets/screenshots/3-p7/step-03.png)

На снимке виден фактический вывод `dotnet sln list` для созданного решения.

**Если пошло не так:** `MSBUILD : error MSB1003` означает, что команда запущена
вне каталога с файлом решения.

### Шаг 2. Собрать проект до первого запуска

**Зачем:** отдельная сборка показывает ошибки компиляции раньше, чем запуск
успеет создать впечатление «программа работает».

**Выполните:**

```bash
dotnet build Practice07.slnx --nologo -v q
```

**Ожидаемый вывод:** сборка завершается без ошибок и предупреждений, код
возврата 0.

**Проверка:** в консоли нет строк с `error CS`, код возврата команды равен 0.

**Скриншот:**

![Фактический прогон: сборка решения без ошибок](assets/screenshots/3-p7/step-04.png)

На снимке видна фактическая сборка решения командой `dotnet build`.

**Если пошло не так:** `CS0246: The type or namespace name could not be found` обычно значит, что файл класса не попал в проект или пространство имён не
совпадает с `using`.

### Шаг 3. Защитить баланс замком

**Зачем:** проверка «хватает ли денег» и уменьшение баланса обязаны идти под
одним замком, иначе два потока успеют пройти проверку и увести счёт в минус.

**Выполните:** добавьте класс `Account` целиком и точку входа, которая
запускает шесть задач.

```csharp
// src/Sync/Account.cs
namespace CashDesk;

public class Account
{
    private readonly object _gate = new();
    private readonly List<string> _log = new();
    private decimal _balance;

    public Account(decimal balance) => _balance = balance;

    public decimal Balance
    {
        get
        {
            lock (_gate)
            {
                return _balance;
            }
        }
    }

    public int LogCount
    {
        get
        {
            lock (_gate)
            {
                return _log.Count;
            }
        }
    }

    public int SuccessCount
    {
        get
        {
            lock (_gate)
            {
                return _log.Count(item => item.Contains("списано"));
            }
        }
    }

    public bool TryWithdraw(string name, decimal amount)
    {
        lock (_gate)
        {
            if (amount <= 0 || _balance < amount)
            {
                _log.Add($"{name}: отказ");
                return false;
            }

            _balance -= amount;
            _log.Add($"{name}: списано {amount:0.00}");
            return true;
        }
    }
}
```

```csharp
// src/Sync/Program.cs
using CashDesk;

var account = new Account(1000m);
var tasks = new List<Task>();
for (int i = 0; i < 6; i++)
{
    string name = $"касса {i + 1}";
    tasks.Add(Task.Run(() => account.TryWithdraw(name, 200m)));
}

await Task.WhenAll(tasks);
Console.WriteLine($"остаток: {account.Balance:0.00}");
Console.WriteLine($"операций: {account.LogCount}");
Console.WriteLine($"списаний: {account.SuccessCount}");
```

```bash
dotnet run --project src/Sync
```

**Ожидаемый вывод:**

```text
остаток: 0.00
операций: 6
списаний: 5
```

**Проверка:** остаток равен нулю, списаний пять, операций шесть: шестая касса
получила отказ, потому что денег уже не хватило.

**Скриншот:**

![Фактический прогон: шесть касс и один счёт](assets/screenshots/3-p7/step-01.png)

На снимке виден фактический вывод программы: остаток, число операций и число
успешных списаний.

**Если пошло не так:** если остаток отрицательный, замок стоит только в одном из
двух методов или охватывает не всю пару «проверка плюс изменение».

### Шаг 4. Проверить инвариант под нагрузкой тестом

**Зачем:** один запуск ничего не доказывает: гонка проявляется не всегда.
Тест с двадцатью задачами повторяет сценарий много раз и падает, если инвариант
нарушен.

**Выполните:** добавьте тест `Concurrent_withdrawals_never_go_negative` и
запустите его отдельно.

```csharp
// tests/Sync.Tests/AccountTests.cs
using CashDesk;
using Xunit;

namespace Sync.Tests;

public class AccountTests
{
    [Fact]
    public void Concurrent_withdrawals_never_go_negative()
    {
        var account = new Account(1000m);
        var tasks = new List<Task>();
        for (int i = 0; i < 20; i++)
        {
            tasks.Add(Task.Run(() => account.TryWithdraw("касса", 200m)));
        }

        Task.WaitAll(tasks.ToArray());

        Assert.Equal(0m, account.Balance);
        Assert.Equal(5, account.SuccessCount);
        Assert.Equal(20, account.LogCount);
    }
}
```

```bash
dotnet test Practice07.slnx --nologo --filter FullyQualifiedName~Concurrent
```

**Ожидаемый вывод:** тест проходит, в строке итога `Failed: 0`; код возврата
команды равен 0 при успешном прогоне.

**Проверка:** тест проверяет три величины: баланс `0`, успешных списаний `5`,
всего операций `20`.

**Скриншот:**

![Фактический прогон: один тест инварианта](assets/screenshots/3-p7/step-02.png)

На снимке виден фактический прогон одного теста по фильтру имени.

**Если пошло не так:** если тест падает через раз, инвариант держится на
удачном порядке потоков, а не на замке. Уберите `lock` и прогоните тест
несколько раз: гонка проявляется не в каждом запуске — на быстрой машине
несколько прогонов подряд могут остаться зелёными, и это тоже признак того, что
проверка держится на удаче, а не на синхронизации.

### Шаг 5. Ввести атомарный счётчик и перевод между счетами

**Зачем:** `lock` нужен для связанных величин, а для одиночного счётчика хватает
`Interlocked`; перевод между двумя счетами показывает, почему порядок захвата
замков важен.

**Выполните:** добавьте класс `Counter` и метод перевода.

```csharp
// src/Sync/Counter.cs
namespace CashDesk;

public class Counter
{
    private int _value;

    public int Value => Volatile.Read(ref _value);

    public void Increment() => Interlocked.Increment(ref _value);
}
```

```csharp
// src/Sync/Account.cs — добавить в класс Account
public void TransferTo(Account other, string name, decimal amount)
{
    lock (_gate)
    {
        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount),
                "Сумма перевода должна быть положительной");
        }

        if (_balance < amount)
        {
            throw new InvalidOperationException("Недостаточно средств");
        }

        _balance -= amount;
        other.Deposit(name, amount);
    }
}

public void Deposit(string name, decimal amount)
{
    lock (_gate)
    {
        _balance += amount;
        _log.Add($"{name}: внесено {amount:0.00}");
    }
}
```

**Ожидаемый вывод:** четыре задачи по 25 000 увеличений дают ровно `100000`.
Проверьте счётчик отдельным тестом:

```bash
dotnet test Practice07.slnx --nologo --filter \
    FullyQualifiedName~Interlocked_counter
```

**Проверка:** значение счётчика равно произведению числа задач на число
увеличений; отклонение означает, что в коде осталось незащищённое `_value++`.

**Скриншот:** `assets/screenshots/3-p7/step-01.png` — прогон программы, где
счётчик и баланс работают вместе.

**Если пошло не так:** `Mutex` для двух потоков одного процесса избыточен и
медленнее `lock`; если вы взяли `Mutex`, объясните на защите, зачем нужен
межпроцессный случай.

### Шаг 6. Прогнать все тесты решения

**Зачем:** отдельные тесты проходят и при частично неверной реализации;
полный прогон проверяет и отказы, и перевод, и границы.

**Выполните:** допишите в `tests/Sync.Tests/AccountTests.cs` ещё шесть проверок
и прогоните всё решение.

```csharp
[Fact]
public void Five_withdrawals_empty_the_balance()
{
    var account = new Account(1000m);
    for (int i = 0; i < 5; i++)
    {
        Assert.True(account.TryWithdraw($"касса {i}", 200m));
    }

    Assert.Equal(0m, account.Balance);
}

[Fact]
public void Interlocked_counter_counts_all_increments()
{
    var counter = new Counter();
    var tasks = new List<Task>();
    for (int i = 0; i < 4; i++)
    {
        tasks.Add(Task.Run(() =>
        {
            for (int step = 0; step < 25_000; step++)
            {
                counter.Increment();
            }
        }));
    }

    Task.WaitAll(tasks.ToArray());

    Assert.Equal(100_000, counter.Value);
}

[Fact]
public void Transfer_moves_money_between_accounts()
{
    var from = new Account(500m);
    var to = new Account(0m);

    from.TransferTo(to, "перевод", 150m);

    Assert.Equal(350m, from.Balance);
    Assert.Equal(150m, to.Balance);
}
```

**Чем заменить `lock`.** `lock` — это сокращение для `Monitor`: компилятор
разворачивает его в пару `Monitor.Enter(_gate)` и `Monitor.Exit(_gate)` в
`try`/`finally`. Запись через `Monitor` нужна, когда замок берут не на весь блок,
а на часть работы или с тайм-аутом:

```csharp
bool taken = false;
try
{
    Monitor.TryEnter(_gate, TimeSpan.FromMilliseconds(200), ref taken);
    if (!taken)
    {
        _log.Add("замок занят, операция отложена");
        return false;
    }

    return TryWithdrawCore(name, amount);
}
finally
{
    if (taken)
    {
        Monitor.Exit(_gate);
    }
}
```

`Mutex` нужен по другому поводу: он работает между процессами, а не только между
потоками. Внутри одной программы он избыточен и медленнее `lock` в разы.
Используйте его, когда два экземпляра программы делят один файл или устройство:

```csharp
using var mutex = new Mutex(false, "cash-desk-file");
mutex.WaitOne();
try
{
    File.AppendAllText("ledger.txt", "операция" + Environment.NewLine);
}
finally
{
    mutex.ReleaseMutex();
}
```

Ниже — ещё шесть проверок (две последние из них `Theory` с двумя случаями).
Вместе с тестом шага 4 их получается десять:

```csharp
[Fact]
public void Withdrawal_above_balance_is_refused()
{
    var account = new Account(100m);

    Assert.False(account.TryWithdraw("касса", 200m));
    Assert.Equal(100m, account.Balance);
}

[Fact]
public void Transfer_above_balance_throws()
{
    var from = new Account(100m);
    var to = new Account(0m);

    Assert.Throws<InvalidOperationException>(
        () => from.TransferTo(to, "перевод", 500m));
}

[Theory]
[InlineData(0)]
[InlineData(-100)]
public void Non_positive_transfer_is_rejected(decimal amount)
{
    var from = new Account(500m);
    var to = new Account(0m);

    Assert.Throws<ArgumentOutOfRangeException>(
        () => from.TransferTo(to, "перевод", amount));
    Assert.Equal(500m, from.Balance);
}

[Theory]
[InlineData(0)]
[InlineData(-50)]
public void Non_positive_amount_is_refused(decimal amount)
{
    var account = new Account(100m);

    Assert.False(account.TryWithdraw("касса", amount));
    Assert.Equal(100m, account.Balance);
}
```

Каждая строка `InlineData` считается отдельным тестом: в двух последних
`Theory` их по две, поэтому итог — десять.

```bash
dotnet test Practice07.slnx --nologo -v q
```

**Ожидаемый вывод:**

```text
Passed!  - Failed:     0, Passed:    10, Skipped:     0, Total:    10,
Duration: 74 ms - Sync.Tests.dll (net10.0)
```

В консоли итог печатается одной строкой; здесь она перенесена для читаемости.

**Проверка:** десять пройденных тестов, ноль упавших, код возврата 0.

**Скриншот:** `assets/screenshots/3-p7/step-04.png` — фактический прогон сборки
перед тестами.

**Если пошло не так:** если число тестов меньше ожидаемого, часть файлов тестов
не попала в проект; проверьте `ls tests/Sync.Tests`.

## Варианты заданий

Вариант задаёт предметную область кассы и суммы; контракт один: баланс никогда
не отрицательный, число успешных операций совпадает с суммой списаний.

| № | Предметная область и данные | Ожидаемый результат для данных варианта |
|---|---|---|
| 1 | Столовая: баланс 800, пять списаний по 160 | `0.00`, списаний 5 |
| 2 | Билетная касса: баланс 1500, шесть по 300 | `0.00`, списаний 5 |
| 3 | Прокат: баланс 600, четыре по 150 | `0.00`, списаний 4 |
| 4 | Кофейня: баланс 450, пять по 100 | `50.00`, списаний 4 |
| 5 | Автомойка: баланс 1200, семь по 200 | `0.00`, списаний 6 |
| 6 | Аптека: баланс 900, четыре по 300 | `0.00`, списаний 3 |
| 7 | Такси: баланс 750, пять по 250 | `0.00`, списаний 3 |
| 8 | Фитнес: баланс 5000, десять по 500 | `0.00`, списаний 10 |
| 9 | Библиотека: баланс 300, четыре по 100 | `0.00`, списаний 3 |
| 10 | Химчистка: баланс 640, пять по 160 | `0.00`, списаний 4 |
| 11 | Интернет-магазин: баланс 1000, пять по 200 | `0.00`, списаний 5 |
| 12 | Школа: баланс 250, три по 100 | `50.00`, списаний 2 |
| 13 | Банкомат: баланс 2000, восемь по 250 | `0.00`, списаний 8 |
| 14 | Кинотеатр: баланс 850, четыре по 250 | `100.00`, списаний 3 |
| 15 | Автосервис: баланс 3000, девять по 400 | `200.00`, списаний 7 |

Приёмочный критерий варианта: после всех операций баланс совпадает со столбцом
(остаток меньше суммы списания остаётся на счёте), число успешных списаний
совпадает со столбцом, программа завершается без исключений.

## Критерии оценки

| Критерий | Баллы |
|---|---|
| Решение собирается, программа запускается | 15 |
| Баланс защищён замком в паре «проверка плюс изменение» | 25 |
| Отказ при нехватке средств и при неположительной сумме | 20 |
| Счётчик увеличен атомарно, без потери приращений | 20 |
| Тесты покрывают инвариант и границы, `dotnet test` зелёный | 20 |

## Контрольные вопросы

1. Почему проверка баланса и его уменьшение должны быть в одном `lock`?
2. Чем `Interlocked.Increment` отличается от `lock` для одиночного счётчика?
3. Почему замок делают `private object`, а не строкой?
4. Чем опасен перевод между двумя счетами при захвате замков в разном порядке?
5. Почему `Mutex` для двух потоков одного процесса избыточен?

## Требования к репозиторию

- Решение `Practice07.slnx` с проектами `src/Sync` и `tests/Sync.Tests`.
- README с командой запуска и номером варианта.
- Коммит с осмысленным сообщением и pull request в свою ветку.

## Материалы

- [Обзор примитивов синхронизации](https://learn.microsoft.com/ru-ru/dotnet/standard/threading/overview-of-synchronization-primitives)
- [Класс Thread](https://learn.microsoft.com/ru-ru/dotnet/api/system.threading.thread)
- [Асинхронное программирование в C#](https://learn.microsoft.com/ru-ru/dotnet/csharp/asynchronous-programming/)
- Эталон решения есть у преподавателя: `solutions/practice-07/`.
