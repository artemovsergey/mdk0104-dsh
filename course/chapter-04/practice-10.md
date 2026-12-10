---
id: "4-p10"
kind: practice
number: 16
title: "Конфигурирование базы данных"
hours: 2
prerequisites: ["4-p9"]
outcomes: ["ПК 1.2", "ПК 1.3"]
sources: [efcore-dbcontext, efcore-overview, efcore-migrations]
file: "course/chapter-04/practice-10.md"
planned: false
---

# Практическая работа 10. Конфигурирование базы данных

**Тема:** строка подключения, `DbContextOptions` и правила схемы в
`OnModelCreating`; программа учёта товаров, которая отклоняет плохие строки до
того, как они попадут в каталог.
**Аудитория:** группа ИБ-243, 3 курс, 5 семестр.
**Время:** 2 часа.
**Пререквизиты:** лекция 5 «Entity Framework Core. ORM для C#» — `DbContext`,
`DbSet<T>`, `EnsureCreated`, журнал SQL, правило «контекст живёт один запрос»;
практическая работа 9 — подход Code First.

## Цель работы

Собрать консольную программу учёта товаров, у которой схема базы описана явно:
обязательные поля, максимальная длина, индексы и точность цены заданы в одном
месте, строка подключения приходит снаружи, а каждая операция идёт в своём
контексте.

## Что должно получиться

К концу занятия в вашем репозитории лежит решение `Practice10.slnx` с проектами
`src/DbConfig` и `tests/DbConfig.Tests`; `dotnet test` завершается строкой
`Passed!` с восемью тестами, а программа печатает правила схемы, добавляет три
товара, отклоняет дубликат артикула и слишком длинное название и выводит каталог
по возрастанию цены.

## Теоретическая часть

Лекция 5 дала три вещи: класс-модель, класс `DbContext` с `DbSet<T>` и правило
«контекст живёт один запрос». Строку подключения лекция передавала прямо в
`UseSqlite`, и для одного примера этого хватало. В рабочем проекте так не
выходит: одна и та же модель должна открывать файл, базу в памяти для тестов и
серверную базу, а правила схемы должны быть записаны там, где их видят и
программа, и тест.

Второй пробел — ограничения. Класс `Product` говорит только о типах; из него не
видно, что артикул уникален, а название не длиннее ста символов. Эти правила
задают в `OnModelCreating` — методе контекста, который EF Core вызывает один раз
при построении модели. Четыре вызова закрывают почти весь список требований:
`IsRequired()` объявляет колонку обязательной, `HasMaxLength(n)` записывает предел
длины в метаданные, `HasIndex(p => p.Sku).IsUnique()` создаёт уникальный индекс,
`HasPrecision(10, 2)` фиксирует точность денежного поля.

Про SQLite нужно знать две вещи, иначе проверка обманет. Строковая колонка
объявляется как `TEXT`, поэтому длину база не проверяет: предел живёт в
метаданных модели и в константе, которую использует проверка в коде. Тип
`decimal` SQLite хранит как текст (в лекции это был `COLLATE EF_DECIMAL`), так что
точность тоже остаётся правилом модели, а не ограничением файла. Уникальность —
исключение: индекс создаётся в базе, и дубликат отклоняет она сама.

Журнал SQL включает `LogTo` в настройке контекста. Он показывает команды,
которые EF Core отправил: `CREATE TABLE` и `CREATE UNIQUE INDEX` при создании
схемы, `INSERT` с параметрами при записи строки. Без журнала не убедиться, что
настройки дошли до схемы, а не остались строчкой в коде.

## Пошаговая реализация

### Шаг 1. Создать решение, проект и подключить пакет EF Core

**Зачем:** программа и тесты живут в одном решении, а провайдер базы — это
пакет: без него типы `DbContext` и метод `UseSqlite` не компилируются.

**Выполните:**

```bash
dotnet new sln -n Practice10
dotnet new console -o src/DbConfig -f net10.0
dotnet sln Practice10.slnx add src/DbConfig/DbConfig.csproj
dotnet add src/DbConfig package Microsoft.EntityFrameworkCore.Sqlite \
    --version 10.0.0 --no-restore
dotnet restore
```

**Ожидаемый вывод:**

```text
The template "Solution File" was created successfully.
The template "Console App" was created successfully.
Project `src/DbConfig/DbConfig.csproj` added to the solution.
info : Adding PackageReference for package
'Microsoft.EntityFrameworkCore.Sqlite' into project
'src/DbConfig/DbConfig.csproj'.
warn : --no-restore|-n flag was used. No compatibility check will be done
and the added package reference will be unconditional.
info : PackageReference for package 'Microsoft.EntityFrameworkCore.Sqlite'
version '10.0.0' added to file
'src/DbConfig/DbConfig.csproj'.
  Restored src/DbConfig/DbConfig.csproj
(in 2.1 sec).
```

Длинные строки в блоке перенесены, чтобы не выходить за 80 знаков; путь к
проекту на вашей машине будет другим. Ключ `--no-restore` оставляет добавление
пакета без проверки совместимости, поэтому следом идёт отдельный `restore`.

**Проверка:** команда `dotnet build src/DbConfig --nologo` печатает
`Build succeeded.` и `0 Error(s)`, а в файле `src/DbConfig/DbConfig.csproj`
появился элемент `PackageReference` для пакета
`Microsoft.EntityFrameworkCore.Sqlite` версии `10.0.0`.

**Скриншот:**

![Фактический прогон: сборка проекта после подключения пакета EF Core](assets/screenshots/4-p10/step-01.png)

На снимке фактический вывод `dotnet build` после подключения пакета: сборка
прошла, ошибок нет, предупреждений нет.

**Если пошло не так:** `NU1101: Unable to find package` означает, что нет сети
или запрошена версия, которой нет в источнике; `NETSDK1045` — что установленный
SDK старее платформы `net10.0`. Ключ `--version` обязателен: без него
восстанавливается последняя версия, и поведение меняется от машины к машине.
Предупреждение `NU1903` про пакет `SQLitePCLRaw` — это отчёт аудита NuGet о
версии, которую тянет EF Core 10.0.0; сборку оно не останавливает, а в рабочем
проекте такой пакет обновляют до исправленной версии.

### Шаг 2. Описать модель и правила схемы в OnModelCreating

**Зачем:** правила «сколько символов, обязательно ли поле, что уникально» нужны
в одном месте. Если они разойдутся между классом, базой и проверкой в коде,
программа начнёт отклонять хорошие строки или принимать плохие.

**Выполните:** создайте `src/DbConfig/Product.cs`.

```csharp
namespace DbConfig;

public class Product
{
    public int Id { get; set; }

    public string Sku { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public int Quantity { get; set; }
}
```

**Выполните:** создайте `src/DbConfig/ShopContext.cs` с правилами схемы.

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DbConfig;

public class ShopContext : DbContext
{
    public const int SkuMaxLength = 12;
    public const int NameMaxLength = 100;
    public const int CategoryMaxLength = 40;

    public ShopContext(DbContextOptions<ShopContext> options)
        : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        EntityTypeBuilder<Product> product = model.Entity<Product>();
        product.ToTable("Products");

        product.Property(p => p.Sku)
            .IsRequired()
            .HasMaxLength(SkuMaxLength);
        product.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(NameMaxLength);
        product.Property(p => p.Category)
            .IsRequired()
            .HasMaxLength(CategoryMaxLength);
        product.Property(p => p.Price)
            .HasPrecision(10, 2);

        product.HasIndex(p => p.Sku)
            .IsUnique()
            .HasDatabaseName("IX_Products_Sku");
        product.HasIndex(p => p.Name)
            .HasDatabaseName("IX_Products_Name");
    }
}
```

Разбор по строкам: `IsRequired()` превращает колонку в `NOT NULL`;
`HasMaxLength` пишет предел в метаданные, а не в файл базы; `HasIndex` с
`IsUnique()` даёт команду `CREATE UNIQUE INDEX`, и дубликат артикула отклонит
база; `HasPrecision(10, 2)` означает десять значащих цифр и два знака
после запятой. Константы `SkuMaxLength` и `NameMaxLength` объявлены публичными
не для красоты: проверка в шаге 6 возьмёт предел оттуда, и число будет ровно
одно.

Тонкость про `IsRequired()`. Проект собран с включённым режимом `Nullable`, а
свойство `Name` объявлено как `string`, а не `string?`; такое свойство EF Core
считает обязательным и без явного вызова. Явный вызов нужен по двум причинам:
правило видно в `OnModelCreating`, где его ищут, и оно сохранится, если режим
`Nullable` в проекте выключат.

**Ожидаемый вывод:** после добавления двух файлов проект собирается, и
`dotnet build src/DbConfig --nologo` печатает:

```text
Build succeeded.
    2 Warning(s)
    0 Error(s)
```

Два предупреждения — `NU1903` об уязвимости транзитивной библиотеки
`SQLitePCLRaw`; на код практики они не влияют, но скрывать их не нужно: это
наблюдение о зависимости.

**Проверка:** в выводе сборки ноль ошибок; файл `src/DbConfig/ShopContext.cs`
содержит `OnModelCreating` с четырьмя вызовами настройки и двумя индексами,
модель `Product` — шесть свойств, включая `decimal Price`.

**Скриншот:** `assets/screenshots/4-p10/step-03.png` — правила модели видно
только после создания базы, поэтому снимок относится к шагу 3: до него
проверить конфигурацию нечем.

**Если пошло не так:** `CS0246` про тип `DbContext` — не выполнен
`dotnet restore` после подключения пакета; `CS0115` про `OnModelCreating` — в
сигнатуре потерян модификатор `override`; `CS0246` про `EntityTypeBuilder` — нет
строки `using Microsoft.EntityFrameworkCore.Metadata.Builders;`.

### Шаг 3. Собрать DbContextOptions и создать базу по модели

**Зачем:** контекст не знает, к какой базе подключаться, и не должен знать:
строку подключения передают снаружи, чтобы одна модель работала и с файлом, и с
базой в памяти в тестах.

**Выполните:** создайте `src/DbConfig/ShopOptions.cs`.

```csharp
using Microsoft.EntityFrameworkCore;

namespace DbConfig;

public static class ShopOptions
{
    public static DbContextOptions<ShopContext> ForFile(string path)
    {
        DbContextOptionsBuilder<ShopContext> builder = new();
        builder.UseSqlite($"Data Source={path}");
        return builder.Options;
    }
}
```

**Выполните:** создайте `src/DbConfig/ModelReport.cs` — он читает настройки
обратно из построенной модели.

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace DbConfig;

public static class ModelReport
{
    public static IReadOnlyList<string> Describe(IModel model)
    {
        IEntityType entity = model.FindEntityType(typeof(Product))
            ?? throw new InvalidOperationException("в модели нет Product");

        List<string> lines = new() { $"таблица: {entity.GetTableName()}" };
        foreach (IProperty property in entity.GetProperties())
        {
            lines.Add(DescribeProperty(property));
        }

        foreach (IIndex index in entity.GetIndexes())
        {
            string columns = string.Join(", ",
                index.Properties.Select(p => p.Name));
            string kind = index.IsUnique ? "уникальный" : "поисковый";
            lines.Add($"{kind} индекс: {columns}");
        }

        return lines;
    }

    private static string DescribeProperty(IProperty property)
    {
        List<string> parts = new()
        {
            property.Name,
            property.GetColumnType(),
            property.IsNullable ? "необязательное" : "обязательное",
        };

        if (property.GetMaxLength() is int length)
        {
            parts.Add($"длина {length}");
        }

        if (property.GetPrecision() is int precision)
        {
            parts.Add($"точность {precision},{property.GetScale() ?? 0}");
        }

        return string.Join(", ", parts);
    }
}
```

**Выполните:** замените `src/DbConfig/Program.cs`.

```csharp
using DbConfig;
using Microsoft.EntityFrameworkCore;

Console.OutputEncoding = System.Text.Encoding.UTF8;

string databasePath = Path.Combine(AppContext.BaseDirectory, "shop.db");
File.Delete(databasePath);

DbContextOptions<ShopContext> options = ShopOptions.ForFile(databasePath);
using ShopContext schemaSource = new(options);
schemaSource.Database.EnsureCreated();
foreach (string line in ModelReport.Describe(schemaSource.Model))
{
    Console.WriteLine(line);
}
```

```bash
dotnet run --project src/DbConfig
```

**Ожидаемый вывод:**

```text
таблица: Products
Id, INTEGER, обязательное
Category, TEXT, обязательное, длина 40
Name, TEXT, обязательное, длина 100
Price, TEXT, обязательное, точность 10,2
Quantity, INTEGER, обязательное
Sku, TEXT, обязательное, длина 12
поисковый индекс: Name
уникальный индекс: Sku
```

**Проверка:** в выводе девять строк, числа `12`, `40`, `100` и `10,2` совпадают
с константами и `HasPrecision` в `ShopContext`, а в каталоге сборки
(`src/DbConfig/bin/Debug/net10.0`) появился файл `shop.db`.

**Скриншот:**

![Фактический прогон: правила схемы, прочитанные из модели](assets/screenshots/4-p10/step-03.png)

На снимке фактический запуск программы: таблица `Products`, шесть колонок с
длинами и точностью, два индекса. Значения взяты из модели, а не из кода
программы.

**Если пошло не так:** исключение с текстом «в модели нет Product» — в
контексте нет свойства `DbSet<Product>`; `SqliteException` с сообщением
`unable to open database file` — каталога сборки нет, запустите `dotnet build`
перед `dotnet run`; пустой список строк — `EnsureCreated` вызван, но модель
построена от другого контекста.

### Шаг 4. Включить журнал SQL через LogTo

**Зачем:** журнал показывает, что настройки шага 2 дошли до схемы. Без него
`HasPrecision` и `HasMaxLength` остаются обещанием в коде, которое никто не
проверил.

**Выполните:** добавьте журнал в `src/DbConfig/ShopOptions.cs`.

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;

namespace DbConfig;

public static class ShopOptions
{
    public static DbContextOptions<ShopContext> ForFile(
        string path, Action<string>? journal = null)
    {
        DbContextOptionsBuilder<ShopContext> builder = new();
        builder.UseSqlite($"Data Source={path}");
        if (journal is not null)
        {
            builder.LogTo(
                journal,
                new[] { RelationalEventId.CommandExecuted },
                LogLevel.Information);
        }

        return builder.Options;
    }
}
```

**Выполните:** добавьте в `Program.cs` переключатель журнала и передайте ему
вывод консоли.

```csharp
bool showSql = args.Contains("--sql");
DbContextOptions<ShopContext> options = ShopOptions.ForFile(
    databasePath, showSql ? Console.WriteLine : null);
```

```bash
dotnet run --project src/DbConfig -- --sql
```

**Ожидаемый вывод:** в журнале сначала идут команды создания схемы, потом
`INSERT` при записи образца. Ниже
строки из фактического прогона; отметки времени и строки шире 80 знаков в блок
не вошли.

```text
      CREATE UNIQUE INDEX "IX_Products_Sku" ON "Products" ("Sku");
```

```text
      INSERT INTO "Products" ("Category", "Name", "Price", "Quantity", "Sku")
      VALUES (@p0, @p1, @p2, @p3, @p4)
      RETURNING "Id";
```

Первый блок подтверждает: `IsUnique()` превратился в команду базы. Второй
показывает, что значения уходят параметрами `@p0`–`@p4`, а не склейкой строки
запроса. Перед ними в журнале стоит `CREATE TABLE "Products"` с колонками
`NOT NULL` — так `IsRequired()` стал ограничением файла.

**Проверка:** в выводе есть `CREATE TABLE "Products"`,
`CREATE UNIQUE INDEX "IX_Products_Sku"` и `VALUES (@p0, @p1, @p2, @p3, @p4)`;
без ключа `--sql` тех же строк в консоли нет.

**Скриншот:**

![Фактический прогон: журнал SQL показывает создание схемы](assets/screenshots/4-p10/step-04.png)

На снимке фактический запуск с ключом `--sql`: объявление таблицы `Products` и
шесть колонок с `NOT NULL`. Строка `CREATE UNIQUE INDEX` идёт следующей командой
журнала.

**Если пошло не так:** журнал пуст — в вызов `ShopOptions.ForFile` передан
`null` вместо `Console.WriteLine`; в журнале нет `INSERT` — изменения не
отправлены, потому что `SaveChanges` в этом шаге ещё не вызывается; строки идут
без SQL — вместо `RelationalEventId.CommandExecuted` выбран другой фильтр
событий.

### Шаг 5. Выполнять каждую операцию в отдельном контексте

**Зачем:** в лекции правило звучит так: контекст живёт один запрос или один
вызов. Общий контекст на всю программу копит отслеживаемые объекты и ломается
при параллельных вызовах, поэтому операции складывают в класс, где каждый метод
открывает свой контекст.

**Выполните:** создайте `src/DbConfig/ProductStore.cs`.

```csharp
using Microsoft.EntityFrameworkCore;

namespace DbConfig;

public sealed class ProductStore
{
    private readonly DbContextOptions<ShopContext> _options;

    public ProductStore(DbContextOptions<ShopContext> options)
    {
        _options = options;
    }

    public void Add(Product product)
    {
        using ShopContext db = new(_options);
        db.Products.Add(product);
        db.SaveChanges();
    }

    public IReadOnlyList<Product> All()
    {
        using ShopContext db = new(_options);
        return db.Products
            .OrderBy(p => p.Price)
            .ThenBy(p => p.Sku)
            .ToList();
    }

    public int Count()
    {
        using ShopContext db = new(_options);
        return db.Products.Count();
    }
}
```

**Выполните:** добавьте в конец `Program.cs` наполнение каталога и его вывод.

```csharp
ProductStore store = new(options);
foreach (Product product in Batch())
{
    store.Add(product);
}

Console.WriteLine($"в каталоге: {store.Count()}");
foreach (Product product in store.All())
{
    Console.WriteLine(
        $"#{product.Id} {product.Sku} {product.Name} {product.Price:0.00}");
}

static Product[] Batch()
{
    return new[]
    {
        Row("SKU-1001", "Ручка шариковая", "Канцтовары", 45.50m, 120),
        Row("SKU-1002", "Тетрадь 48 листов", "Канцтовары", 89.00m, 60),
        Row("SKU-1003", "Калькулятор", "Техника", 1250.00m, 7),
    };
}

static Product Row(string sku, string name, string category,
    decimal price, int quantity)
{
    return new Product
    {
        Sku = sku,
        Name = name,
        Category = category,
        Price = price,
        Quantity = quantity,
    };
}
```

```bash
dotnet run --project src/DbConfig
```

**Ожидаемый вывод:** в блоке последние четыре строки прогона, перед ними идут
правила схемы из шага 3.

```text
в каталоге: 3
#1 SKU-1001 Ручка шариковая 45.50
#2 SKU-1002 Тетрадь 48 листов 89.00
#3 SKU-1003 Калькулятор 1250.00
```

**Проверка:** число `3` совпадает с числом вызовов `Add`; идентификаторы `#1`–`#3`
проставила база, значит `SaveChanges` прошёл; `All()` сортирует по цене, поэтому
калькулятор оказался последним.

**Скриншот:**

![Фактический прогон: каталог из трёх товаров](assets/screenshots/4-p10/step-05.png)

На снимке фактический запуск: последние четыре строки — число товаров в каталоге
и три позиции по возрастанию цены. Строка «добавлено» появится в шаге 6.

**Если пошло не так:** `в каталоге: 0` — в `Add` нет `SaveChanges`, и изменения
остаются в контексте, который тут же закрывается; `SQLite Error 1` про
отсутствующую таблицу `Products` — база создана другим файлом, проверьте, что оба
места берут путь из одной переменной.

### Шаг 6. Проверить ограничения схемы на живых данных

**Зачем:** ограничения нужны не в теории. Плохая строка из формы или файла не
должна попадать в каталог, а сообщение об отказе должно объяснять, что не так.

**Выполните:** создайте `src/DbConfig/ProductRules.cs`.

```csharp
using static DbConfig.ShopContext;

namespace DbConfig;

public static class ProductRules
{
    public static bool IsValid(Product product, out string error)
    {
        error = string.Empty;
        if (string.IsNullOrWhiteSpace(product.Sku))
        {
            error = "артикул не заполнен";
            return false;
        }

        if (product.Sku.Length > SkuMaxLength)
        {
            error = $"артикул длиннее {SkuMaxLength} символов";
            return false;
        }

        if (string.IsNullOrWhiteSpace(product.Name))
        {
            error = "название не заполнено";
            return false;
        }

        if (product.Name.Length > NameMaxLength)
        {
            error = $"название длиннее {NameMaxLength} символов";
            return false;
        }

        if (string.IsNullOrWhiteSpace(product.Category))
        {
            error = "категория не заполнена";
            return false;
        }

        if (product.Category.Length > CategoryMaxLength)
        {
            error = $"категория длиннее {CategoryMaxLength} символов";
            return false;
        }

        if (product.Price < 0m)
        {
            error = "цена отрицательная";
            return false;
        }

        return true;
    }
}
```

Директива `using static DbConfig.ShopContext;` подтягивает константы контекста,
поэтому в проверке стоит `NameMaxLength`, а не длинное
`ShopContext.NameMaxLength`. Предел длины по-прежнему объявлен один раз, в
модели.

**Выполните:** замените в `Program.cs` цикл наполнения на проверку с обработкой
ошибки базы.

```csharp
foreach (Product product in Batch())
{
    AddOrReport(store, product);
}

static void AddOrReport(ProductStore store, Product product)
{
    if (!ProductRules.IsValid(product, out string problem))
    {
        Console.WriteLine($"отклонено: {problem}");
        return;
    }

    try
    {
        store.Add(product);
        Console.WriteLine($"добавлено: {product.Sku}");
    }
    catch (DbUpdateException failure)
    {
        Exception? inner = failure.InnerException;
        string reason = inner?.Message ?? failure.Message;
        Console.WriteLine($"отклонено базой: {reason}");
    }
}
```

**Выполните:** добавьте в `Batch()` две испорченные строки: повтор артикула и
название из 120 символов.

```csharp
        Row("SKU-1001", "Ручка гелевая", "Канцтовары", 65.00m, 40),
        Row("SKU-1004", new string('Я', 120), "Канцтовары", 10.00m, 5),
```

```bash
dotnet run --project src/DbConfig
```

**Ожидаемый вывод:** две строки отказа из середины прогона.

```text
отклонено базой: SQLite Error 19: 'UNIQUE constraint failed: Products.Sku'.
отклонено: название длиннее 100 символов
```

**Проверка:** дубликат артикула остановила база через уникальный индекс
(`UNIQUE constraint failed`), длинное название отсекла проверка `ProductRules`
до обращения к базе; в каталоге по-прежнему три товара, а не пять.

**Скриншот:**

![Фактический прогон: база и проверка отклонили две строки](assets/screenshots/4-p10/step-06.png)

На снимке фактический запуск: две строки отказа. Дубликат артикула остановила
база, длинное название — проверка до обращения к ней.

**Если пошло не так:** `Unhandled exception: DbUpdateException` — вызов
`store.Add` не обёрнут в `try`/`catch`; длинное название попало в каталог —
проверка сравнивает длину со своим числом, а не с `NameMaxLength`;
сообщение базы обрезано до `DbUpdateException`, потому что печатается
`Message` внешнего исключения, а причина лежит в `InnerException`.

### Шаг 7. Закрепить конфигурацию тестами

**Зачем:** тест на метаданные падает, если кто-то уберёт `IsRequired` или
`HasMaxLength`. Без теста правило исчезнет молча: программа продолжит работать,
а данные станут другими.

**Выполните:** создайте проект тестов и свяжите его с программой.

```bash
dotnet new xunit -o tests/DbConfig.Tests -f net10.0
dotnet add tests/DbConfig.Tests reference src/DbConfig
dotnet sln Practice10.slnx add \
    tests/DbConfig.Tests/DbConfig.Tests.csproj
```

**Ожидаемый вывод:**

```text
The template "xUnit Test Project" was created successfully.
Project `tests/DbConfig.Tests/DbConfig.Tests.csproj` added to the
solution.
```

Команда `dotnet add tests/DbConfig.Tests reference src/DbConfig` между этими
двумя строками печатает сообщение о добавленной ссылке на проект `src/DbConfig`.
Последняя строка в консоли выводится целиком; в блоке она перенесена, чтобы не
выходить за 80 знаков.

**Выполните:** удалите `tests/DbConfig.Tests/UnitTest1.cs` и создайте
`tests/DbConfig.Tests/TestDatabase.cs` — база в памяти на каждый тест.

```csharp
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DbConfig.Tests;

public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;

    public TestDatabase()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        Options = new DbContextOptionsBuilder<ShopContext>()
            .UseSqlite(_connection)
            .Options;

        using ShopContext db = NewContext();
        db.Database.EnsureCreated();
    }

    public DbContextOptions<ShopContext> Options { get; }

    public ShopContext NewContext()
    {
        return new ShopContext(Options);
    }

    public void Dispose()
    {
        _connection.Dispose();
    }

    public static Product Row(string sku = "SKU-1001",
        string name = "Ручка шариковая", decimal price = 45.50m)
    {
        return new Product
        {
            Sku = sku,
            Name = name,
            Category = "Канцтовары",
            Price = price,
            Quantity = 10,
        };
    }
}
```

Соединение открывается один раз: база `Data Source=:memory:` живёт, пока открыто
соединение, и закрывается вместе с ним. Поэтому тест получает и схему, и данные
без файла на диске.

**Выполните:** добавьте три файла проверок.

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace DbConfig.Tests;

public class ModelConfigTests
{
    [Fact]
    public void Name_is_required_and_limited_to_hundred_chars()
    {
        using TestDatabase database = new();
        using ShopContext db = database.NewContext();
        IProperty name = Property(db, nameof(Product.Name));

        Assert.False(name.IsNullable);
        Assert.Equal(100, name.GetMaxLength());
    }

    [Fact]
    public void Sku_has_unique_index()
    {
        using TestDatabase database = new();
        using ShopContext db = database.NewContext();
        IIndex index = db.Model
            .FindEntityType(typeof(Product))!
            .GetIndexes()
            .Single(i => i.Properties.Single().Name == nameof(Product.Sku));

        Assert.True(index.IsUnique);
        Assert.Equal("IX_Products_Sku", index.GetDatabaseName());
    }

    [Fact]
    public void Price_has_precision_ten_and_scale_two()
    {
        using TestDatabase database = new();
        using ShopContext db = database.NewContext();
        IProperty price = Property(db, nameof(Product.Price));

        Assert.Equal(10, price.GetPrecision());
        Assert.Equal(2, price.GetScale());
    }

    private static IProperty Property(ShopContext db, string name)
    {
        return db.Model
            .FindEntityType(typeof(Product))!
            .FindProperty(name)!;
    }
}
```

```csharp
using Microsoft.EntityFrameworkCore;

namespace DbConfig.Tests;

public class StoreTests
{
    [Fact]
    public void Row_saved_in_one_context_is_visible_in_another()
    {
        using TestDatabase database = new();
        ProductStore writer = new(database.Options);
        writer.Add(TestDatabase.Row());

        ProductStore reader = new(database.Options);
        IReadOnlyList<Product> rows = reader.All();

        Assert.Single(rows);
        Assert.Equal("SKU-1001", rows[0].Sku);
        Assert.Equal(45.50m, rows[0].Price);
    }

    [Fact]
    public void Catalog_is_sorted_by_price()
    {
        using TestDatabase database = new();
        ProductStore store = new(database.Options);
        store.Add(TestDatabase.Row("SKU-1002", "Тетрадь", 89.00m));
        store.Add(TestDatabase.Row("SKU-1001", "Ручка", 45.50m));

        IReadOnlyList<Product> rows = store.All();

        Assert.Equal(new[] { "SKU-1001", "SKU-1002" },
            rows.Select(p => p.Sku).ToArray());
    }

    [Fact]
    public void Duplicate_sku_is_rejected_by_database()
    {
        using TestDatabase database = new();
        ProductStore store = new(database.Options);
        store.Add(TestDatabase.Row("SKU-1001"));

        DbUpdateException failure = Assert.Throws<DbUpdateException>(
            () => store.Add(TestDatabase.Row("SKU-1001", "Ручка гелевая")));

        Assert.Contains("UNIQUE constraint failed",
            failure.InnerException!.Message);
        Assert.Equal(1, store.Count());
    }
}
```

```csharp
namespace DbConfig.Tests;

public class RulesTests
{
    [Fact]
    public void Long_name_is_rejected()
    {
        Product product = TestDatabase.Row(name: new string('Я', 101));

        bool valid = ProductRules.IsValid(product, out string error);

        Assert.False(valid);
        Assert.Equal("название длиннее 100 символов", error);
    }

    [Fact]
    public void Negative_price_is_rejected()
    {
        Product product = TestDatabase.Row(price: -1m);

        bool valid = ProductRules.IsValid(product, out string error);

        Assert.False(valid);
        Assert.Equal("цена отрицательная", error);
    }
}
```

```bash
dotnet test Practice10.slnx --nologo -v q
```

**Ожидаемый вывод:**

```text
Passed!  - Failed:     0, Passed:     8, Skipped:     0, Total:     8,
Duration: 3 s - DbConfig.Tests.dll (net10.0)
```

В консоли итоговая строка печатается одной строкой; здесь она перенесена, чтобы
не выходить за 80 знаков.

**Проверка:** в строке `Passed!` стоит `Failed: 0` и `Passed: 8`, код возврата
команды равен нулю (это видно по `echo $?` сразу после `dotnet test`). Затем
уберите `IsUnique()` из `OnModelCreating` и прогоните тесты снова: тест
`Sku_has_unique_index` станет красным.

**Скриншот:**

![Фактический прогон: восемь тестов конфигурации зелёные](assets/screenshots/4-p10/step-07.png)

На снимке фактический вывод `dotnet test` для решения практики: одна тестовая
сборка, восемь пройденных тестов, ноль упавших.

**Если пошло не так:** `CS0246` про тип `ShopContext` — не выполнен
`dotnet add tests/DbConfig.Tests reference src/DbConfig`, и проект тестов не
видит программу; красный тест `Name_is_required_and_limited_to_hundred_chars` —
в модели другой предел длины, например `HasMaxLength(50)` вместо `100`; красный
тест `Price_has_precision_ten_and_scale_two` — из `OnModelCreating` пропал
`HasPrecision(10, 2)`; `CS8618` про ненулевое свойство — в `Product` забыт
инициализатор `= string.Empty`.

## Варианты заданий

Контракт во всех вариантах один: та же модель, те же четыре правила схемы и та же
проверка в коде. Вариант задаёт четыре товара своей предметной области, один из
которых нарушает правило: повтор артикула, пустое название, артикул длиннее
12 символов или отрицательная цена. Ожидаемый результат — число товаров в
каталоге и их цены по возрастанию.

| № | Данные и предметная область | Ожидаемый результат для данных варианта |
|---|---|---|
| 1 | Канцтовары: SKU-1001 Ручка 45.50, SKU-1002 Тетрадь 89.00, SKU-1003 Калькулятор 1250.00, повтор SKU-1001 Ручка гелевая 65.00 | в каталоге 3, цены 45.50, 89.00, 1250.00 |
| 2 | Аптека: APT-01 Бинт 32.90, APT-02 Аспирин 156.40, APT-03 Тонометр 2890.00, повтор APT-03 Грелка 410.00 | в каталоге 3, цены 32.90, 156.40, 2890.00 |
| 3 | Кофейня: KOF-01 Эспрессо 120.00, KOF-02 Капучино 180.50, KOF-03 Зерна 899.00, SKU-04 с пустым названием 250.00 | в каталоге 3, цены 120.00, 180.50, 899.00 |
| 4 | Автосервис: AVT-01 Фильтр 780.00, AVT-02 Колодки 3400.00, AVT-03 Масло 2750.50, AVT-04 Антифриз с ценой -300.00 | в каталоге 3, цены 780.00, 2750.50, 3400.00 |
| 5 | Книжный магазин: KN-01 Букварь 520.00, KN-02 Сборник 740.00, KN-03 Атлас 1180.00, артикул KN-0000000004 с ценой 300.00 | в каталоге 3, цены 520.00, 740.00, 1180.00 |
| 6 | Спорттовары: SP-01 Скакалка 390.00, SP-02 Гантель 620.00, SP-03 Коврик 1450.00, повтор SP-02 Гантель 2 кг 980.00 | в каталоге 3, цены 390.00, 620.00, 1450.00 |
| 7 | Электроника: EL-01 Кабель 250.00, EL-02 Мышь 1290.00, EL-03 Клавиатура 3490.00, EL-04 с пустым названием 1990.00 | в каталоге 3, цены 250.00, 1290.00, 3490.00 |
| 8 | Зоомагазин: ZOO-01 Корм 450.00, ZOO-02 Поводок 690.00, ZOO-03 Переноска 2100.00, ZOO-04 Игрушка с ценой -150.00 | в каталоге 3, цены 450.00, 690.00, 2100.00 |
| 9 | Цветочный: FL-01 Роза 190.00, FL-02 Тюльпан 120.00, FL-03 Букет 2400.00, повтор FL-02 Тюльпан белый 130.00 | в каталоге 3, цены 120.00, 190.00, 2400.00 |
| 10 | Стройматериалы: STR-01 Грунтовка 560.00, STR-02 Шпаклевка 780.00, STR-03 Краска 3200.00, артикул STR-000000001 с ценой 400.00 | в каталоге 3, цены 560.00, 780.00, 3200.00 |
| 11 | Билетная касса: TIK-01 Партер 3500.00, TIK-02 Балкон 1800.00, TIK-03 Ложа 7600.00, TIK-04 с пустым названием 2200.00 | в каталоге 3, цены 1800.00, 3500.00, 7600.00 |
| 12 | Химчистка: HIM-01 Пальто 1200.00, HIM-02 Куртка 900.00, HIM-03 Ковер 2400.00, HIM-04 Плед с ценой -100.00 | в каталоге 3, цены 900.00, 1200.00, 2400.00 |
| 13 | Прокат велосипедов: VEL-01 Горный 600.00, VEL-02 Городской 450.00, VEL-03 Детский 300.00, повтор VEL-01 Горный 2 650.00 | в каталоге 3, цены 300.00, 450.00, 600.00 |
| 14 | Доставка продуктов: DOS-01 Молоко 89.90, DOS-02 Хлеб 45.00, DOS-03 Сыр 420.00, артикул DOS-000000001 с ценой 130.00 | в каталоге 3, цены 45.00, 89.90, 420.00 |
| 15 | Ремонт техники: REM-01 Диагностика 500.00, REM-02 Замена экрана 4500.00, REM-03 Чистка 1500.00, повтор REM-03 Чистка 2 1200.00 | в каталоге 3, цены 500.00, 1500.00, 4500.00 |

Приёмочный критерий варианта: программа, запущенная на данных своего варианта,
печатает три строки `добавлено`, одну строку `отклонено`, каталог из трёх
товаров с ценами из столбца «Ожидаемый результат», а `dotnet test` по решению
остаётся зелёным.

## Критерии оценки

| Критерий | Баллы |
|---|---|
| Решение собирается, программа печатает правила схемы и каталог | 15 |
| Строка подключения и `DbContextOptions` собраны в `ShopOptions`, контекст получает их в конструкторе | 15 |
| В `OnModelCreating` заданы обязательность, максимальная длина, два индекса и точность `decimal` | 20 |
| Журнал SQL включается через `LogTo` и показывает создание схемы | 10 |
| Каждая операция выполняется в своём контексте | 15 |
| Ограничения проверены на данных: дубликат артикула и длинное название отклонены | 15 |
| Тесты конфигурации добавлены, `dotnet test` зелёный | 10 |

## Контрольные вопросы

1. Где задаётся строка подключения и почему её не пишут внутри класса
   `ShopContext`?
2. Почему для цены выбрано `HasPrecision(10, 2)`, а тип `double` в модели не
   подошёл бы?
3. Что произойдёт, если убрать `IsRequired()` у свойства `Name`, и заметит ли это
   SQLite?
4. Зачем нужен `HasIndex(p => p.Sku).IsUnique()`, если проверка `ProductRules`
   уже смотрит артикул?
5. Почему `ProductStore` создаёт контекст в каждом методе, а не хранит одно поле
   `ShopContext`?

## Требования к репозиторию

- Проекты `src/DbConfig` и `tests/DbConfig.Tests` в решении `Practice10.slnx`.
- `dotnet build` и `dotnet test` проходят без ошибок.
- В `README.md` указаны номер варианта, команда запуска и команда прогона тестов.
- Файл базы `shop.db` не попадает в репозиторий: он лежит в каталоге сборки.

## Материалы

- [Настройка DbContext](https://learn.microsoft.com/ru-ru/ef/core/dbcontext-configuration/)
  — строка подключения, `DbContextOptions`, `LogTo`.
- [Обзор Entity Framework Core](https://learn.microsoft.com/ru-ru/ef/core/)
  — модель, контекст, построение схемы.
- [Миграции в EF Core](https://learn.microsoft.com/ru-ru/ef/core/managing-schemas/migrations/)
  — что делать со схемой, когда модель меняется.
- Эталон решения есть у преподавателя: `solutions/practice-10/`.
