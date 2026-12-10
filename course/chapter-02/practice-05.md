---
id: "2-p5"
kind: practice
number: 9
title: "Создание интерфейсов и абстрактных классов"
hours: 2
prerequisites: ["2-p4"]
outcomes: ["ПК 1.2", "ОК 5"]
sources: [csharp-interfaces, csharp-object-oriented, csharp-inheritance,
  csharp-properties]
file: "course/chapter-02/practice-05.md"
planned: false
---

# Практическая работа 5. Создание интерфейсов и абстрактных классов

**Тема:** контракт `IPriceable`, абстрактный класс `Payment` с общим кодом,
четыре реализации с разными комиссиями, полиморфный список, явная реализация
интерфейса в классе вне иерархии и граница между интерфейсом и абстрактным
классом на примере учёта платежей.
**Аудитория:** группа ИБ-243, 3 курс, 5 семестр.
**Время:** 2 часа.
**Пререквизиты:** лекция 3 «Объектно-ориентированное программирование» —
разделы 5 и 6: интерфейс, абстрактный класс, `abstract`, полиморфизм; практика
4 — `base`, `virtual`, `override`, `sealed` и разбор строки методом
`TryCreate`.

## Цель работы

Написать консольную программу учёта платежей. В журнал попадают записи разных
видов: наличные, карта, онлайн-платёж, перевод и задолженность. Программа
считает сумму и комиссию по каждой записи, не зная заранее, какой класс за
записью стоит. Один контракт `IPriceable` объединяет всё, что умеет называть
цену, а абстрактный класс `Payment` хранит общее состояние и держит код,
который иначе пришлось бы копировать в каждый вид платежа.

## Что должно получиться

К концу занятия в вашем репозитории лежит решение `Practice05.slnx` с
проектами `src/Payments` и `tests/Payments.Tests`; `dotnet test` заканчивается
строкой `Passed!`, а на строки своего варианта программа печатает принятые
записи, число отклонённых строк, сумму записей, сумму комиссий и итог к оплате.

## Теоретическая часть

Оба механизма из лекции 3 отвечают на один вопрос: что общего у классов,
которые нужно обрабатывать одинаково. Ответы у них разные уже в объявлении:
`interface` перечисляет подписи, `abstract class` вместе с подписями приносит
готовый код. Абстрактный класс `Payment` — это состояние и
код: конструктор проверяет назначение и сумму, метод `Amount()` отдаёт сумму,
`Total()` складывает её с комиссией, `Report()` печатает строку отчёта.
Наследник добавляет только отличие — метод `Fee()` с формулой комиссии.

Интерфейс `IPriceable` описывает одно обещание: у записи есть название `Title`
и сумма `Amount()`. Ни полей, ни конструктора, ни готового `Total()` он не
даёт — реализация пишет всё сама. Зато реализовать его может класс, который ни
с `Payment`, ни с другими реализациями не связан: в шагах это `Debt`
(задолженность), и он попадает в тот же список, что и платежи.

| Вопрос | Интерфейс `IPriceable` | Абстрактный класс `Payment` |
|---|---|---|
| Что можно объявить | только подписи: свойство и метод | поля, проверки, конструктор, готовые методы |
| Сколько у класса | сколько нужно | ровно один базовый класс |
| Откуда общий код | ниоткуда, каждая реализация пишет сама | из базового класса: `Amount`, `Total`, `Report` |
| Что обязан написать класс | `Title` и `Amount()` | `Fee()` |

Отсюда правило выбора: нужен общий код и общее состояние — абстрактный класс;
нужно, чтобы несвязанные классы одинаково отвечали на один вопрос, —
интерфейс. В практике оба работают вместе: `Payment` реализует `IPriceable`,
поэтому любой платёж одновременно и контракт, и наследник, а `Debt` берёт
только контракт и повторяет проверку суммы своими руками.

Явная реализация интерфейса нужна там, где имя члена контракта занято в самом
классе. Интерфейс требует метод `Amount()`, а у `Debt` сумма лежит в свойстве
`Amount`; объявить в одном классе и свойство, и метод с одним именем нельзя,
компилятор отвечает `CS0102: The type 'Debt' already contains a definition for
'Amount'`. Запись `decimal IPriceable.Amount() => Amount;` привязывает метод к
интерфейсу, а не к классу. Через переменную типа `Debt` такого метода нет:
вызов `debt.Amount()` даёт `CS1955: Non-invocable member 'Debt.Amount' cannot
be used like a method`. Через переменную типа `IPriceable` метод виден и
вызывается.

## Пошаговая реализация

### Шаг 1. Создать решение и консольный проект

**Зачем:** решение связывает консольную программу учёта платежей и проект
тестов, чтобы одна команда проверяла оба; каталог `src/Payments` даёт
пространство имён `Payments` для контракта, базового класса и наследников.

**Выполните:**

```bash
dotnet new sln -n Practice05
dotnet new console -o src/Payments -f net10.0 --no-restore
dotnet sln Practice05.slnx add src/Payments/Payments.csproj
dotnet sln Practice05.slnx list
```

Ключ `--no-restore` откладывает восстановление пакетов до первой сборки,
поэтому сообщения остаются короткими.

**Ожидаемый вывод:**

```text
The template "Solution File" was created successfully.

The template "Console App" was created successfully.

Project `src/Payments/Payments.csproj` added to the solution.
Project(s)
----------
src/Payments/Payments.csproj
```

**Проверка:** команда `dotnet sln Practice05.slnx list` печатает заголовок
`Project(s)` и одну строку `src/Payments/Payments.csproj`; рядом с решением
лежит файл `Practice05.slnx`, а не `Practice05.sln`.

**Скриншот:**

![Фактический прогон: создание решения и консольного проекта](assets/screenshots/2-p5/step-01.png)

На снимке фактический вывод четырёх команд: шаблон решения, шаблон консольного
приложения, строка о добавлении проекта и список проектов решения.

**Если пошло не так:** `MSBUILD : error MSB1003` означает, что команда запущена
в каталоге без файла решения; `NETSDK1045` — что установленный SDK старше
платформы `net10.0`.

### Шаг 2. Объявить контракт IPriceable и абстрактный Payment с общим кодом

**Зачем:** сумма и назначение есть у каждой записи журнала, и проверять их в
каждом классе заново незачем. Контракт фиксирует, что запись умеет называть
цену, а абстрактный класс прячет за собой хранение суммы, проверку входа и
готовый отчёт, оставляя наследнику одну обязанность — формулу комиссии.

**Выполните:** создайте файл `src/Payments/IPriceable.cs` с контрактом.

```csharp
namespace Payments;

public interface IPriceable
{
    string Title { get; }

    decimal Amount();
}
```

**Выполните:** создайте файл `src/Payments/Payment.cs` с абстрактным классом.

```csharp
namespace Payments;

public abstract class Payment : IPriceable
{
    private readonly decimal _amount;

    protected Payment(string title, decimal amount)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException(
                "назначение платежа не может быть пустым", nameof(title));
        }

        if (amount <= 0m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(amount), amount, "сумма должна быть больше нуля");
        }

        Title = title.Trim();
        _amount = amount;
    }

    public string Title { get; }

    public virtual string Kind => "платёж";

    public decimal Amount() => _amount;

    public abstract decimal Fee();

    public decimal Total() => Amount() + Fee();

    public virtual string Report()
    {
        return $"{Kind} «{Title}»: {Total():0.00}"
            + $" (сумма {Amount():0.00}, комиссия {Fee():0.00})";
    }

    public override string ToString() => Report();
}
```

Метод `Amount()` реализует член интерфейса неявно: класс объявляет его
публичным, и компилятор сам связывает два объявления. Метод `Fee()` остаётся
без тела, поэтому наследник обязан его написать, а класс с таким методом
нельзя создать через `new`.

**Выполните:** создайте файл `src/Payments/CashPayment.cs` с первой реализацией
и замените `src/Payments/Program.cs`.

```csharp
namespace Payments;

public sealed class CashPayment : Payment
{
    public CashPayment(string title, decimal amount)
        : base(title, amount)
    {
    }

    public override string Kind => "наличные";

    public override decimal Fee() => 0m;
}
```

```csharp
using Payments;

var cash = new CashPayment("Оплата обучения", 12000m);
Console.WriteLine(cash.Report());
Console.WriteLine($"к оплате: {cash.Total():0.00}");
```

```bash
dotnet run --project src/Payments
```

**Ожидаемый вывод:**

```text
наличные «Оплата обучения»: 12000.00 (сумма 12000.00, комиссия 0.00)
к оплате: 12000.00
```

**Проверка:** комиссия наличного платежа равна нулю, а вторая строка повторяет
сумму первой: `Total()` сложил её с нулевой комиссией. Напишите в
`Program.cs` строку `new Payment("Оплата обучения", 12000m)` и соберите
проект: компилятор отвечает `CS0144: Cannot create an instance of the abstract
type or interface 'Payment'`, то есть абстрактный класс напрямую не создаётся.

**Скриншот:**

![Фактический прогон: отчёт по наличному платежу](assets/screenshots/2-p5/step-02.png)

На снимке фактический запуск после шага 2: одна строка отчёта с видом записи,
назначением, суммой и нулевой комиссией, затем итог к оплате.

**Если пошло не так:** `CS0534` про нереализованный `Fee()` означает, что в
наследнике нет `override` для абстрактного метода базы; `CS0535` — что класс
не реализовал член интерфейса; `CS7036` — что конструктор вызван не с двумя
аргументами.

### Шаг 3. Добавить платежи картой и онлайн с разными комиссиями

**Зачем:** комиссия — то, чем виды платежа отличаются, и живёт она в одном
методе наследника. Онлайн-платёж отличается от карты одной надбавкой, поэтому
считают его через `base.Fee()`, а не копией процента эквайринга: правка ставки
останется в одном месте.

**Выполните:** создайте файл `src/Payments/CardPayment.cs`.

```csharp
namespace Payments;

public class CardPayment : Payment
{
    public const decimal AcquiringRate = 0.015m;

    public CardPayment(string title, decimal amount)
        : base(title, amount)
    {
    }

    public override string Kind => "картой";

    public override decimal Fee()
    {
        return Math.Round(Amount() * AcquiringRate, 2,
            MidpointRounding.AwayFromZero);
    }
}
```

**Выполните:** создайте файл `src/Payments/OnlinePayment.cs` с наследником
карточного платежа.

```csharp
namespace Payments;

public sealed class OnlinePayment : CardPayment
{
    public const decimal ServiceFee = 20m;

    public OnlinePayment(string title, decimal amount)
        : base(title, amount)
    {
    }

    public override string Kind => "онлайн";

    public override decimal Fee() => base.Fee() + ServiceFee;
}
```

**Выполните:** замените `src/Payments/Program.cs` на три платежа.

```csharp
using Payments;

var cash = new CashPayment("Оплата обучения", 12000m);
var card = new CardPayment("Учебники", 2450m);
var online = new OnlinePayment("Доступ к курсу", 3990m);

Console.WriteLine(cash.Report());
Console.WriteLine(card.Report());
Console.WriteLine(online.Report());
```

```bash
dotnet run --project src/Payments
```

**Ожидаемый вывод:**

```text
наличные «Оплата обучения»: 12000.00 (сумма 12000.00, комиссия 0.00)
картой «Учебники»: 2486.75 (сумма 2450.00, комиссия 36.75)
онлайн «Доступ к курсу»: 4069.85 (сумма 3990.00, комиссия 79.85)
```

**Проверка:** посчитайте комиссию на бумаге: 2450 умножить на 0.015 даёт
36.75, а 3990 на 0.015 даёт 59.85, к чему онлайн-платёж добавляет 20 рублей
сбора. Три строки сошлись с расчётом, значит `Fee()` вызывается по
фактическому типу объекта, а `base.Fee()` не потерялся.

**Скриншот:**

![Фактический прогон: три платежа с разной комиссией](assets/screenshots/2-p5/step-03.png)

На снимке фактический прогон трёх платежей: у наличного комиссии нет, у
карточного она равна проценту эквайринга, у онлайн-платежа к нему добавлен
сервисный сбор.

**Если пошло не так:** если онлайн-платёж стоит столько же, сколько карточный,
в `OnlinePayment` потерян вызов `base.Fee()`; `CS0509` про `sealed` означает,
что слово попало в объявление `CardPayment`, а не `OnlinePayment`; нулевая
комиссия у карты говорит, что `Fee()` в наследнике не переопределён.

### Шаг 4. Сложить платежи в полиморфный список и посчитать итог

**Зачем:** журнал за день — это несколько платежей сразу, и отчёт не должен
превращаться в цепочку `if` по типу. Список `List<Payment>` и один цикл
вызывают `Report()`, а работают по фактическому типу: строку отчёта и комиссию
каждый вид задаёт сам.

**Выполните:** создайте файл `src/Payments/TransferPayment.cs` с четвёртым
видом платежа. Комиссия перевода — процент от суммы, но не меньше тридцати
рублей, поэтому в формуле стоит `Math.Max`.

```csharp
namespace Payments;

public sealed class TransferPayment : Payment
{
    public const decimal TransferRate = 0.01m;
    public const decimal MinimumFee = 30m;

    public TransferPayment(string title, decimal amount)
        : base(title, amount)
    {
    }

    public override string Kind => "переводом";

    public override decimal Fee()
    {
        decimal percent = Math.Round(Amount() * TransferRate, 2,
            MidpointRounding.AwayFromZero);
        return Math.Max(MinimumFee, percent);
    }
}
```

**Выполните:** замените `src/Payments/Program.cs` на список четырёх платежей.

```csharp
using Payments;

var payments = new List<Payment>
{
    new CashPayment("Оплата обучения", 12000m),
    new CardPayment("Учебники", 2450m),
    new OnlinePayment("Доступ к курсу", 3990m),
    new TransferPayment("Оплата общежития", 1500m),
};

foreach (Payment payment in payments)
{
    Console.WriteLine(payment.Report());
}

Console.WriteLine($"без комиссии: {payments.Sum(p => p.Amount()):0.00}");
Console.WriteLine($"к оплате: {payments.Sum(p => p.Total()):0.00}");

foreach (Payment payment in payments)
{
    if (payment is OnlinePayment online)
    {
        Console.WriteLine($"онлайн «{online.Title}»: сервисный сбор 20.00");
    }
}
```

```bash
dotnet run --project src/Payments
```

**Ожидаемый вывод:**

```text
наличные «Оплата обучения»: 12000.00 (сумма 12000.00, комиссия 0.00)
картой «Учебники»: 2486.75 (сумма 2450.00, комиссия 36.75)
онлайн «Доступ к курсу»: 4069.85 (сумма 3990.00, комиссия 79.85)
переводом «Оплата общежития»: 1530.00 (сумма 1500.00, комиссия 30.00)
без комиссии: 19940.00
к оплате: 20086.60
онлайн «Доступ к курсу»: сервисный сбор 20.00
```

**Проверка:** сложите суммы столбиком — 12000, 2450, 3990 и 1500 дают 19940,
а комиссии 36.75, 79.85 и 30 дают 146.60; итог 20086.60 совпадает со строкой
консоли. Строка о сервисном сборе появилась один раз, потому что условие
`payment is OnlinePayment online` истинно только на онлайн-платеже.

**Скриншот:**

![Фактический прогон: четыре платежа и итог по списку](assets/screenshots/2-p5/step-04.png)

На снимке фактический прогон по списку: четыре строки отчёта, сумма без
комиссии, итог к оплате и проверка типа через `is`.

**Если пошло не так:** `CS0246` про тип `TransferPayment` означает, что файл
ещё не создан; если каждая строка начинается со слова `платёж`, в наследниках
у свойства `Kind` потерян `override`; если строка о сборе отсутствует, условие
`is` называет другой тип или стоит вне цикла.

### Шаг 5. Реализовать контракт явно в классе вне иерархии

**Зачем:** задолженность тоже называет цену, но ни платёжной комиссии, ни вида
у неё нет, поэтому наследовать `Payment` ей незачем. Класс `Debt` берёт только
контракт `IPriceable` и благодаря этому попадает в один список с платежами;
именно здесь интерфейс показывает то, чего абстрактный класс дать не может.

**Выполните:** создайте файл `src/Payments/Debt.cs`. Сумма хранится в
свойстве `Amount`, а член интерфейса реализован явно, поэтому класс обходится
без второго члена с тем же именем.

```csharp
namespace Payments;

public sealed class Debt : IPriceable
{
    public Debt(string title, decimal amount)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException(
                "назначение долга не может быть пустым", nameof(title));
        }

        if (amount <= 0m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(amount), amount, "сумма долга должна быть больше нуля");
        }

        Title = title.Trim();
        Amount = amount;
    }

    public string Title { get; }

    public decimal Amount { get; }

    decimal IPriceable.Amount() => Amount;
}
```

Проверка суммы у `Debt` повторена, потому что интерфейс не даёт ни
конструктора, ни общего кода: это и есть цена независимости от `Payment`.

**Выполните:** замените `src/Payments/Program.cs` на общий список записей.

```csharp
using Payments;

var ledger = new List<IPriceable>
{
    new CashPayment("Оплата обучения", 12000m),
    new CardPayment("Учебники", 2450m),
    new OnlinePayment("Доступ к курсу", 3990m),
    new TransferPayment("Оплата общежития", 1500m),
    new Debt("Задолженность по общежитию", 3200m),
};

foreach (IPriceable item in ledger)
{
    string line = $"{item.Title}: {item.Amount():0.00}";
    if (item is Payment payment)
    {
        line += $" + комиссия {payment.Fee():0.00}";
    }

    Console.WriteLine(line);
}

Console.WriteLine($"записей: {ledger.Count}");
Console.WriteLine($"сумма записей: {ledger.Sum(i => i.Amount()):0.00}");
```

```bash
dotnet run --project src/Payments
```

**Ожидаемый вывод:**

```text
Оплата обучения: 12000.00 + комиссия 0.00
Учебники: 2450.00 + комиссия 36.75
Доступ к курсу: 3990.00 + комиссия 79.85
Оплата общежития: 1500.00 + комиссия 30.00
Задолженность по общежитию: 3200.00
записей: 5
сумма записей: 23140.00
```

**Проверка:** у задолженности нет пометки о комиссии, потому что `Debt` не
наследник `Payment`; сумма 23140 равна 19940 плюс 3200. Убедитесь, что метод
виден только через контракт: допишите в конец `Program.cs` две строки —
`var debt = new Debt("Иванов", 3200m);` и `Console.WriteLine(debt.Amount());`.
Сборка падает с `CS1955: Non-invocable member 'Debt.Amount' cannot be used like
a method`, а вызов `((IPriceable)debt).Amount()` работает.

**Скриншот:**

![Фактический прогон: платёж и долг в одном списке](assets/screenshots/2-p5/step-05.png)

На снимке фактический прогон общего списка: четыре платежа с комиссией,
задолженность без комиссии, число записей и их сумма.

**Если пошло не так:** `CS0535` про член `IPriceable.Amount()` означает, что
метод интерфейса не объявлен вовсе; `CS0102` — что рядом со свойством `Amount`
в `Debt` появился метод с тем же именем; если долг попал в список с комиссией,
в условии `is Payment` стоит другой тип.

### Шаг 6. Разобрать строки журнала и напечатать сводку

**Зачем:** записи приходят строками из файла или из консоли, и выбор класса по
виду записи должен жить в одном месте. Метод `TryCreate` возвращает контракт
`IPriceable`, поэтому вызывающему коду не важно, платёж перед ним или долг, а
неверную строку он отдаёт вместе с причиной отказа.

**Выполните:** создайте файл `src/Payments/Ledger.cs`.

```csharp
using System.Globalization;

namespace Payments;

public static class Ledger
{
    public static IPriceable? TryCreate(string? line, out string error)
    {
        error = string.Empty;
        if (string.IsNullOrWhiteSpace(line))
        {
            error = "пустая строка";
            return null;
        }

        string[] parts = line.Split(';');
        if (parts.Length != 3)
        {
            error = "нужно ровно три поля через точку с запятой";
            return null;
        }

        string kind = parts[0].Trim().ToLowerInvariant();
        string title = parts[1].Trim();
        string sumText = parts[2].Trim();

        decimal sum = 0m;
        bool parsed = decimal.TryParse(sumText.Replace(',', '.'),
            NumberStyles.Number, CultureInfo.InvariantCulture, out sum);
        if (!parsed)
        {
            error = $"сумма не разобрана: «{sumText}»";
            return null;
        }

        try
        {
            return kind switch
            {
                "наличные" => new CashPayment(title, sum),
                "карта" => new CardPayment(title, sum),
                "онлайн" => new OnlinePayment(title, sum),
                "перевод" => new TransferPayment(title, sum),
                "долг" => new Debt(title, sum),
                _ => throw new ArgumentException(
                    $"неизвестный вид записи: «{kind}»", nameof(kind)),
            };
        }
        catch (ArgumentException problem)
        {
            error = problem.Message.Split('\n')[0].Trim();
            return null;
        }
    }
}
```

Выражение `switch` выбирает класс по названию вида, ветвь `_` отвечает за
неизвестное слово. Проверки конструкторов не отброшены: их исключения ловит
`catch` вокруг выбора, поэтому наружу уходит только текст причины.

**Выполните:** замените `src/Payments/Program.cs` на чтение строк до пустой
строки.

```csharp
using Payments;

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.WriteLine("Записи в формате «вид;назначение;сумма», "
    + "пустая строка завершает ввод.");

var ledger = new List<IPriceable>();
int rejected = 0;

while (true)
{
    string? line = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(line))
    {
        break;
    }

    IPriceable? item = Ledger.TryCreate(line, out string error);
    if (item is null)
    {
        rejected++;
        Console.WriteLine($"отклонено: {line} — {error}");
        continue;
    }

    ledger.Add(item);
    Console.WriteLine($"принято: {item.Title}: {item.Amount():0.00}");
}

decimal sum = ledger.Sum(item => item.Amount());
decimal fees = ledger.OfType<Payment>().Sum(payment => payment.Fee());
Console.WriteLine($"записей: {ledger.Count}, отклонено: {rejected}");
Console.WriteLine($"сумма записей: {sum:0.00}");
Console.WriteLine($"комиссии: {fees:0.00}");
Console.WriteLine($"к оплате: {sum + fees:0.00}");
```

**Выполните:** запустите программу на семи строках, две из которых испорчены
по-разному.

```bash
printf '%s\n' \
    'наличные;Оплата обучения;12000' \
    'карта;Учебники;2450' \
    'онлайн;Доступ к курсу;3990' \
    'перевод;Оплата общежития;1500' \
    'долг;Задолженность по общежитию;3200' \
    'чек;Оплата кружка;700' \
    'карта;Учебники;2,4,5' \
    '' \
    | dotnet run --project src/Payments
```

**Ожидаемый вывод:**

```text
Записи в формате «вид;назначение;сумма», пустая строка завершает ввод.
принято: Оплата обучения: 12000.00
принято: Учебники: 2450.00
принято: Доступ к курсу: 3990.00
принято: Оплата общежития: 1500.00
принято: Задолженность по общежитию: 3200.00
отклонено: чек;Оплата кружка;700 — неизвестный вид записи:
«чек» (Parameter 'kind')
отклонено: карта;Учебники;2,4,5 — сумма не разобрана: «2,4,5»
записей: 5, отклонено: 2
сумма записей: 23140.00
комиссии: 146.60
к оплате: 23286.60
```

Длинная строка отказа в консоли печатается целиком; в блоке выше она
перенесена, чтобы уложиться в 80 знаков.

**Проверка:** приняты пять строк, у двух отказов разные причины: неизвестное
слово `чек` и текст `2,4,5` вместо числа. Код возврата команды равен нулю, слов
`Unhandled exception` в выводе нет, а сумма 23286.60 равна 23140 плюс комиссии
146.60.

**Скриншот:**

![Фактический прогон: две испорченные строки отклонены](assets/screenshots/2-p5/step-06.png)

На снимке фактический запуск журнала: пять записей приняты, строки с
неизвестным видом и с неверной суммой отклонены, в конце напечатана сводка.

**Если пошло не так:** если отрицательная сумма валит программу, `catch` вокруг
выбора класса не ловит `ArgumentException`; если отказ печатается в две строки,
в `error` попало всё сообщение исключения, а не первая строка после `Split`.
Строка `ledger.OfType<Debt>().Sum(item => item.Amount())` не собирается и даёт
`CS1955`: через переменную типа `Debt` метод интерфейса не виден, для долга
нужно свойство `Amount`.

### Шаг 7. Написать тесты и прогнать их

**Зачем:** тест фиксирует формулы комиссий и правила отказа, чтобы правка
ставки не превратила расчёт в догадку, а решения про `abstract`, интерфейс и
явную реализацию не поехали при следующей правке классов.

**Выполните:** создайте проект тестов, свяжите его с программой, добавьте в
решение и удалите шаблонный файл.

```bash
dotnet new xunit -o tests/Payments.Tests -f net10.0 --no-restore
dotnet add tests/Payments.Tests reference src/Payments
dotnet sln Practice05.slnx add tests/Payments.Tests/Payments.Tests.csproj
rm tests/Payments.Tests/UnitTest1.cs
```

**Ожидаемый вывод:**

```text
The template "xUnit Test Project" was created successfully.

Reference `..\..\src\Payments\Payments.csproj` added to the project.
Project `tests/Payments.Tests/Payments.Tests.csproj` added to the solution.
```

**Выполните:** создайте файл `tests/Payments.Tests/PaymentsTests.cs` с
проверками комиссий, контракта и разбора строки.

```csharp
using Payments;

namespace Payments.Tests;

public class PaymentsTests
{
    [Fact]
    public void Cash_has_no_fee()
    {
        var cash = new CashPayment("Оплата обучения", 12000m);

        Assert.Equal(0m, cash.Fee());
        Assert.Equal(12000m, cash.Total());
    }

    [Fact]
    public void Card_fee_is_acquiring_percent()
    {
        var card = new CardPayment("Учебники", 2450m);

        Assert.Equal(36.75m, card.Fee());
    }

    [Fact]
    public void Card_fee_rounds_to_kopecks()
    {
        var card = new CardPayment("Учебники", 1999.90m);

        Assert.Equal(30.00m, card.Fee());
    }

    [Fact]
    public void Online_fee_adds_service_fee_to_card_fee()
    {
        var online = new OnlinePayment("Доступ к курсу", 3990m);

        Assert.Equal(79.85m, online.Fee());
    }

    [Fact]
    public void Transfer_fee_uses_percent_above_minimum()
    {
        var transfer = new TransferPayment("Оплата общежития", 5000m);

        Assert.Equal(50.00m, transfer.Fee());
    }

    [Fact]
    public void Transfer_fee_keeps_minimum_for_small_sum()
    {
        var transfer = new TransferPayment("Оплата общежития", 1500m);

        Assert.Equal(30.00m, transfer.Fee());
    }

    [Fact]
    public void Total_is_amount_plus_fee()
    {
        var card = new CardPayment("Учебники", 2450m);

        Assert.Equal(2486.75m, card.Total());
    }

    [Fact]
    public void Report_uses_kind_of_actual_type()
    {
        var transfer = new TransferPayment("Оплата общежития", 1500m);

        Assert.Equal(
            "переводом «Оплата общежития»: 1530.00 "
            + "(сумма 1500.00, комиссия 30.00)",
            transfer.Report());
    }

    [Fact]
    public void List_of_payments_is_total_of_actual_types()
    {
        var payments = new List<Payment>
        {
            new CashPayment("Оплата обучения", 12000m),
            new CardPayment("Учебники", 2450m),
            new OnlinePayment("Доступ к курсу", 3990m),
            new TransferPayment("Оплата общежития", 1500m),
        };

        Assert.Equal(20086.60m, payments.Sum(payment => payment.Total()));
    }

    [Fact]
    public void Contract_is_visible_through_interface()
    {
        IPriceable item = new CardPayment("Учебники", 2450m);

        Assert.Equal("Учебники", item.Title);
        Assert.Equal(2450m, item.Amount());
        Assert.IsType<CardPayment>(item);
    }

    [Fact]
    public void Debt_is_priceable_without_inheriting_payment()
    {
        IPriceable item = new Debt("Задолженность по общежитию", 3200m);

        Assert.Equal(3200m, item.Amount());
        Assert.IsType<Debt>(item);
        Assert.False(item is Payment);
    }

    [Fact]
    public void Abstract_payment_rejects_empty_title()
    {
        Assert.Throws<ArgumentException>(
            () => new CashPayment("   ", 12000m));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-250)]
    public void Abstract_payment_rejects_bad_amount(decimal amount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new CardPayment("Учебники", amount));
    }

    [Fact]
    public void Debt_rejects_bad_amount()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new Debt("Задолженность по общежитию", 0m));
    }

    [Fact]
    public void TryCreate_builds_card_from_line()
    {
        IPriceable? item = Ledger.TryCreate(
            "карта;Учебники;2450", out string error);

        Assert.NotNull(item);
        Assert.Equal(string.Empty, error);
        Assert.IsType<CardPayment>(item);
        Assert.Equal(2450m, item!.Amount());
    }

    [Fact]
    public void TryCreate_builds_debt_from_line()
    {
        IPriceable? item = Ledger.TryCreate(
            "долг;Задолженность по общежитию;3200", out _);

        Assert.NotNull(item);
        Assert.IsType<Debt>(item);
    }

    [Fact]
    public void TryCreate_parses_comma_sum()
    {
        IPriceable? item = Ledger.TryCreate(
            "онлайн;Доступ к курсу;3990,50", out _);

        Assert.NotNull(item);
        Assert.Equal(3990.50m, item!.Amount());
    }

    [Theory]
    [InlineData("чек;Оплата кружка;700")]
    [InlineData("карта;Учебники;2,4,5")]
    [InlineData("карта;Учебники")]
    [InlineData("долг;;100")]
    [InlineData("наличные;Оплата обучения;-5")]
    public void TryCreate_reports_bad_line(string line)
    {
        IPriceable? item = Ledger.TryCreate(line, out string error);

        Assert.Null(item);
        Assert.NotEmpty(error);
    }
}
```

Шаблон `net10.0` подключает пространство `Xunit` глобально, поэтому `[Fact]`,
`[Theory]` и `Assert` видны без отдельной директивы.

```bash
dotnet test Practice05.slnx --nologo -v q
```

**Ожидаемый вывод:**

```text
Passed!  - Failed:     0, Passed:    23, Skipped:     0, Total:    23,
Duration: 163 ms - Payments.Tests.dll (net10.0)
```

В консоли итоговая строка печатается одной строкой; здесь она перенесена, чтобы
не выходить за 80 знаков. Число миллисекунд зависит от запуска.

**Проверка:** в строке `Passed!` стоит `Failed: 0` и `Passed: 23`, а код
возврата команды равен нулю. Двадцать три проверки складываются из восемнадцати
методов: у двух теорий два и пять случаев, шестнадцать одиночных методов
проверяют по одному правилу.

**Скриншот:**

![Фактический прогон: тесты эталона зелёные](assets/screenshots/2-p5/step-07.png)

На снимке фактический вывод `dotnet test` для решения практики: одна тестовая
сборка, двадцать три пройденные проверки, ноль упавших.

**Если пошло не так:** `CS0246` про тип `IPriceable` означает, что не выполнена
команда `dotnet add tests/Payments.Tests reference src/Payments`; проверка
`Assert.Equal(36.75m, card.Fee())` не собирается, если у литерала потерян
суффикс `m`; красный тест на явной реализации говорит, что `Debt` получил
публичный метод вместо реализации через интерфейс.

## Варианты заданий

Контракт во всех вариантах один: строки `вид;назначение;сумма`, где вид —
`наличные`, `карта`, `онлайн`, `перевод` или `долг`; сумма больше нуля; ставки
те же, что в шагах: 1.5 процента у карты, плюс 20 рублей у онлайна, 1 процент
у перевода, но не меньше 30 рублей, ноль у наличных и у долга. Меняются
предметная область и набор строк. Столбец «Ожидаемый результат» показывает три
числа из сводки: принятые записи, отклонённые строки и итог к оплате.

| № | Данные и предметная область | Ожидаемый результат для данных варианта |
|---|---|---|
| 1 | Стройматериалы на объект: `наличные;Оплата бетона;45000`, `карта;Оплата арматуры;18000`, `перевод;Оплата доставки;7000`, `чек;Оплата песка;3000` | записей 3, отклонено 1, к оплате 70340.00 |
| 2 | Оплата обучения: `наличные;Оплата семестра;62000`, `онлайн;Оплата общежития;8500`, `карта;Продление библиотеки;300` | записей 3, отклонено 0, к оплате 70952.00 |
| 3 | Медицинский центр: `карта;Приём терапевта;1800`, `онлайн;Анализы крови;3400`, `наличные;Справка для работы;500`, `карта;;1200` | записей 3, отклонено 1, к оплате 5798.00 |
| 4 | Детский сад: `наличные;Питание за март;3200`, `перевод;Охрана территории;2400`, `онлайн;Кружок рисования;1600`, `долг;Задолженность по питанию;1200` | записей 4, отклонено 0, к оплате 8474.00 |
| 5 | Автосервис: `карта;Ремонт тормозов;12500`, `наличные;Замена масла;3400`, `перевод;Шиномонтаж;1800`, `карта;Ремонт двигателя;сорок` | записей 3, отклонено 1, к оплате 17917.50 |
| 6 | Аренда квартиры: `наличные;Аренда за декабрь;35000`, `онлайн;Коммунальные услуги;5400`, `долг;Задолженность за ноябрь;3500`, `карта;Аренда за январь;35000` | записей 4, отклонено 0, к оплате 79526.00 |
| 7 | Библиотека: `наличные;Штраф за просрочку;150`, `карта;Читательский взнос;400`, `перевод;Копирование документов;1200`, `онлайн;Дистанционный доступ;900` | записей 4, отклонено 0, к оплате 2719.50 |
| 8 | Спортивная секция: `онлайн;Годовой абонемент;24000`, `наличные;Аренда инвентаря;1500`, `долг;Задолженность за секцию;2000`, `аренда;Разовое занятие;500` | записей 3, отклонено 1, к оплате 27880.00 |
| 9 | Химчистка: `карта;Чистка пуховика;2100`, `наличные;Чистка ковра;1300`, `перевод;Срочная чистка;4500`, `онлайн;Чистка костюма;1800` | записей 4, отклонено 0, к оплате 9823.50 |
| 10 | Столовая: `наличные;Обеды за неделю;2800`, `карта;Банкет;15600`, `онлайн;Доставка кофе;1350`, `карта;Обеды за день;99,9` | записей 4, отклонено 0, к оплате 20125.65 |
| 11 | Ремонт техники: `карта;Замена экрана;7400`, `наличные;Чистка ноутбука;1200`, `перевод;Установка программы;5600`, `онлайн;Диагностика;900`, `долг;Задолженность по ремонту;-1500` | записей 4, отклонено 1, к оплате 15300.50 |
| 12 | Связь и интернет: `онлайн;Домашний интернет;850`, `карта;Сотовая связь;600`, `наличные;Пополнение счёта;300`, `перевод;Оплата телевидения;1200` | записей 4, отклонено 0, к оплате 3021.75 |
| 13 | Детский лагерь: `перевод;Путёвка в лагерь;28000`, `онлайн;Экскурсия;2400`, `наличные;Сувениры;900`, `карта;Питание;4000` | записей 4, отклонено 0, к оплате 35696.00 |
| 14 | Пункт выдачи заказов: `наличные;Выкуп посылки;2300`, `карта;Выкуп посылки;4700`, `онлайн;Доставка курьером;600`, `долг;Задолженность за хранение;350`, `карта;Доставка до двери;8,5,0` | записей 4, отклонено 1, к оплате 8049.50 |
| 15 | Коммунальные платежи ТСЖ: `наличные;Взнос на капремонт;4500`, `карта;Взнос на содержание;6200`, `онлайн;Взнос на охрану;1100`, `перевод;Пени за просрочку;3800`, `долг;Задолженность за отопление;5600` | записей 5, отклонено 0, к оплате 21367.50 |

Приёмочный критерий варианта: программа, запущенная на строках своего
варианта, печатает те же числа, что в столбце «Ожидаемый результат», а команда
`dotnet test Practice05.slnx --nologo -v q` остаётся зелёной.

## Критерии оценки

| Критерий | Баллы |
|---|---|
| Решение собирается, `dotnet run` запускается | 10 |
| Контракт `IPriceable` объявлен интерфейсом и реализован двумя способами | 15 |
| Абстрактный класс `Payment` хранит общее состояние, проверяет его и требует `Fee()` | 20 |
| Четыре вида платежа считают комиссию по своим правилам, `OnlinePayment` надстраивает `base.Fee()` | 15 |
| Список `List<IPriceable>` смешивает платежи и долг, сводка считается без ветвления по типу | 15 |
| `Debt` реализует интерфейс явно, метод виден только через `IPriceable` | 10 |
| `Ledger.TryCreate` строит запись по виду строки и возвращает причину отказа | 10 |
| Тесты добавлены, `dotnet test` зелёный | 5 |

## Контрольные вопросы

1. Почему `Total()` и `Report()` объявлены в абстрактном классе, а в интерфейсе
   `IPriceable` их нет?
2. Что нужно добавить в `Debt`, чтобы обойтись без явной реализации
   интерфейса, и чем за это придётся заплатить?
3. Почему `Fee()` в `Payment` объявлен абстрактным, а `Kind` — виртуальным
   свойством с реализацией по умолчанию?
4. Что напечатает `Report()` для онлайн-платежа, если в `OnlinePayment`
   заменить `base.Fee() + ServiceFee` на `ServiceFee`?
5. Зачем `Ledger.TryCreate` возвращает `IPriceable`, а не `Payment`?

## Требования к репозиторию

- Проекты `src/Payments` и `tests/Payments.Tests` в решении `Practice05.slnx`.
- `dotnet build` и `dotnet test` проходят без ошибок.
- В `README.md` указаны номер варианта и команда запуска.
- Сообщения об отказах написаны по-русски: тот, кто вводит строки, понимает
  причину без чтения кода.

## Материалы

- [Интерфейсы в C#](https://learn.microsoft.com/ru-ru/dotnet/csharp/fundamentals/types/interfaces)
  — контракт, неявная и явная реализация члена интерфейса.
- [Объектно-ориентированное программирование в C#](https://learn.microsoft.com/ru-ru/dotnet/csharp/fundamentals/object-oriented/)
  — абстрактный класс и полиморфизм.
- [Наследование в C#](https://learn.microsoft.com/ru-ru/dotnet/csharp/fundamentals/object-oriented/inheritance)
  — `abstract` и `override` в производных классах.
- [Свойства в C#](https://learn.microsoft.com/ru-ru/dotnet/csharp/programming-guide/classes-and-structs/properties)
  — свойство только для чтения и проверка значения.
- Эталон: `solutions/practice-05/` — 23 проверки, `dotnet test` зелёный.
