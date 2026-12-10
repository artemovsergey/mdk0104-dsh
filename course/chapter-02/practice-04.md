---
id: "2-p4"
kind: practice
number: 8
title: "Реализация наследования и виртуальных методов"
hours: 2
prerequisites: ["2-l3"]
outcomes: ["ПК 1.2", "ПК 1.3"]
sources: [csharp-object-oriented, csharp-inheritance, csharp-properties,
  csharp-decimal]
file: "course/chapter-02/practice-04.md"
planned: false
---

# Практическая работа 4. Реализация наследования и виртуальных методов

**Тема:** базовый класс с общим состоянием, абстрактный метод расчёта
стоимости, `override` в наследниках, `base` в конструкторе и `sealed` на примере
расчёта стоимости перевозок.
**Аудитория:** группа ИБ-243, 3 курс, 5 семестр.
**Время:** 2 часа.
**Пререквизиты:** лекция 3 «Объектно-ориентированное программирование» —
разделы 4, 5 и 6: `base`, `virtual`, `override`, `sealed`, абстрактный класс,
полиморфизм; практика 3 — класс, свойства с проверкой значения, разбор строки
методом `TryCreate`.

## Цель работы

Написать консольную программу расчёта стоимости перевозок. Общее у всех рейсов
— маршрут и расстояние, разное — формула цены: у грузовика к километрам
добавляется тоннаж, у фургона часы аренды, у автобуса число пассажиров.
Базовый класс хранит общее и требует от наследников один метод, а вызывающий
код складывает рейсы в единый список и печатает отчёт без ветвления по типу.

## Что должно получиться

К концу занятия в вашем репозитории лежит решение `Practice04.slnx` с
проектами `src/Transport` и `tests/Transport.Tests`; `dotnet test`
заканчивается строкой `Passed!`, а на строки своего варианта программа печатает
стоимость каждого принятого рейса, число отклонённых строк и общую сумму
перевозок.

## Теоретическая часть

Из лекции 3 нужны четыре приёма. Первый — наследование: класс `Vehicle`
описывает маршрут и расстояние, класс `Truck` добавляет тоннаж и передаёт общие
значения в конструктор базы строкой `base(route, distanceKm)`. Второй —
`virtual` и `override`: метод, который наследник заменяет, помечен в базе
`virtual`, замена — `override`; компилятор связывает эту пару и не даёт
заменить метод, о котором база не договаривалась.

Третий приём — `abstract`. Метод, у которого нет разумной реализации по
умолчанию, объявляют без тела, а класс с таким методом нельзя создать через
`new`. Так база требует расчёт стоимости от каждого вида транспорта и не
позволяет забыть его написать. Четвёртый — `sealed`: класс, от которого
наследоваться не планируют, помечают этим словом, и запрет держит компилятор, а
не чья-то память.

Последний факт — полиморфизм — экономит ветвление. Переменная типа `Vehicle`
хранит объект любого наследника, а вызов `Cost()` уходит в реализацию
фактического типа. Цикл по `List<Vehicle>` вызывает одну строку кода, а
получает четыре разные цены.

## Пошаговая реализация

### Шаг 1. Создать решение и консольный проект

**Зачем:** решение связывает консольную программу и проект тестов, чтобы одна
команда проверяла оба; имя проекта `Transport` станет пространством имён для
классов рейсов и разбора строки.

**Выполните:**

```bash
dotnet new sln -n Practice04
dotnet new console -o src/Transport -f net10.0 --no-restore
dotnet sln Practice04.slnx add src/Transport/Transport.csproj
```

Ключ `--no-restore` откладывает восстановление пакетов до первой сборки, поэтому
вывод трёх команд остаётся коротким.

**Ожидаемый вывод:**

```text
The template "Solution File" was created successfully.
The template "Console App" was created successfully.
Project `src/Transport/Transport.csproj` added to the solution.
```

**Проверка:** команда `dotnet sln Practice04.slnx list` печатает заголовок
`Project(s)` и одну строку `src/Transport/Transport.csproj`; рядом с решением
лежит файл `Practice04.slnx`, а не `Practice04.sln`.

**Скриншот:**

![Фактический прогон: создание решения и консольного проекта](assets/screenshots/2-p4/step-01.png)

На снимке фактический вывод трёх команд: шаблон решения, шаблон консольного
приложения и строка о добавлении проекта в решение.

**Если пошло не так:** `MSBUILD : error MSB1003` означает, что команда запущена
в каталоге без файла решения; `NETSDK1045` — что установленный SDK старше
платформы `net10.0`.

### Шаг 2. Описать базовый класс и наследника с override

**Зачем:** маршрут и расстояние одинаковы для всех перевозок, и дублировать их в
каждом виде транспорта незачем. База хранит общее состояние и оставляет
наследнику один обязательный метод, а первый наследник показывает, как работает
`base` в конструкторе и `override` в методах.

**Выполните:** создайте файл `src/Transport/Vehicle.cs` с абстрактным базовым
классом.

```csharp
namespace Transport;

public abstract class Vehicle
{
    protected Vehicle(string route, decimal distanceKm)
    {
        if (string.IsNullOrWhiteSpace(route))
        {
            throw new ArgumentException(
                "маршрут не может быть пустым", nameof(route));
        }

        if (distanceKm <= 0m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(distanceKm), distanceKm,
                "расстояние должно быть больше нуля");
        }

        Route = route.Trim();
        DistanceKm = distanceKm;
    }

    public string Route { get; }

    public decimal DistanceKm { get; }

    public virtual string Kind => "транспорт";

    public abstract decimal Cost();

    public virtual string Report()
    {
        return $"{Kind} «{Route}», {DistanceKm:0.#} км: {Cost():0.00}";
    }
}
```

Конструктор базового класса проверяет общие значения один раз для всех
наследников. Метод `Cost()` объявлен без тела, поэтому каждый вид транспорта
обязан дать свою формулу. Отчёт `Report()` собран из двух обращений к
наследнику: свойство `Kind` и метод `Cost()`.

**Выполните:** создайте `src/Transport/Truck.cs` с первым наследником.

```csharp
namespace Transport;

public class Truck : Vehicle
{
    public const decimal RatePerKm = 55m;
    public const decimal RatePerTon = 80m;

    public Truck(string route, decimal distanceKm, decimal tons)
        : base(route, distanceKm)
    {
        if (tons <= 0m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(tons), tons, "груз должен быть больше нуля");
        }

        Tons = tons;
    }

    public decimal Tons { get; }

    public override string Kind => "грузовик";

    public override decimal Cost()
    {
        return DistanceKm * RatePerKm + Tons * RatePerTon;
    }
}
```

**Выполните:** замените `src/Transport/Program.cs` на вызов грузового рейса.

```csharp
using Transport;

var truck = new Truck("Москва — Тула", 320m, 2.5m);
Console.WriteLine(truck.Report());
```

```bash
dotnet run --project src/Transport
```

**Ожидаемый вывод:**

```text
грузовик «Москва — Тула», 320 км: 17800.00
```

**Проверка:** 320 километров по 55 рублей дают 17600, две с половиной тонны по
80 рублей добавляют 200, и сумма совпадает со строкой в консоли. Напишите в
`Program.cs` строку `new Vehicle("Москва — Тула", 320m)` и соберите проект:
компилятор отвечает `CS0144: Cannot create an instance of the abstract type or
interface 'Vehicle'`, то есть абстрактный класс напрямую не создаётся.

**Скриншот:**

![Фактический прогон: стоимость грузового рейса](assets/screenshots/2-p4/step-02.png)

На снимке фактический запуск после шага 2: одна строка отчёта с видом
транспорта, маршрутом, расстоянием и стоимостью.

**Если пошло не так:** `CS0534` про нереализованный `Cost()` означает, что в
наследнике нет `override` для абстрактного метода базы; `CS7036` — что
конструктор вызван не с тремя аргументами; `CS1729` — что в `base(...)` передан
неверный набор значений.

### Шаг 3. Добавить фургон и запретить наследование словом sealed

**Зачем:** второй наследник добавляет своё поле — часы аренды, — и проверка
значения живёт в его конструкторе. Срочная доставка отличается от обычного
фургона одной надбавкой, поэтому её считают через `base.Cost()`, а не копией
формулы; слово `sealed` фиксирует, что наследников у этого класса не будет.

**Выполните:** создайте файл `src/Transport/Van.cs`.

```csharp
namespace Transport;

public class Van : Vehicle
{
    public const decimal RatePerKm = 28m;
    public const decimal RatePerHour = 150m;

    public Van(string route, decimal distanceKm, int hours)
        : base(route, distanceKm)
    {
        if (hours <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(hours), hours, "часы аренды должны быть больше нуля");
        }

        Hours = hours;
    }

    public int Hours { get; }

    public override string Kind => "фургон";

    public override decimal Cost()
    {
        return DistanceKm * RatePerKm + Hours * RatePerHour;
    }
}
```

**Выполните:** создайте файл `src/Transport/ExpressVan.cs`. Вызов `base.Cost()`
в переопределении берёт расчёт родителя и добавляет к нему надбавку за
срочность, поэтому формула фургона остаётся в одном месте.

```csharp
namespace Transport;

public sealed class ExpressVan : Van
{
    public const decimal UrgentFee = 750m;

    public ExpressVan(string route, decimal distanceKm, int hours)
        : base(route, distanceKm, hours)
    {
    }

    public override string Kind => "срочный фургон";

    public override decimal Cost()
    {
        return base.Cost() + UrgentFee;
    }
}
```

**Выполните:** замените `Program.cs` на два рейса — обычный и срочный.

```csharp
using Transport;

var van = new Van("Склад — Магазин", 45m, 4);
Console.WriteLine(van.Report());

var express = new ExpressVan("Склад — Аэропорт", 45m, 4);
Console.WriteLine(express.Report());
```

```bash
dotnet run --project src/Transport
```

**Ожидаемый вывод:**

```text
фургон «Склад — Магазин», 45 км: 1860.00
срочный фургон «Склад — Аэропорт», 45 км: 2610.00
```

**Проверка:** обе строки считаются по одному расстоянию и одним часам, а
разница равна надбавке: 1860 плюс 750 даёт 2610. Добавьте в конец `Program.cs`
класс `class Cargo : ExpressVan` с конструктором без параметров, вызывающим
`base("М", 10m, 1)`, и соберите проект: компилятор отвечает
`CS0509: 'Cargo': cannot derive from sealed type 'ExpressVan'`.

**Скриншот:**

![Фактический прогон: обычный и срочный фургон](assets/screenshots/2-p4/step-03.png)

На снимке фактический прогон: две строки отчёта с разными названиями вида и
стоимостью, отличающейся на величину надбавки.

**Если пошло не так:** если срочный рейс стоит столько же, сколько обычный, в
`ExpressVan` осталась копия формулы фургона без надбавки; если проект не
собирается с `CS0509` там, где наследование должно работать, слово `sealed`
попало в объявление `Van`, а не `ExpressVan`.

### Шаг 4. Собрать рейсы в список базового типа

**Зачем:** отчёт по нескольким рейсам не должен превращаться в цепочку `if` по
типу. Список `List<Vehicle>` и один цикл вызывают `Report()`, а работают по
фактическому типу объекта: строка отчёта у каждого вида своя.

**Выполните:** создайте файл `src/Transport/Bus.cs` с третьим наследником.

```csharp
namespace Transport;

public class Bus : Vehicle
{
    public const decimal RatePerKm = 18m;
    public const decimal RatePerPassenger = 12m;

    public Bus(string route, decimal distanceKm, int passengers)
        : base(route, distanceKm)
    {
        if (passengers <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(passengers), passengers,
                "пассажиров должно быть больше нуля");
        }

        Passengers = passengers;
    }

    public int Passengers { get; }

    public override string Kind => "автобус";

    public override decimal Cost()
    {
        return DistanceKm * RatePerKm + Passengers * RatePerPassenger;
    }
}
```

**Выполните:** замените `Program.cs` на список из четырёх рейсов.

```csharp
using Transport;

var fleet = new List<Vehicle>
{
    new Truck("Москва — Тула", 185m, 4m),
    new Van("Склад — Магазин", 45m, 4),
    new ExpressVan("Склад — Аэропорт", 60m, 2),
    new Bus("Курск — Орёл", 150m, 40),
};

foreach (Vehicle vehicle in fleet)
{
    Console.WriteLine(vehicle.Report());
}

Console.WriteLine($"итого: {fleet.Sum(v => v.Cost()):0.00}");

foreach (Vehicle vehicle in fleet)
{
    if (vehicle is Truck truck)
    {
        Console.WriteLine($"грузовик везёт {truck.Tons:0.#} т");
    }
}
```

```bash
dotnet run --project src/Transport
```

**Ожидаемый вывод:**

```text
грузовик «Москва — Тула», 185 км: 10495.00
фургон «Склад — Магазин», 45 км: 1860.00
срочный фургон «Склад — Аэропорт», 60 км: 2730.00
автобус «Курск — Орёл», 150 км: 3180.00
итого: 18265.00
грузовик везёт 4 т
```

**Проверка:** сложите четыре строки стоимости столбиком — 10495, 1860, 2730 и
3180 — и сверьте результат со строкой «итого»: сумма сходится, хотя формула у
каждого вида своя. Строка «грузовик везёт 4 т» появляется ровно один раз,
потому что `is Truck truck` истинно только на объекте грузовика.

**Скриншот:**

![Фактический прогон: четыре рейса и общая сумма](assets/screenshots/2-p4/step-04.png)

На снимке фактический прогон по списку: четыре строки отчёта, общая сумма и
проверка типа через `is`.

**Если пошло не так:** `CS0246` про тип `Bus` означает, что файл `Bus.cs` ещё
не создан; если в каждой строке написано `транспорт`, в наследниках у свойства
`Kind` потерян `override` и вызов уходит в версию базы; если строки о грузе нет,
условие `vehicle is Truck truck` называет другой тип или стоит вне цикла.

### Шаг 5. Строить наследника по виду строки

**Зачем:** вид транспорта приходит строкой из файла или консоли, и выбор класса
должен жить в одном месте. Фабрика возвращает `Vehicle`, поэтому вызывающему
коду не нужно знать, какой наследник создан, а неверную строку она отдаёт
вместе с причиной отказа.

**Выполните:** создайте файл `src/Transport/Fleet.cs`.

```csharp
using System.Globalization;

namespace Transport;

public static class Fleet
{
    public static Vehicle? TryCreate(string? line, out string error)
    {
        error = string.Empty;
        if (string.IsNullOrWhiteSpace(line))
        {
            error = "пустая строка";
            return null;
        }

        string[] parts = line.Split(';');
        if (parts.Length != 4)
        {
            error = "нужно ровно четыре поля через точку с запятой";
            return null;
        }

        string kind = parts[0].Trim().ToLowerInvariant();
        string route = parts[1].Trim();
        string distanceText = parts[2].Trim();
        string amountText = parts[3].Trim();

        if (!TryParseNumber(distanceText, out decimal distance))
        {
            error = $"расстояние не разобрано: «{distanceText}»";
            return null;
        }

        if (!TryParseNumber(amountText, out decimal amount))
        {
            error = $"величина не разобрана: «{amountText}»";
            return null;
        }

        if (kind != "грузовик" && amount != decimal.Truncate(amount))
        {
            error = $"для вида «{kind}» нужно целое число";
            return null;
        }

        if (kind != "грузовик" && (amount < 0 || amount > int.MaxValue))
        {
            error = $"для вида «{kind}» величина вне допустимого диапазона";
            return null;
        }

        try
        {
            return kind switch
            {
                "грузовик" => new Truck(route, distance, amount),
                "фургон" => new Van(route, distance, (int)amount),
                "срочный" => new ExpressVan(route, distance, (int)amount),
                "автобус" => new Bus(route, distance, (int)amount),
                _ => throw new ArgumentException(
                    $"неизвестный вид транспорта: «{kind}»", nameof(kind)),
            };
        }
        catch (ArgumentException problem)
        {
            error = problem.Message.Split('\n')[0].Trim();
            return null;
        }
    }

    private static bool TryParseNumber(string text, out decimal value)
    {
        return decimal.TryParse(text.Replace(',', '.'), NumberStyles.Number,
            CultureInfo.InvariantCulture, out value);
    }
}
```

Выражение `switch` выбирает класс по названию вида, а ветвь `_` отвечает за
неизвестное слово. Проверки конструкторов наследников не отброшены: их
исключения ловит `catch` вокруг выбора, поэтому наружу уходит только текст
причины.

**Выполните:** замените `Program.cs` на обход массива строк.

```csharp
using Transport;

string[] lines =
{
    "грузовик;Москва — Тула;185;4",
    "фургон;Склад — Магазин;45;4",
    "срочный;Склад — Аэропорт;60;2",
    "автобус;Курск — Орёл;150;40",
};

foreach (string line in lines)
{
    Vehicle? vehicle = Fleet.TryCreate(line, out string error);
    if (vehicle is null)
    {
        Console.WriteLine($"отклонено: {line} — {error}");
        continue;
    }

    Console.WriteLine($"принято: {vehicle.Report()}");
}
```

```bash
dotnet run --project src/Transport
```

**Ожидаемый вывод:**

```text
принято: грузовик «Москва — Тула», 185 км: 10495.00
принято: фургон «Склад — Магазин», 45 км: 1860.00
принято: срочный фургон «Склад — Аэропорт», 60 км: 2730.00
принято: автобус «Курск — Орёл», 150 км: 3180.00
```

**Проверка:** замените в первой строке массива вид на `экспресс` и запустите
снова: эта строка попадёт в «отклонено» с текстом
`неизвестный вид транспорта: «экспресс» (Parameter 'kind')`, а три остальные
останутся принятыми. Поле часов `4,5` для фургона даёт отказ
`для вида «фургон» нужно целое число`.

**Скриншот:**

![Фактический прогон: четыре строки разобраны по видам](assets/screenshots/2-p4/step-05.png)

На снимке фактический прогон разбора: четыре строки ввода дали четыре принятых
рейса, у каждого свой вид транспорта и своя стоимость.

**Если пошло не так:** `CS1061` про отсутствующий метод `Report` означает, что
`TryCreate` возвращает не `Vehicle`; если `срочный` создаёт `Van` вместо
`ExpressVan`, надбавка 750 в сумме не появится; если ошибка конструктора валит
программу, вызов `switch` стоит вне `try`.

### Шаг 6. Написать тесты и прогнать их

**Зачем:** тест фиксирует формулы и правила отказа, чтобы правка тарифа не
превратила расчёт в догадку, а решения про `abstract` и `sealed` не поехали при
следующей правке класса.

**Выполните:** создайте проект тестов, свяжите его с программой, добавьте в
решение и удалите шаблонный файл.

```bash
dotnet new xunit -o tests/Transport.Tests -f net10.0 --no-restore
dotnet add tests/Transport.Tests reference src/Transport
dotnet sln Practice04.slnx add \
    tests/Transport.Tests/Transport.Tests.csproj
rm tests/Transport.Tests/UnitTest1.cs
```

**Ожидаемый вывод:**

```text
The template "xUnit Test Project" was created successfully.
Reference `..\..\src\Transport\Transport.csproj` added to the project.
Project `tests/Transport.Tests/Transport.Tests.csproj` added to the solution.
```

**Выполните:** создайте файл `tests/Transport.Tests/TransportTests.cs` с
проверками формул, наследования и разбора строки.

```csharp
using Transport;

namespace Transport.Tests;

public class TransportTests
{
    [Fact]
    public void Truck_cost_adds_tonnage()
    {
        var truck = new Truck("Москва — Тула", 185m, 4m);

        Assert.Equal(10495m, truck.Cost());
    }

    [Fact]
    public void Van_cost_adds_hours()
    {
        var van = new Van("Склад — Магазин", 45m, 4);

        Assert.Equal(1860m, van.Cost());
    }

    [Fact]
    public void Express_van_adds_urgent_fee_to_base_cost()
    {
        var express = new ExpressVan("Склад — Аэропорт", 60m, 2);

        Assert.Equal(2730m, express.Cost());
    }

    [Fact]
    public void Bus_cost_counts_passengers()
    {
        var bus = new Bus("Курск — Орёл", 150m, 40);

        Assert.Equal(3180m, bus.Cost());
    }

    [Fact]
    public void Cost_of_list_is_sum_of_actual_types()
    {
        var fleet = new List<Vehicle>
        {
            new Truck("Москва — Тула", 185m, 4m),
            new Van("Склад — Магазин", 45m, 4),
            new ExpressVan("Склад — Аэропорт", 60m, 2),
            new Bus("Курск — Орёл", 150m, 40),
        };

        Assert.Equal(18265m, fleet.Sum(vehicle => vehicle.Cost()));
    }

    [Fact]
    public void Report_uses_kind_of_actual_type()
    {
        var express = new ExpressVan("Склад — Аэропорт", 60m, 2);

        Assert.Equal("срочный фургон «Склад — Аэропорт», 60 км: 2730.00",
            express.Report());
    }

    [Fact]
    public void Base_constructor_rejects_empty_route()
    {
        Assert.Throws<ArgumentException>(() => new Truck("   ", 10m, 1m));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-20)]
    public void Base_constructor_rejects_bad_distance(decimal distance)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new Van("Склад — Магазин", distance, 4));
    }

    [Fact]
    public void Truck_rejects_zero_tonnage()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new Truck("Москва — Тула", 185m, 0m));
    }

    [Fact]
    public void TryCreate_builds_truck_from_line()
    {
        Vehicle? vehicle = Fleet.TryCreate(
            "грузовик;Москва — Тула;185;4", out string error);

        Assert.NotNull(vehicle);
        Assert.Equal(string.Empty, error);
        Assert.IsType<Truck>(vehicle);
        Assert.Equal(10495m, vehicle!.Cost());
    }

    [Fact]
    public void TryCreate_parses_comma_distance()
    {
        Vehicle? vehicle = Fleet.TryCreate(
            "автобус;Курск — Орёл;150,5;40", out _);

        Assert.NotNull(vehicle);
        Assert.Equal(150.5m, vehicle!.DistanceKm);
    }

    [Theory]
    [InlineData("самокат;Парк — Дом;3;1")]
    [InlineData("фургон;Склад — Магазин;45;4,5")]
    [InlineData("автобус;Курск — Орёл;150;сорок")]
    [InlineData("грузовик;Москва — Тула;-20;4")]
    [InlineData("грузовик;;10;1")]
    [InlineData("грузовик;Москва — Тула;10")]
    public void TryCreate_reports_bad_line(string line)
    {
        Vehicle? vehicle = Fleet.TryCreate(line, out string error);

        Assert.Null(vehicle);
        Assert.NotEmpty(error);
    }
}
```

Шаблон `net10.0` подключает пространство `Xunit` глобально, поэтому `[Fact]`,
`[Theory]` и `Assert` видны без отдельной директивы.

```bash
dotnet test Practice04.slnx --nologo -v q
```

**Ожидаемый вывод:**

```text
Passed!  - Failed:     0, Passed:    18, Skipped:     0, Total:    18,
Duration: 93 ms - Transport.Tests.dll (net10.0)
```

В консоли итоговая строка печатается одной строкой; здесь она перенесена, чтобы
не выходить за 80 знаков. Число миллисекунд зависит от запуска.

**Проверка:** в строке `Passed!` стоит `Failed: 0` и `Passed: 18`, а код
возврата команды равен нулю. Восемнадцать проверок складываются из двенадцати
методов: две теории дают два и шесть случаев, десять одиночных методов
проверяют по одному правилу.

**Скриншот:**

![Фактический прогон: тесты эталона зелёные](assets/screenshots/2-p4/step-06.png)

На снимке фактический вывод `dotnet test` для решения практики: одна тестовая
сборка, восемнадцать пройденных проверок, ноль упавших.

**Если пошло не так:** `CS0246` про тип `Vehicle` означает, что не выполнена
команда `dotnet add tests/Transport.Tests reference src/Transport`; проверка
`Assert.Equal(10495m, truck.Cost())` не собирается, если у литерала потерян
суффикс `m`. Красный тест на срочном фургоне при верной формуле говорит, что
`override` заменил `base.Cost()` копией расчёта.

### Шаг 7. Проверить ошибочный ввод

**Зачем:** строки набирает человек или пишет другой модуль, и программа обязана
сообщить причину отказа, а не завершиться исключением посреди отчёта. Ради этого
сценария и разведены `null` с текстом ошибки и исключение конструктора.

**Выполните:** замените `src/Transport/Program.cs` на чтение строк до пустой
строки.

```csharp
using Transport;

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.WriteLine(
    "Перевозки в формате «вид;маршрут;км;величина», "
    + "пустая строка завершает ввод.");

var fleet = new List<Vehicle>();
int rejected = 0;

while (true)
{
    string? line = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(line))
    {
        break;
    }

    Vehicle? vehicle = Fleet.TryCreate(line, out string error);
    if (vehicle is null)
    {
        rejected++;
        Console.WriteLine($"отклонено: {line} — {error}");
        continue;
    }

    fleet.Add(vehicle);
    Console.WriteLine($"принято: {vehicle.Report()}");
}

decimal total = fleet.Sum(vehicle => vehicle.Cost());
Console.WriteLine($"рейсов: {fleet.Count}, отклонено: {rejected}");
Console.WriteLine($"стоимость перевозок: {total:0.00}");
```

**Выполните:** запустите программу на шести строках, четыре из которых испорчены
по-разному.

```bash
printf '%s\n' \
    'грузовик;Москва — Тула;185;4' \
    'фургон;Склад — Магазин;45;4' \
    'самокат;Парк — Дом;3;1' \
    'фургон;Склад — Магазин;45;4,5' \
    'грузовик;;10;1' \
    'автобус;Курск — Орёл;150;сорок' \
    '' \
    | dotnet run --project src/Transport
```

**Ожидаемый вывод:**

```text
Перевозки в формате «вид;маршрут;км;величина», пустая строка завершает
ввод.
принято: грузовик «Москва — Тула», 185 км: 10495.00
принято: фургон «Склад — Магазин», 45 км: 1860.00
отклонено: самокат;Парк — Дом;3;1 — неизвестный вид транспорта:
«самокат» (Parameter 'kind')
отклонено: фургон;Склад — Магазин;45;4,5 — для вида «фургон» нужно
целое число
отклонено: грузовик;;10;1 — маршрут не может быть пустым (Parameter
'route')
отклонено: автобус;Курск — Орёл;150;сорок — величина не разобрана:
«сорок»
рейсов: 2, отклонено: 4
стоимость перевозок: 12355.00
```

Длинные строки в консоли печатаются целиком; в блоке выше они перенесены,
чтобы уложиться в 80 знаков.

**Проверка:** приняты две строки, у четырёх отказов разные причины: неизвестный
вид, дробное число часов, пустой маршрут и текст вместо числа. Код возврата
команды равен нулю, слов `Unhandled exception` в выводе нет, а сумма
`12355.00` равна 10495 плюс 1860.

**Скриншот:**

![Фактический прогон: четыре испорченные строки отклонены](assets/screenshots/2-p4/step-07.png)

На снимке фактический запуск с неизвестным видом, дробными часами, пустым
маршрутом и текстом вместо числа: программа напечатала сводку и завершилась
нормально.

**Если пошло не так:** если программа падает на строке с отрицательным
расстоянием, `catch` вокруг выбора наследника не ловит `ArgumentException`; если
отказ печатается в две строки, в `error` попало всё сообщение исключения, а не
первая строка после `Split`. Ввод без завершающей пустой строки обрабатывается
корректно: конец потока тоже даёт `null` и выход из цикла.

## Варианты заданий

Контракт во всех вариантах один: строки `вид;маршрут;км;величина`, где вид —
`грузовик`, `фургон`, `срочный` или `автобус`; расстояние больше нуля; величина
означает тонны для грузовика и целое число часов или пассажиров для остальных
видов. Тарифы и надбавка те же, что в шагах: 55 и 80 рублей у грузовика, 28 и
150 у фургона, 750 у срочного, 18 и 12 у автобуса. Меняются предметная область
и набор строк. Столбец «Ожидаемый результат» показывает две последние строки
сводки.

| № | Данные и предметная область | Ожидаемый результат для данных варианта |
|---|---|---|
| 1 | Стройматериалы на объект: `грузовик;Склад — Объект;120;6`, `фургон;Объект — Магазин;35;3`, `автобус;Объект — База;80;25`, `самокат;Объект — Дом;5;1` | рейсов 3, отклонено 1, стоимость 10250.00 |
| 2 | Доставка мебели: `грузовик;Фабрика — Квартира;64;3,5`, `фургон;Квартира — Склад;18;2`, `грузовик;Склад — Дача;140;5`, `фургон;Склад — Офис;30;полтора` | рейсов 3, отклонено 1, стоимость 12704.00 |
| 3 | Школьные экскурсии: `автобус;Школа — Музей;25;40`, `автобус;Музей — Парк;8;40`, `автобус;Парк — Школа;25;40`, `автобус;Школа — Театр;30;0` | рейсов 3, отклонено 1, стоимость 2484.00 |
| 4 | Продуктовый склад: `фургон;Склад — Магазин;45;4`, `фургон;Магазин — Склад;45;3,5`, `срочный;Склад — Кафе;12;2`, `грузовик;Склад — База;95;8;лишнее` | рейсов 2, отклонено 2, стоимость 3246.00 |
| 5 | Аптечный склад: `фургон;Склад — Аптека;22;2`, `срочный;Аптека — Клиника;15;1`, `автобус;Склад — Филиал;60;12`, `срочный;Аптека — Дом;7;0` | рейсов 3, отклонено 1, стоимость 3460.00 |
| 6 | Почтовые отправления: `срочный;Сортировка — Аэропорт;38;2`, `фургон;Аэропорт — Отделение;26;3`, `срочный;Отделение — Адрес;9;1`, `курьер;Отделение — Дом;4;1` | рейсов 3, отклонено 1, стоимость 4444.00 |
| 7 | Доставка цветов: `срочный;Теплица — Салон;54;2`, `фургон;Салон — Адрес;11;1`, `срочный;Салон — Зал;7;2`, `срочный;Теплица — Салон;-14;2` | рейсов 3, отклонено 1, стоимость 4266.00 |
| 8 | Зоотовары: `грузовик;Склад — Зоомагазин;76;4,5`, `фургон;Зоомагазин — Питомник;21;2`, `автобус;Питомник — Выставка;48;18`, `грузовик;Склад — Филиал;110;9,75` | рейсов 4, отклонено 0, стоимость 13338.00 |
| 9 | Книжный склад: `фургон;Типография — Склад;33;2`, `срочный;Склад — Библиотека;17;3`, `автобус;Библиотека — Школа;14;22`, `фургон;;9;1` | рейсов 3, отклонено 1, стоимость 3416.00 |
| 10 | Спортинвентарь: `грузовик;База — Стадион;58;2,5`, `фургон;Стадион — Клуб;27;4`, `автобус;Клуб — Сборы;210;35`, `грузовик;База — Стадион;58;2,25` | рейсов 4, отклонено 0, стоимость 12316.00 |
| 11 | Сельхозпродукция: `грузовик;Поле — Элеватор;44;12`, `грузовик;Элеватор — Завод;130;15`, `фургон;Завод — Рынок;26;3,5`, `фургон;Рынок — Магазин;9;ноль` | рейсов 2, отклонено 2, стоимость 11730.00 |
| 12 | Концертный тур: `автобус;ДК — Филармония;96;45`, `грузовик;Филармония — Клуб;120;7`, `срочный;Клуб — Вокзал;15;1`, `автобус;Вокзал — ДК;98;45,5` | рейсов 3, отклонено 1, стоимость 10748.00 |
| 13 | Химчистка: `фургон;Цех — Приёмный пункт;14;2`, `срочный;Пункт — Клиент;6;1`, `фургон;Клиент — Цех;6;1,5`, `срочный;Цех — Пункт;14;2` | рейсов 3, отклонено 1, стоимость 3202.00 |
| 14 | Ремонт техники: `срочный;Мастерская — Офис;10;1`, `фургон;Офис — Мастерская;10;2`, `грузовик;Мастерская — Склад;52;3`, `мастер;Мастерская — Дом;3;1` | рейсов 3, отклонено 1, стоимость 4860.00 |
| 15 | Прокат инвентаря: `фургон;Прокат — Парк;12;2`, `грузовик;Прокат — База;70;4`, `автобус;База — Лагерь;160;30`, `фургон;Парк — Прокат;12;1` | рейсов 4, отклонено 0, стоимость 8532.00 |

Приёмочный критерий варианта: программа, запущенная на строках своего варианта,
печатает те же числа, что в столбце «Ожидаемый результат», а команда
`dotnet test Practice04.slnx --nologo -v q` остаётся зелёной.

## Критерии оценки

| Критерий | Баллы |
|---|---|
| Решение собирается, `dotnet run` запускается | 10 |
| Базовый класс `Vehicle` хранит общее состояние и проверяет его в конструкторе | 15 |
| `Cost()` объявлен абстрактным и реализован в каждом наследнике | 20 |
| В наследниках есть `override`, `ExpressVan` считает через `base.Cost()` и помечен `sealed` | 15 |
| Список `List<Vehicle>` считается полиморфно, без ветвления по типу | 15 |
| `Fleet.TryCreate` строит наследника по виду и возвращает причину отказа | 15 |
| Тесты добавлены, `dotnet test` зелёный | 10 |

## Контрольные вопросы

1. Почему `Cost()` объявлен `abstract`, а `Kind` и `Report()` — `virtual`?
2. Что напечатает `Report()` для срочного фургона, если в `ExpressVan` написать
   `new decimal Cost()` вместо `override`, а вызвать метод через переменную
   `Vehicle`?
3. Зачем конструктор `Truck` вызывает `base(route, distanceKm)` и что изменится,
   если проверку маршрута продублировать в каждом наследнике?
4. Почему `sealed` на классе `ExpressVan` — это решение, а не запрет на будущее?
5. Почему `Fleet.TryCreate` возвращает `null` с текстом причины, а не выпускает
   исключение конструктора наружу?

## Требования к репозиторию

- Проекты `src/Transport` и `tests/Transport.Tests` в решении
  `Practice04.slnx`.
- `dotnet build` и `dotnet test` проходят без ошибок.
- В `README.md` указаны номер варианта и команда запуска.
- Сообщения об отказах написаны по-русски: тот, кто вводит строки, понимает
  причину без чтения кода (результат ПК 1.3).

## Материалы

- [Наследование в C#](https://learn.microsoft.com/ru-ru/dotnet/csharp/fundamentals/object-oriented/inheritance)
  — `base`, `virtual`, `override`, `sealed`.
- [Объектно-ориентированное программирование в C#](https://learn.microsoft.com/ru-ru/dotnet/csharp/fundamentals/object-oriented/)
  — абстрактный класс и полиморфизм.
- [Свойства в C#](https://learn.microsoft.com/ru-ru/dotnet/csharp/programming-guide/classes-and-structs/properties)
  — свойство только для чтения и проверка значения.
- [Тип decimal](https://learn.microsoft.com/ru-ru/dotnet/csharp/language-reference/builtin-types/floating-point-numeric-types)
  — деньги и километры без погрешности.
- Эталон: `solutions/practice-04/` — 18 проверок, `dotnet test` зелёный.
