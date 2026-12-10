---
id: "4-p9"
kind: practice
number: 15
title: "Подходы Code First и Database First"
hours: 2
prerequisites: ["4-l5"]
outcomes: ["ПК 1.2", "ОК 2"]
sources: [efcore-overview, efcore-migrations, efcore-dbcontext, efcore-querying]
file: "course/chapter-04/practice-09.md"
planned: false
---

# Практическая работа 9. Подходы Code First и Database First

**Тема:** модель как источник схемы, контекст, создание базы, чтение и запись
данных.
**Аудитория:** группа ИБ-243, 3 курс, 5 семестр.
**Время:** 2 часа.
**Пререквизиты:** лекция 5 «Entity Framework Core. ORM для C#».

## Цель работы

Собрать консольную программу учёта заказов, в которой таблица создаётся по
классу модели, а данные читаются и записываются через `DbContext`; объяснить,
чем Code First отличается от Database First и что выбрать в своём проекте.

## Что должно получиться

Решение `Practice09.slnx` с проектами `src/CodeFirst` и `tests/CodeFirst.Tests`;
база `orders.db` создаётся при первом запуске; программа печатает число заказов
и итог по покупателю; `dotnet test` зелёный.

## Теоретическая часть

Из лекции 5 нужны три факта. Первый: класс модели плюс `DbContext` — это и есть
описание схемы, поэтому таблица создаётся из кода, а не из SQL-скрипта. Второй:
`EnsureCreated` строит схему по модели один раз и не умеет её обновлять; для
рабочего проекта нужны миграции. Третий: тесты не должны зависеть от файла
базы, поэтому в тестах берут провайдер `InMemory`.

## Пошаговая реализация

### Шаг 1. Создать решение, проект и добавить провайдер

**Зачем:** без провайдера `DbContext` не знает, с какой базой работать; на этом
шаге подключается SQLite.

**Выполните:**

```bash
dotnet new sln -n Practice09
dotnet new console -o src/CodeFirst -f net10.0
dotnet add src/CodeFirst package Microsoft.EntityFrameworkCore.Sqlite \
    --version 10.0.0
dotnet sln Practice09.slnx add src/CodeFirst/CodeFirst.csproj
```

**Ожидаемый вывод:** восстановление пакетов завершается строкой `Restored
src/CodeFirst/CodeFirst.csproj`, в файле проекта появляется
`PackageReference` на `Microsoft.EntityFrameworkCore.Sqlite`.

**Проверка:** команда `grep PackageReference src/CodeFirst/CodeFirst.csproj`
показывает ссылку на пакет с версией `10.0.0`.

**Скриншот:** `assets/screenshots/4-p9/step-02.png` — фактический прогон, где
видно и вывод программы, и созданный файл базы.

**Если пошло не так:** ошибка `NU1202: Package is not compatible with net10.0` означает, что взята версия пакета для другой платформы; укажите
`--version 10.0.0`.

### Шаг 2. Описать модель заказа

**Зачем:** модель — единственный источник схемы при Code First, поэтому от
свойств зависит, какие столбцы появятся в таблице.

**Выполните:** добавьте класс `Order` в файл `src/CodeFirst/Order.cs`.

```csharp
namespace CodeFirst;

public class Order
{
    public int Id { get; set; }

    public string Customer { get; set; } = string.Empty;

    public string Product { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public decimal Price { get; set; }

    public decimal Total => Price * Quantity;
}
```

**Ожидаемый вывод:** шаг не печатает ничего; проверяется сборкой на следующем
шаге.

**Проверка:** `dotnet build src/CodeFirst` завершается без ошибок, свойство
`Total` не попадает в таблицу, потому что у него нет сеттера.

**Скриншот:** `assets/screenshots/4-p9/step-01.png` — фактический прогон, где
программа уже считает итог по заказам модели.

**Если пошло не так:** если `Customer` объявлен без инициализатора, компилятор
предупредит о возможном `null`; инициализатор `= string.Empty` убирает
предупреждение.

### Шаг 3. Настроить контекст и ограничения модели

**Зачем:** без ограничений строка покупателя получит неограниченную длину, а
цена — точность по умолчанию; на реальной базе это приведёт к неожиданному
поведению.

**Выполните:** добавьте `OrdersContext` с настройкой в `OnModelCreating`.

```csharp
// src/CodeFirst/OrdersContext.cs
using Microsoft.EntityFrameworkCore;

namespace CodeFirst;

public class OrdersContext : DbContext
{
    public OrdersContext(DbContextOptions<OrdersContext> options)
        : base(options) { }

    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Order>()
            .Property(order => order.Customer)
            .HasMaxLength(80)
            .IsRequired();

        model.Entity<Order>()
            .Property(order => order.Price)
            .HasPrecision(10, 2);
    }
}
```

**Ожидаемый вывод:** шаг проверяется схемой, созданной на следующем шаге.
Важно понимать предел: в SQLite строка объявляется как `TEXT NOT NULL` без
длины, потому что `HasMaxLength` там не превращается в ограничение — длина
проверяется EF Core на клиенте. Для точности `decimal` в SQLite действует та же
оговорка: тип хранится как `TEXT`, а точность обеспечивает EF Core.

**Проверка:** `HasMaxLength(80)` и `HasPrecision(10, 2)` присутствуют в коде,
`IsRequired()` стоит у строкового свойства.

**Скриншот:** `assets/screenshots/4-p9/step-02.png` — фактический прогон, где
база создаётся по настроенной модели.

**Если пошло не так:** `InvalidOperationException: The entity type was not found` значит, что класс модели не добавлен в `DbSet` контекста.

### Шаг 4. Создать базу и записать заказы

**Зачем:** на этом шаге проверяется, что модель действительно превращается в
таблицу, а не остаётся описанием в коде.

**Выполните:** добавьте класс `OrderBook` с записью и подсчётом, затем соберите
контекст с файлом SQLite и добавьте три заказа.

```csharp
// src/CodeFirst/OrderBook.cs
namespace CodeFirst;

public class OrderBook
{
    private readonly OrdersContext _context;

    public OrderBook(OrdersContext context) => _context = context;

    public void Add(string customer, string product, int quantity,
        decimal price)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity),
                "Количество должно быть положительным");
        }

        _context.Orders.Add(new Order
        {
            Customer = customer,
            Product = product,
            Quantity = quantity,
            Price = price,
        });
        _context.SaveChanges();
    }

    public decimal TotalFor(string customer)
    {
        return _context.Orders
            .Where(order => order.Customer == customer)
            .Sum(order => order.Price * order.Quantity);
    }

    public int Count() => _context.Orders.Count();
}
```

```csharp
// src/CodeFirst/Program.cs
using CodeFirst;
using Microsoft.EntityFrameworkCore;

var options = new DbContextOptionsBuilder<OrdersContext>()
    .UseSqlite("Data Source=orders.db")
    .Options;

using var context = new OrdersContext(options);
context.Database.EnsureCreated();

var book = new OrderBook(context);
book.Add("Иванов", "Ручка", 10, 45.50m);
book.Add("Иванов", "Тетрадь", 3, 89.00m);
book.Add("Петров", "Блокнот", 1, 150.00m);

Console.WriteLine($"заказов: {book.Count()}");
Console.WriteLine($"итог Иванова: {book.TotalFor("Иванов"):0.00}");
```

```bash
rm -f orders.db
dotnet run --project src/CodeFirst
```

**Ожидаемый вывод:**

```text
заказов: 3
итог Иванова: 722.00
```

**Проверка:** файл `orders.db` появился в каталоге запуска (при запуске из корня
решения это корень решения, а не `src/CodeFirst`); итог равен
10 × 45.50 + 3 × 89.00 = 722.00, и это подтверждает, что данные дошли до базы и
вернулись из неё.

**Скриншот:**

![Фактический прогон: база создана, заказы записаны](assets/screenshots/4-p9/step-01.png)

На снимке виден фактический вывод программы и число заказов в созданной базе.

**Если пошло не так:** если при повторном запуске заказов становится шесть,
значит база не удалена; `EnsureCreated` не очищает таблицу, поэтому перед
демонстрацией удаляйте файл базы.

### Шаг 5. Проверить создание базы и файл данных

**Зачем:** важно увидеть артефакт своими глазами: база — это файл, а не
абстракция, и его нужно уметь найти.

**Выполните:**

```bash
ls -la orders.db
```

**Ожидаемый вывод:** строка с именем `orders.db`, датой создания и ненулевым
размером.

**Проверка:** файл существует и имеет размер больше нуля; после удаления файла
программа создаёт его заново.

**Скриншот:**

![Фактический прогон: файл базы в каталоге проекта](assets/screenshots/4-p9/step-02.png)

На снимке виден фактический вывод программы и результат `ls` для файла базы.

**Если пошло не так:** если файл создаётся не в каталоге проекта, а в другом
месте, значит строка подключения относительная и зависит от рабочего каталога
запуска.

### Шаг 6. Покрыть работу тестами на провайдере InMemory

**Зачем:** тесты не должны трогать файл базы, иначе они влияют друг на друга;
провайдер `InMemory` даёт чистую базу на каждый тест.

**Выполните:** создайте проект тестов, добавьте `InMemory` и напишите проверки.

```bash
dotnet new xunit -o tests/CodeFirst.Tests -f net10.0
rm tests/CodeFirst.Tests/UnitTest1.cs
dotnet add tests/CodeFirst.Tests package \
    Microsoft.EntityFrameworkCore.InMemory --version 10.0.0
dotnet add tests/CodeFirst.Tests reference src/CodeFirst
dotnet sln Practice09.slnx add tests/CodeFirst.Tests/CodeFirst.Tests.csproj
```

```csharp
// tests/CodeFirst.Tests/OrderBookTests.cs
using CodeFirst;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CodeFirst.Tests;

public class OrderBookTests
{
    private static OrdersContext NewContext()
    {
        var options = new DbContextOptionsBuilder<OrdersContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new OrdersContext(options);
    }

    [Fact]
    public void Added_order_is_stored()
    {
        using OrdersContext context = NewContext();
        var book = new OrderBook(context);

        book.Add("Иванов", "Ручка", 10, 45.50m);

        Assert.Equal(1, book.Count());
    }

    [Fact]
    public void Total_is_sum_of_quantity_times_price()
    {
        using OrdersContext context = NewContext();
        var book = new OrderBook(context);
        book.Add("Иванов", "Ручка", 10, 45.50m);
        book.Add("Иванов", "Тетрадь", 3, 89.00m);

        Assert.Equal(722.00m, book.TotalFor("Иванов"));
    }
}
```

Остальные проверки добавьте по образцу: итог для неизвестного покупателя равен
нулю, неположительное количество отклоняется, `Total` заказа равен произведению
цены и количества.

```csharp
private static OrdersContext NewContext()
{
    var options = new DbContextOptionsBuilder<OrdersContext>()
        .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
        .Options;
    return new OrdersContext(options);
}
```

```bash
dotnet test Practice09.slnx --nologo -v q
```

**Ожидаемый вывод:**

```text
Passed!  - Failed:     0, Passed:     6, Skipped:     0, Total:     6,
Duration: 834 ms - CodeFirst.Tests.dll (net10.0)
```

В консоли итог печатается одной строкой; здесь она перенесена для читаемости.

**Проверка:** шесть тестов пройдены, ноль упавших; тест на неположительное
количество проверяет, что `ArgumentOutOfRangeException` действительно бросается.

**Скриншот:**

![Фактический прогон: тесты на InMemory зелёные](assets/screenshots/4-p9/step-03.png)

На снимке виден фактический прогон `dotnet test` для решения практики.

**Если пошло не так:** при восстановлении пакетов появляется предупреждение
`NU1903` о уязвимости транзитивной библиотеки `SQLitePCLRaw`; это наблюдение о
зависимости, а не ошибка вашего кода — на защите объясните, откуда она взялась и
что версия обновляется вместе с пакетом провайдера.

## Варианты заданий

Вариант задаёт предметную область заказов и набор строк; контракт один: данные
пишутся через `SaveChanges`, читаются запросом, итог считается как
«цена умножить на количество».

| № | Предметная область и заказы | Ожидаемый результат для данных варианта |
|---|---|---|
| 1 | Склад: 10 × 45.50 и 3 × 89.00 | `722.00` |
| 2 | Аптека: 2 × 310.00 и 1 × 120.00 | `740.00` |
| 3 | Книги: 4 × 550.00 | `2200.00` |
| 4 | Кофейня: 3 × 120.50 и 2 × 89.90 | `541.30` |
| 5 | Канцтовары: 12 × 25.00 и 1 × 199.00 | `499.00` |
| 6 | Техника: 1 × 12990.00 | `12990.00` |
| 7 | Продукты: 5 × 79.90 и 2 × 149.00 | `697.50` |
| 8 | Спорт: 3 × 1490.00 | `4470.00` |
| 9 | Цветы: 7 × 250.00 | `1750.00` |
| 10 | Игрушки: 2 × 899.00 и 1 × 349.00 | `2147.00` |
| 11 | Мебель: 1 × 5990.00 и 2 × 1290.00 | `8570.00` |
| 12 | Зоотовары: 6 × 89.50 | `537.00` |
| 13 | Стройматериалы: 8 × 320.00 и 1 × 1050.00 | `3610.00` |
| 14 | Обувь: 2 × 3490.00 | `6980.00` |
| 15 | Автотовары: 4 × 1290.00 и 3 × 220.00 | `5820.00` |

Приёмочный критерий варианта: программа печатает число заказов варианта и итог,
совпадающий со столбцом, база создаётся заново после удаления файла.

## Критерии оценки

| Критерий | Баллы |
|---|---|
| Решение собирается и запускается | 15 |
| Модель описана классом с ограничениями в `OnModelCreating` | 20 |
| База создаётся по модели, заказы записываются и читаются | 25 |
| Итог по покупателю считается запросом, а не в памяти | 20 |
| Тесты на `InMemory` покрывают запись, итог и границы | 20 |

## Контрольные вопросы

1. Почему при Code First схема создаётся из классов, а не из SQL-скрипта?
2. Чем `EnsureCreated` отличается от миграций и когда каждый уместен?
3. Что произойдёт с таблицей при изменении модели после `EnsureCreated`?
4. Почему тесты берут провайдер `InMemory`, а не файл базы?
5. Чем Database First отличается от Code First и что выбрать для чужой базы?

## Требования к репозиторию

- Решение `Practice09.slnx` с проектами `src/CodeFirst` и `tests/CodeFirst.Tests`.
- README с командой запуска и номером варианта.
- Файл базы `orders.db` в репозиторий не добавляется.

## Материалы

- [Обзор Entity Framework Core](https://learn.microsoft.com/ru-ru/ef/core/)
- [Настройка DbContext](https://learn.microsoft.com/ru-ru/ef/core/dbcontext-configuration/)
- [Миграции в EF Core](https://learn.microsoft.com/ru-ru/ef/core/managing-schemas/migrations/)
- [Запросы в EF Core](https://learn.microsoft.com/ru-ru/ef/core/querying/)
- Эталон решения есть у преподавателя: `solutions/practice-09/`.
