---
id: "4-p12"
kind: practice
number: 18
title: "Сортировка, фильтрация, поиск, пагинация"
hours: 2
prerequisites: ["4-p11"]
outcomes: ["ПК 1.2", "ОК 5"]
sources: [efcore-querying, efcore-dbcontext, aspnet-web-api]
file: "course/chapter-04/practice-12.md"
planned: false
---

# Практическая работа 12. Сортировка, фильтрация, поиск, пагинация

**Тема:** запросы EF Core: `Where` и `Contains`, `OrderBy` с `ThenBy`, `Skip` и
`Take`, подсчёт общего числа записей.
**Аудитория:** группа ИБ-243, 3 курс, 5 семестр.
**Время:** 2 часа.
**Пререквизиты:** лекция 5 «Entity Framework Core» и практика 11 «REST API».

## Цель работы

Собрать консольную программу каталога, которая ищет товары по части названия,
сортирует их по цене и выдаёт постранично; проверить, что страницы не
пересекаются и что неверные параметры страницы отклоняются.

## Что должно получиться

Решение `Practice12.slnx` с проектами `src/CatalogQuery` и
`tests/CatalogQuery.Tests`; программа печатает общее число товаров, число
найденных по запросу и по одному товару на страницу; `dotnet test` зелёный.

## Теоретическая часть

Из лекции 5 нужны три факта. Первый: `Where` и `Contains` превращаются в `WHERE`
и `LIKE`, поэтому фильтрация идёт в базе, а не в памяти. Второй: `Skip` и
`Take` ставят после `OrderBy`, иначе страницы «плавают». Третий: `ToList`
вызывают последним, иначе остальные операторы выполнятся на клиенте.

## Пошаговая реализация

### Шаг 1. Создать решение и подключить провайдер

**Зачем:** каталог хранит товары в SQLite, поэтому нужен тот же провайдер, что и
в практике 9.

**Выполните:**

```bash
dotnet new sln -n Practice12
dotnet new console -o src/CatalogQuery -f net10.0
dotnet add src/CatalogQuery package Microsoft.EntityFrameworkCore.Sqlite \
    --version 10.0.0
dotnet sln Practice12.slnx add src/CatalogQuery/CatalogQuery.csproj
```

**Ожидаемый вывод:** восстановление пакетов завершается строкой `Restored`,
дальше команда `dotnet sln list` показывает проект `src/CatalogQuery`.

**Проверка:** файл проекта содержит `PackageReference` на
`Microsoft.EntityFrameworkCore.Sqlite`, каталог `src/CatalogQuery` существует.

**Скриншот:**

![Фактический прогон: проекты решения каталога](assets/screenshots/4-p12/step-03.png)

На снимке виден фактический вывод `dotnet sln list` для решения практики.

**Если пошло не так:** `NU1202` означает несовпадение версии пакета с целевой
платформой; укажите `--version 10.0.0`.

### Шаг 2. Описать модель и контекст каталога

**Зачем:** без контекста запросы не к чему применять, а без модели нет таблицы.

**Выполните:** добавьте два файла — модель и контекст.

```csharp
// src/CatalogQuery/Product.cs
namespace CatalogQuery;

public class Product
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public decimal Price { get; set; }
}
```

```csharp
// src/CatalogQuery/CatalogContext.cs
using Microsoft.EntityFrameworkCore;

namespace CatalogQuery;

public class CatalogContext : DbContext
{
    public CatalogContext(DbContextOptions<CatalogContext> options)
        : base(options) { }

    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Product>()
            .Property(product => product.Price)
            .HasPrecision(10, 2);
    }
}
```

**Ожидаемый вывод:** шаг проверяется на следующем шаге: база создаётся, данные
читаются.

**Проверка:** у контекста есть `DbSet<Product> Products`, у цены задана точность,
оба файла лежат в каталоге `src/CatalogQuery`.

**Скриншот:** `assets/screenshots/4-p12/step-01.png` — фактический прогон, где
каталог уже читает товары из базы.

**Если пошло не так:** `InvalidOperationException: No database provider has been
configured` значит, что в `DbContextOptions` не указан провайдер.

### Шаг 3. Реализовать поиск по части названия

**Зачем:** пользователь ищет по слову, а не по точному названию, поэтому фильтр
строится на `Contains`.

**Выполните:** создайте класс `Catalog` с методом `Filter`, который применяет
`Where` только при непустом запросе.

```csharp
// src/CatalogQuery/Catalog.cs
using System.Linq;

namespace CatalogQuery;

public class Catalog
{
    private readonly CatalogContext _context;

    public Catalog(CatalogContext context) => _context = context;

    private IQueryable<Product> Filter(string? search)
    {
        IQueryable<Product> query = _context.Products;
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(product => product.Name.Contains(search));
        }

        return query;
    }
}
```

**Ожидаемый вывод:** файл собирается; вывод программы появится в шаге 4, когда
будет готова точка входа — здесь проверяется только компиляция.

**Проверка:** `dotnet build src/CatalogQuery` завершается без ошибок
(`Build succeeded`), в классе есть поле `_context` и метод `Filter`.

**Скриншот:** `assets/screenshots/4-p12/step-01.png` — фактический прогон, где
поиск уже работает.

**Если пошло не так:** `CS0246: The type or namespace name 'IQueryable'` означает,
что не подключена директива `using System.Linq;`.

### Шаг 4. Сортировать и выдавать страницы

**Зачем:** без сортировки страницы «плавают», и одна и та же запись может
появиться на двух страницах.

**Выполните:** дополните класс `Catalog` методами `Count` и `Page` и добавьте
точку входа с данными каталога. В `Catalog` из шага 3 остаётся поле `_context` и
метод `Filter`; ниже они показаны целиком, чтобы файл собирался как есть.

```csharp
// src/CatalogQuery/Catalog.cs
namespace CatalogQuery;

public class Catalog
{
    private readonly CatalogContext _context;

    public Catalog(CatalogContext context) => _context = context;

    public int Count(string? search = null) => Filter(search).Count();

    public List<Product> Page(string? search, int page, int size)
    {
        if (page < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        if (size < 1 || size > 50)
        {
            throw new ArgumentOutOfRangeException(nameof(size));
        }

        return Filter(search)
            .OrderBy(product => product.Price)
            .ThenBy(product => product.Name)
            .Skip((page - 1) * size)
            .Take(size)
            .ToList();
    }

    private IQueryable<Product> Filter(string? search)
    {
        IQueryable<Product> query = _context.Products;
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(product => product.Name.Contains(search));
        }

        return query;
    }
}
```

```csharp
// src/CatalogQuery/Program.cs
using CatalogQuery;
using Microsoft.EntityFrameworkCore;

var options = new DbContextOptionsBuilder<CatalogContext>()
    .UseSqlite("Data Source=catalog.db")
    .Options;

using var context = new CatalogContext(options);
context.Database.EnsureCreated();
if (!context.Products.Any())
{
    context.Products.AddRange(
        new Product { Name = "Ручка синяя", Price = 45.50m },
        new Product { Name = "Тетрадь", Price = 89.00m },
        new Product { Name = "Ручка красная", Price = 52.00m },
        new Product { Name = "Блокнот", Price = 150.00m });
    context.SaveChanges();
}

var catalog = new Catalog(context);
Console.WriteLine($"всего: {catalog.Count()}");
Console.WriteLine($"найдено по «Ручка»: {catalog.Count("Ручка")}");

foreach (Product product in catalog.Page("Ручка", 1, 1))
{
    Console.WriteLine($"стр. 1: {product.Name} — {product.Price:0.00}");
}

foreach (Product product in catalog.Page("Ручка", 2, 1))
{
    Console.WriteLine($"стр. 2: {product.Name} — {product.Price:0.00}");
}
```

```bash
rm -f catalog.db
dotnet run --project src/CatalogQuery
```

**Ожидаемый вывод:**

```text
всего: 4
найдено по «Ручка»: 2
стр. 1: Ручка синяя — 45.50
стр. 2: Ручка красная — 52.00
```

**Проверка:** первая страница содержит самый дешёвый товар, вторая — следующий по
цене; `ThenBy` задаёт порядок для равных цен.

**Скриншот:**

![Фактический прогон: две страницы по одному товару](assets/screenshots/4-p12/step-01.png)

На снимке виден фактический вывод программы с двумя страницами каталога.

**Если пошло не так:** если товары на страницах повторяются, `OrderBy` стоит
после `Skip` и `Take` или отсутствует; порядок операторов менять нельзя.

### Шаг 5. Отклонять неверные параметры страницы

**Зачем:** `page = 0` даёт отрицательный `Skip`, а `Skip` с отрицательным
значением — исключение платформы, которое трудно объяснить пользователю.

**Выполните:** проверки уже стоят в методе `Page` из шага 4 — перечитайте их и
убедитесь, что они идут до `Skip`:

```csharp
if (page < 1)
{
    throw new ArgumentOutOfRangeException(nameof(page));
}

if (size < 1 || size > 50)
{
    throw new ArgumentOutOfRangeException(nameof(size));
}
```

**Ожидаемый вывод:** тесты `Wrong_page_number_is_rejected` и
`Wrong_page_size_is_rejected` проходят, то есть исключение действительно
бросается. Их код появится в шаге 6; до него проверьте отказ вручную.

```bash
dotnet run --project src/CatalogQuery 2>&1 | grep -c "стр."
```

Команда должна напечатать `2` — две страницы по одному товару.

**Проверка:** вызов `Page(null, 0, 10)` и `Page(null, 1, 51)` дают
`ArgumentOutOfRangeException`, а не пустой список.

**Скриншот:** `assets/screenshots/4-p12/step-02.png` — фактический прогон тестов,
где эти проверки видны в числе пройденных.

**Если пошло не так:** если исключение не бросается, проверки стоят после
`Skip(page - 1)`, и отрицательное значение уже попало в запрос.

### Шаг 6. Покрыть страницы и поиск тестами

**Зачем:** тест проверяет то, что трудно увидеть глазами: страницы не
пересекаются, а поиск возвращает ожидаемое число строк.

**Выполните:** создайте проект тестов с провайдером `InMemory` и добавьте
проверки страниц.

```bash
dotnet new xunit -o tests/CatalogQuery.Tests -f net10.0
rm tests/CatalogQuery.Tests/UnitTest1.cs
dotnet add tests/CatalogQuery.Tests package \
    Microsoft.EntityFrameworkCore.InMemory --version 10.0.0
dotnet add tests/CatalogQuery.Tests reference src/CatalogQuery
dotnet sln Practice12.slnx add \
    tests/CatalogQuery.Tests/CatalogQuery.Tests.csproj
```

```csharp
using CatalogQuery;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CatalogQuery.Tests;

public class CatalogTests
{
    private static CatalogContext NewContext()
    {
        var options = new DbContextOptionsBuilder<CatalogContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        var context = new CatalogContext(options);
        context.Products.AddRange(
            new Product { Name = "Блокнот", Price = 150.00m },
            new Product { Name = "Ручка красная", Price = 52.00m },
            new Product { Name = "Тетрадь", Price = 89.00m },
            new Product { Name = "Ручка синяя", Price = 45.50m });
        context.SaveChanges();
        return context;
    }

    [Fact]
    public void Count_without_filter_returns_all_rows()
    {
        using CatalogContext context = NewContext();
        var catalog = new Catalog(context);

        Assert.Equal(4, catalog.Count());
    }

    [Fact]
    public void Search_filters_by_substring()
    {
        using CatalogContext context = NewContext();
        var catalog = new Catalog(context);

        Assert.Equal(2, catalog.Count("Ручка"));
    }

    [Fact]
    public void First_page_returns_cheapest_item()
    {
        using CatalogContext context = NewContext();
        var catalog = new Catalog(context);

        Product first = catalog.Page(null, 1, 1).Single();

        Assert.Equal("Ручка синяя", first.Name);
    }

    [Fact]
    public void Second_page_returns_next_item_by_price()
    {
        using CatalogContext context = NewContext();
        var catalog = new Catalog(context);

        Product second = catalog.Page(null, 2, 1).Single();

        Assert.Equal("Ручка красная", second.Name);
    }

    [Fact]
    public void Pages_do_not_intersect()
    {
        using CatalogContext context = NewContext();
        var catalog = new Catalog(context);

        var first = catalog.Page(null, 1, 2).Select(item => item.Id).ToList();
        var second = catalog.Page(null, 2, 2).Select(item => item.Id).ToList();

        Assert.Empty(first.Intersect(second));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Wrong_page_number_is_rejected(int page)
    {
        using CatalogContext context = NewContext();
        var catalog = new Catalog(context);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => catalog.Page(null, page, 10));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public void Wrong_page_size_is_rejected(int size)
    {
        using CatalogContext context = NewContext();
        var catalog = new Catalog(context);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => catalog.Page(null, 1, size));
    }
}
```


```bash
dotnet test Practice12.slnx --nologo -v q
```

**Ожидаемый вывод:**

```text
Passed!  - Failed:     0, Passed:     9, Skipped:     0, Total:     9,
Duration: 696 ms - CatalogQuery.Tests.dll (net10.0)
```

В консоли итог печатается одной строкой; здесь она перенесена для читаемости.

**Проверка:** девять тестов пройдены, ноль упавших; пересечение страниц пустое.

**Скриншот:**

![Фактический прогон: тесты каталога зелёные](assets/screenshots/4-p12/step-02.png)

На снимке виден фактический прогон `dotnet test` для решения практики.

**Если пошло не так:** предупреждение `NU1903` о транзитивной библиотеке
`SQLitePCLRaw` — это наблюдение о зависимости, а не ошибка вашего кода.

## Варианты заданий

Вариант задаёт каталог и поисковый запрос; контракт один: поиск по части
названия, сортировка по цене, страницы по `size` записей без пересечений.

| № | Предметная область и данные | Ожидаемый результат для данных варианта |
|---|---|---|
| 1 | Канцтовары: 4 товара, поиск «Ручка», страница 1 по 1 | `Ручка синяя` — 45.50 |
| 2 | Канцтовары: 4 товара, поиск «Ручка», страница 2 по 1 | `Ручка красная` — 52.00 |
| 3 | Аптека: 5 товаров, страница 1 по 2 | два самых дешёвых товара по возрастанию цены |
| 4 | Книги: 6 товаров, поиск «Тетрадь» | число найденных равно числу совпадений |
| 5 | Продукты: 8 товаров, страница 4 по 2 | две последние записи по возрастанию цены |
| 6 | Техника: 3 товара, страница 1 по 10 | все три товара, порядок по цене |
| 7 | Спорт: 7 товаров, поиск «Мяч» | все товары с этим словом в названии |
| 8 | Цветы: 9 товаров, страница 3 по 3 | записи с 7-й по 9-ю по цене |
| 9 | Мебель: 4 товара, поиск «Стол» | число найденных совпадает с числом совпадений |
| 10 | Обувь: 5 товаров, страница 1 по 5 | все пять товаров по возрастанию цены |
| 11 | Игрушки: 10 товаров, страница 2 по 4 | записи с 5-й по 8-ю по цене |
| 12 | Зоотовары: 6 товаров, поиск «Корм» | число найденных совпадает с числом совпадений |
| 13 | Стройматериалы: 12 товаров, страница 3 по 5 | записи с 11-й по 12-ю по цене |
| 14 | Автотовары: 4 товара, поиск «Масло» | число найденных совпадает с числом совпадений |
| 15 | Кафе: 8 товаров, страница 2 по 3 | записи с 4-й по 6-ю по цене |

Приёмочный критерий варианта: программа печатает число записей на странице, не
больше заданного `size`; страницы варианта не пересекаются по `Id`; порядок
соответствует сортировке по цене.

## Критерии оценки

| Критерий | Баллы |
|---|---|
| Решение собирается, программа запускается | 15 |
| Поиск по части названия через `Contains` в запросе | 20 |
| Сортировка по цене с `ThenBy` для равных значений | 20 |
| Страницы через `Skip` и `Take`, пересечений нет | 25 |
| Неверные `page` и `size` отклоняются | 20 |

## Контрольные вопросы

1. Почему `Where` и `Contains` выполняются в базе, а не в памяти?
2. Что произойдёт со страницами, если убрать `OrderBy`?
3. Почему `Skip` и `Take` ставят после сортировки?
4. Чем `OrderBy` отличается от `ThenBy`?
5. Почему поиск по кириллице в SQLite чувствителен к регистру?

## Требования к репозиторию

- Решение `Practice12.slnx` с проектами `src/CatalogQuery` и
  `tests/CatalogQuery.Tests`.
- README с командой запуска и номером варианта.
- Файл базы `catalog.db` в репозиторий не добавляется.

## Материалы

- [Запросы в EF Core](https://learn.microsoft.com/ru-ru/ef/core/querying/)
- [Настройка DbContext](https://learn.microsoft.com/ru-ru/ef/core/dbcontext-configuration/)
- [Веб-API ASP.NET Core](https://learn.microsoft.com/ru-ru/aspnet/core/web-api/)
- Эталон решения есть у преподавателя: `solutions/practice-12/`.
