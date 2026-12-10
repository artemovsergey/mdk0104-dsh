---
id: "4-p11"
kind: practice
number: 17
title: "Разработка REST API"
hours: 2
prerequisites: ["4-p10"]
outcomes: ["ПК 1.2", "ОК 2"]
sources: [efcore-dbcontext, efcore-querying, aspnet-web-api]
file: "course/chapter-04/practice-11.md"
planned: false
---

# Практическая работа 11. Разработка REST API

**Тема:** минимальный API ASP.NET Core поверх EF Core: чтение списка заказов,
создание записи, коды ответов и проверка полей.
**Аудитория:** группа ИБ-243, 3 курс, 5 семестр.
**Время:** 2 часа.
**Пререквизиты:** лекция 5 «Entity Framework Core. ORM для C#» — разделы 2, 3,
6: модель, контекст, `EnsureCreated`, минимальный API; практика 10
«Конфигурирование базы данных» — подключение базы и регистрация контекста.

## Цель работы

Собрать сервис учёта заказов: адрес `/api/orders` отдаёт список из базы, тот же
адрес принимает новый заказ, проверяет поля и отвечает кодом 201 или 400.
Наружу уходит DTO, а не класс модели базы.

## Что должно получиться

К концу занятия в вашем репозитории лежит решение `Practice11.slnx` с проектами
`src/OrdersApi` и `tests/OrdersApi.Tests`. Сервис отвечает на запрос списком
заказов в JSON, создаёт заказ по `POST` и отказывает в создании, если номер,
заказчик или сумма не годятся. Команда `dotnet test` завершается зелёным:
тринадцать тестов проверяют разбор запроса, коды ответов и сохранение строки в
базу.

## Теоретическая часть

Минимальный API описывает обработчик HTTP одной строкой: `MapGet` читает,
`MapPost` создаёт. Контекст базы попадает в обработчик параметром, потому что
зарегистрирован в `builder.Services` вызовом `AddDbContext` (лекция 5, раздел
6). Схему учебной базы создаёт `EnsureCreated` (раздел 3). Журнал SQL, который
EF Core печатает при старте, показывает таблицу, построенную по вашей модели
(раздел 5).

Код ответа — трёхзначное число в первой строке HTTP-ответа. 200 значит «всё
хорошо, вот данные», 201 — «создано, адрес записи в заголовке `Location`»,
400 — «в запросе ошибка, вот какая». Клиент различает успех и отказ по коду,
поэтому код — часть контракта, а не украшение ответа.

DTO (data transfer object) — класс только для обмена с клиентом. Модель базы
меняется по своим причинам, формат ответа — по своим, и отдельный класс не даёт
одной правке тянуть за собой другую (лекция 5, раздел 6, последний абзац).

## Пошаговая реализация

### Шаг 1. Создать решение и проект сервиса

**Зачем:** сервис и тесты живут в разных проектах одного решения, чтобы одна
команда собирала и проверяла всё сразу.

**Выполните:**

```bash
dotnet new sln -n Practice11
dotnet new console -o src/OrdersApi -f net10.0
dotnet sln Practice11.slnx add src/OrdersApi/OrdersApi.csproj
```

**Ожидаемый вывод:**

```text
The template "Solution File" was created successfully.
The template "Console App" was created successfully.
Project `src/OrdersApi/OrdersApi.csproj` added to the solution.
```

Шаблон печатает ещё строки о восстановлении пакетов; в блоке оставлены только
сообщения о созданных файлах.

**Выполните:** откройте `src/OrdersApi/OrdersApi.csproj` и добавьте два
`ItemGroup` после блока `PropertyGroup`.

```xml
  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
  </ItemGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.EntityFrameworkCore.Sqlite"
                      Version="10.0.0" />
  </ItemGroup>
```

`FrameworkReference` подключает веб-часть платформы: без неё в проекте нет
`WebApplication` и `MapGet`. Пакет EF Core в платформу не входит, поэтому его
добавляют отдельной ссылкой на пакет.

**Проверка:** команда `dotnet sln Practice11.slnx list` перечисляет проект
сервиса, а `dotnet build src/OrdersApi` завершается без ошибок: значит,
`FrameworkReference` и пакет EF Core подключены.

**Скриншот:**

![Фактический прогон: список проектов решения после первого шага](assets/screenshots/4-p11/step-01.png)

На снимке фактический вывод `dotnet sln list` сразу после создания проекта: в
решении одна строка, тестовый проект появится только в шаге 7.

**Если пошло не так:** `MSBUILD : error MSB1003` значит, что команда запущена
вне каталога с решением. Ошибка `CS0246` про `WebApplication` через шаг
говорит, что `FrameworkReference` не добавлен. `NU1101` означает, что пакет не
скачался: проверьте сеть и номер версии.

### Шаг 2. Описать заказ и контекст базы

**Зачем:** ORM строит таблицу по классу, поэтому сначала появляется модель, а
схема рождается из неё при первом запуске.

**Выполните:** создайте файл `src/OrdersApi/Order.cs`.

```csharp
namespace OrdersApi;

public class Order
{
    public int Id { get; set; }

    public string Number { get; set; } = string.Empty;

    public string Customer { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public string ManagerComment { get; set; } = string.Empty;
}
```

**Выполните:** создайте файл `src/OrdersApi/OrdersContext.cs`.

```csharp
using Microsoft.EntityFrameworkCore;

namespace OrdersApi;

public class OrdersContext : DbContext
{
    public OrdersContext(DbContextOptions<OrdersContext> options)
        : base(options)
    {
    }

    public DbSet<Order> Orders => Set<Order>();
}
```

Поле `ManagerComment` — внутренняя пометка менеджера. В шаге 4 вы увидите, что
оно попадает в ответ клиенту, если отдавать наружу `Order` целиком.

**Выполните:** соберите проект.

```bash
dotnet build src/OrdersApi --nologo
```

**Ожидаемый вывод:**

```text
Build succeeded.
    0 Error(s)
```

Строку о предупреждениях NuGet здесь не показываем: она сообщает о версии
SQLite-пакета, а не о вашем коде. Смотрите на `0 Error(s)`.

**Проверка:** сборка дошла до конца, в консоли есть `Build succeeded.`, а файлы
`Order.cs` и `OrdersContext.cs` лежат рядом с `Program.cs`.

**Скриншот:**

![Фактический прогон: сборка после добавления модели и контекста](assets/screenshots/4-p11/step-02.png)

На снимке фактическая сборка проекта сервиса: одна строка об успехе и строка об
отсутствии ошибок.

**Если пошло не так:** `CS0246` про `DbContext` значит, что в файле нет
`using Microsoft.EntityFrameworkCore;`. `CS0111` про повторное объявление типа —
класс `Order` уже существует, вероятно вы создали два файла с одной моделью.

### Шаг 3. Зарегистрировать контекст и отдать список через MapGet

**Зачем:** первый адрес сервиса показывает, что данные приходят из базы, а не
из массива в памяти.

**Выполните:** создайте файл `src/OrdersApi/OrderEndpoints.cs` с обработчиком в
отдельном классе — так его можно вызвать из теста, не поднимая веб-сервер.

```csharp
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace OrdersApi;

public static class OrderEndpoints
{
    public static IResult List(OrdersContext db)
    {
        List<Order> orders = db.Orders
            .OrderBy(order => order.Id)
            .ToList();

        return Results.Ok(orders);
    }
}
```

`IResult` — описание ответа. `Results.Ok(orders)` превращается в код 200 и JSON
с объектами.

**Выполните:** замените содержимое `src/OrdersApi/Program.cs` целиком.

```csharp
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrdersApi;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<OrdersContext>(options =>
    options.UseSqlite("Data Source=orders.db"));

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Encoder =
        JavaScriptEncoder.UnsafeRelaxedJsonEscaping);

WebApplication app = builder.Build();

using (IServiceScope scope = app.Services.CreateScope())
{
    OrdersContext db = scope.ServiceProvider
        .GetRequiredService<OrdersContext>();
    db.Database.EnsureCreated();

    if (!db.Orders.Any())
    {
        db.Orders.Add(new Order
        {
            Number = "ORD-1001",
            Customer = "ИП Петров",
            Amount = 1250.00m,
            ManagerComment = "срочная отгрузка",
        });
        db.SaveChanges();
    }
}

app.MapGet("/api/orders", (OrdersContext db) => OrderEndpoints.List(db));

app.Run();
```

Разберём три места в этом файле. `AddDbContext` регистрирует контекст: теперь
платформа создаёт его на каждый запрос и подставляет в обработчик. Блок с
`EnsureCreated` и одной записью выполняется один раз при старте, чтобы список
не был пустым. `ConfigureHttpJsonOptions` меняет шифровщик JSON: по умолчанию
кириллица уходит в ответ последовательностями вида `\u0418`, и читать такой
ответ в консоли невозможно.

**Выполните:** запустите сервис и оставьте этот терминал открытым.

```bash
dotnet run --project src/OrdersApi --urls http://localhost:5080
```

**Ожидаемый вывод:**

```text
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: http://localhost:5080
info: Microsoft.Hosting.Lifetime[0]
      Application started. Press Ctrl+C to shut down.
```

Перед этими строками EF Core печатает в журнал команды `CREATE TABLE "Orders"`
и `INSERT INTO "Orders"`: таблица создана по модели, образец записан.

**Выполните:** во втором терминале запросите список заказов.

```bash
curl -s -w "\nкод: %{http_code}\n" http://localhost:5080/api/orders
```

**Ожидаемый вывод:**

```text
[{"id":1,"number":"ORD-1001","customer":"ИП Петров","amount":1250.0,
"managerComment":"срочная отгрузка"}]
код: 200
```

В консоли ответ печатается одной строкой; в блоке он перенесён по границе
полей, чтобы строки не выходили за 80 знаков.

**Проверка:** в ответе видны все пять полей класса `Order`, включая
`managerComment`, а код 200 подтверждает, что адрес найден. Лишнее поле в
ответе — тот самый дефект, который вы уберёте в шаге 4.

**Скриншот:**

![Фактический прогон: список заказов из модели базы](assets/screenshots/4-p11/step-03.png)

На снимке фактический ответ `curl` на запущенном сервисе: один заказ в JSON,
внутренняя пометка `managerComment` и код 200.

**Если пошло не так:** ответ 500 и сообщение в консоли сервиса о том, что
сервис `OrdersContext` не зарегистрирован, значит, `AddDbContext` пропущен или
обработчик объявлен без параметра `OrdersContext`. `curl: (7) Failed to
connect` — сервис ещё не поднялся или слушает другой порт. `SqliteException` с
текстом `no such table: Orders` — не выполнился `EnsureCreated`.

### Шаг 4. Отдавать DTO вместо модели базы

**Зачем:** пометка менеджера — внутреннее дело сервиса, а формат ответа должен
меняться независимо от таблицы.

**Выполните:** создайте файл `src/OrdersApi/Dtos.cs`.

```csharp
namespace OrdersApi;

public sealed record OrderDto(
    int Id,
    string Number,
    string Customer,
    decimal Amount);

public sealed record CreateOrderRequest(
    string? Number,
    string? Customer,
    decimal Amount);

public sealed record ErrorDto(string Error);
```

`OrderDto` — то, что уходит клиенту. `CreateOrderRequest` — то, что придёт в
`POST` (понадобится в шаге 5), `ErrorDto` — тело ответа с кодом 400.

**Выполните:** замените метод `List` в `OrderEndpoints.cs`.

```csharp
    public static IResult List(OrdersContext db)
    {
        List<OrderDto> orders = db.Orders
            .OrderBy(order => order.Id)
            .Select(order => new OrderDto(
                order.Id,
                order.Number,
                order.Customer,
                order.Amount))
            .ToList();

        return Results.Ok(orders);
    }
```

`Select` уходит в базу: SQLite вернёт четыре колонки вместо пяти. Остановите
сервис по `Ctrl+C` и запустите его той же командой.

**Выполните:** повторите запрос из шага 3.

```bash
curl -s -w "\nкод: %{http_code}\n" http://localhost:5080/api/orders
```

**Ожидаемый вывод:**

```text
[{"id":1,"number":"ORD-1001","customer":"ИП Петров","amount":1250.0}]
код: 200
```

**Проверка:** поле `managerComment` из ответа исчезло, остальные четыре
остались на месте, код по-прежнему 200.

**Скриншот:**

![Фактический прогон: ответ собран из DTO без служебного поля](assets/screenshots/4-p11/step-04.png)

На снимке фактический ответ после правки: тот же заказ, но ровно четыре поля и
код 200.

**Если пошло не так:** `CS0246` про `OrderDto` значит, что файл `Dtos.cs` не
создан или объявлен в другом пространстве имён. Если ответ не изменился,
сервис не перезапущен: `dotnet run` держит в памяти старую сборку.

### Шаг 5. Принять заказ через MapPost

**Зачем:** чтение без записи — половина сервиса; второй адрес принимает заказ
от клиента и сохраняет его в базу.

**Выполните:** создайте файл `src/OrdersApi/OrderRules.cs`.

```csharp
namespace OrdersApi;

public static class OrderRules
{
    public const decimal MinimalAmount = 0.01m;

    public static bool TryValidate(
        CreateOrderRequest? request, out string error)
    {
        error = string.Empty;

        if (request is null)
        {
            error = "тело запроса не разобрано";
            return false;
        }

        if (string.IsNullOrWhiteSpace(request.Number))
        {
            error = "номер заказа не указан";
            return false;
        }

        if (string.IsNullOrWhiteSpace(request.Customer))
        {
            error = "заказчик не указан";
            return false;
        }

        if (request.Amount < MinimalAmount)
        {
            error = "сумма должна быть больше нуля";
            return false;
        }

        return true;
    }
}
```

Проверка возвращает `false` и текст причины вместо исключения: обработчик
превратит это в код 400, а не в падение сервиса.

**Выполните:** добавьте в `OrderEndpoints.cs` метод `Create`.

```csharp
    public static IResult Create(
        OrdersContext db, CreateOrderRequest? request)
    {
        if (!OrderRules.TryValidate(request, out string error))
        {
            return Results.BadRequest(new ErrorDto(error));
        }

        Order order = new()
        {
            Number = request!.Number!.Trim(),
            Customer = request.Customer!.Trim(),
            Amount = request.Amount,
        };

        db.Orders.Add(order);
        db.SaveChanges();

        OrderDto created = new(
            order.Id, order.Number, order.Customer, order.Amount);

        return Results.Created($"/api/orders/{order.Id}", created);
    }
```

`Results.Created` ставит код 201, пишет в заголовок `Location` адрес новой
записи и сериализует `created`. `db.SaveChanges()` отправляет `INSERT`, после
него `order.Id` заполнен базой.

**Выполните:** добавьте в `Program.cs` второй адрес сразу после строки с
`MapGet`.

```csharp
app.MapPost("/api/orders",
    (OrdersContext db, CreateOrderRequest? request) =>
        OrderEndpoints.Create(db, request));
```

Перезапустите сервис и отправьте заказ.

```bash
curl -s -w "\nкод: %{http_code}\n" -X POST \
    http://localhost:5080/api/orders \
    -H "Content-Type: application/json" \
    -d '{"number":"ORD-2002","customer":"ООО «Ромашка»","amount":540.50}'
```

**Ожидаемый вывод:**

```text
{"id":2,"number":"ORD-2002","customer":"ООО «Ромашка»","amount":540.50}
код: 201
```

**Проверка:** код 201 и `id` равный 2 в теле означают, что строка сохранилась и
ключ выдала база. Запросите список ещё раз.

```bash
curl -s -w "\nкод: %{http_code}\n" http://localhost:5080/api/orders
```

```text
[{"id":1,"number":"ORD-1001","customer":"ИП Петров","amount":1250.0},
{"id":2,"number":"ORD-2002","customer":"ООО «Ромашка»","amount":540.5}]
код: 200
```

Записей стало две. Сумма во второй строке записана как `540.5`: при чтении из
базы хвостовой ноль теряется, а в ответе на создание число брали из памяти.
Перенос в блоке сделан по границе элементов массива.

**Скриншот:**

![Фактический прогон: создание заказа с кодом 201](assets/screenshots/4-p11/step-05.png)

На снимке фактический ответ `curl` на `POST`: тело с новым заказом и код 201.

**Если пошло не так:** код 405 значит, что `MapPost` не добавлен и адрес
принимает только `GET`. Ответ 400 с пустым телом означает, что тело не
разобрано как JSON: проверьте кавычки и запятые. `NullReferenceException` в
`Create` — вы обратились к полям `request` до вызова `TryValidate`.

### Шаг 6. Проверить валидацию и коды ответов

**Зачем:** клиент с ошибкой в данных должен получить понятный отказ и код 400,
а не запись с нулевой суммой и не падение сервиса.

**Выполните:** отправьте три испорченных заказа по очереди.

```bash
curl -s -w "\nкод: %{http_code}\n" -X POST \
    http://localhost:5080/api/orders \
    -H "Content-Type: application/json" \
    -d '{"number":"ORD-2003","amount":0}'
```

```bash
curl -s -w "\nкод: %{http_code}\n" -X POST \
    http://localhost:5080/api/orders \
    -H "Content-Type: application/json" \
    -d '{"number":"ORD-2004","customer":"ИП Сидоров","amount":0}'
```

```bash
curl -s -w "\nкод: %{http_code}\n" -X POST \
    http://localhost:5080/api/orders \
    -H "Content-Type: application/json" \
    -d '{"number":"   ","customer":"ИП Сидоров","amount":100}'
```

**Ожидаемый вывод:**

```text
{"error":"заказчик не указан"}
код: 400
```

```text
{"error":"сумма должна быть больше нуля"}
код: 400
```

```text
{"error":"номер заказа не указан"}
код: 400
```

**Проверка:** все три ответа пришли с кодом 400 и разными объяснениями;
запросите список — в нём по-прежнему две записи из шага 5. Отказ не создаёт
строку.

**Скриншот:**

![Фактический прогон: отказ с кодом 400 и объяснением](assets/screenshots/4-p11/step-06.png)

На снимке фактический ответ на заказ без заказчика: сообщение об ошибке в теле
и код 400.

**Если пошло не так:** вместо тела с полем `error` пришло пустое тело с кодом
500 — обработчик бросил исключение, чаще всего из-за обращения к `request`,
которого нет. Если неверный заказ всё-таки создан, проверка в `Create` стоит
после `SaveChanges`, а должна стоять до неё.

### Шаг 7. Закрепить поведение тестами

**Зачем:** тесты фиксируют контракт: код 201 у создания, код 400 у отказа,
лишних полей в ответе нет.

**Выполните:** создайте проект тестов и свяжите его с сервисом.

```bash
dotnet new xunit -o tests/OrdersApi.Tests -f net10.0
dotnet add tests/OrdersApi.Tests reference src/OrdersApi
dotnet sln Practice11.slnx add tests/OrdersApi.Tests/OrdersApi.Tests.csproj
```

**Ожидаемый вывод:**

```text
The template "xUnit Test Project" was created successfully.
Project `tests/OrdersApi.Tests/OrdersApi.Tests.csproj` added to the solution.
```

Вторая команда тоже печатает строку, но в ней путь с обратными слешами, поэтому
в блоке её нет.

**Выполните:** удалите файл `tests/OrdersApi.Tests/UnitTest1.cs` и создайте
`tests/OrdersApi.Tests/TestDatabase.cs` — базу в памяти для тестов.

```csharp
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace OrdersApi.Tests;

public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;

    public TestDatabase()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        Options = new DbContextOptionsBuilder<OrdersContext>()
            .UseSqlite(_connection)
            .Options;

        using OrdersContext db = NewContext();
        db.Database.EnsureCreated();
    }

    public DbContextOptions<OrdersContext> Options { get; }

    public OrdersContext NewContext()
    {
        return new OrdersContext(Options);
    }

    public void Dispose()
    {
        _connection.Dispose();
    }

    public static CreateOrderRequest Request(
        string? number = "ORD-2002",
        string? customer = "ООО «Ромашка»",
        decimal amount = 540.50m)
    {
        return new CreateOrderRequest(number, customer, amount);
    }
}
```

**Выполните:** создайте `tests/OrdersApi.Tests/OrderRulesTests.cs`.

```csharp
using OrdersApi;

namespace OrdersApi.Tests;

public class OrderRulesTests
{
    [Fact]
    public void Correct_request_is_accepted()
    {
        bool valid = OrderRules.TryValidate(
            TestDatabase.Request(), out string error);

        Assert.True(valid);
        Assert.Equal(string.Empty, error);
    }

    [Fact]
    public void Request_without_number_is_rejected()
    {
        bool valid = OrderRules.TryValidate(
            TestDatabase.Request(number: "  "), out string error);

        Assert.False(valid);
        Assert.Equal("номер заказа не указан", error);
    }

    [Fact]
    public void Request_without_customer_is_rejected()
    {
        bool valid = OrderRules.TryValidate(
            TestDatabase.Request(customer: null), out string error);

        Assert.False(valid);
        Assert.Equal("заказчик не указан", error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-15)]
    public void Request_without_money_is_rejected(decimal amount)
    {
        bool valid = OrderRules.TryValidate(
            TestDatabase.Request(amount: amount), out string error);

        Assert.False(valid);
        Assert.Equal("сумма должна быть больше нуля", error);
    }

    [Fact]
    public void Missing_body_is_rejected()
    {
        bool valid = OrderRules.TryValidate(null, out string error);

        Assert.False(valid);
        Assert.Equal("тело запроса не разобрано", error);
    }
}
```

**Выполните:** создайте `tests/OrdersApi.Tests/OrderEndpointsTests.cs`.

```csharp
using Microsoft.AspNetCore.Http;
using OrdersApi;

namespace OrdersApi.Tests;

public class OrderEndpointsTests
{
    [Fact]
    public void List_returns_empty_array_for_empty_database()
    {
        using TestDatabase database = new();
        using OrdersContext db = database.NewContext();

        IResult result = OrderEndpoints.List(db);

        IValueHttpResult payload =
            Assert.IsAssignableFrom<IValueHttpResult>(result);
        Assert.Empty(Assert.IsAssignableFrom<List<OrderDto>>(payload.Value));
    }

    [Fact]
    public void List_returns_orders_in_id_order()
    {
        using TestDatabase database = new();
        using OrdersContext db = database.NewContext();
        OrderEndpoints.Create(db, TestDatabase.Request(number: "ORD-3003"));
        OrderEndpoints.Create(db, TestDatabase.Request(number: "ORD-2002"));

        IResult result = OrderEndpoints.List(db);

        List<OrderDto> orders = Assert.IsAssignableFrom<List<OrderDto>>(
            Assert.IsAssignableFrom<IValueHttpResult>(result).Value);
        Assert.Equal(2, orders.Count);
        Assert.Equal("ORD-3003", orders[0].Number);
        Assert.Equal("ORD-2002", orders[1].Number);
    }

    [Fact]
    public void Create_answers_with_201_and_created_order()
    {
        using TestDatabase database = new();
        using OrdersContext db = database.NewContext();

        IResult result = OrderEndpoints.Create(db, TestDatabase.Request());

        IStatusCodeHttpResult status =
            Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        OrderDto created = Assert.IsType<OrderDto>(
            Assert.IsAssignableFrom<IValueHttpResult>(result).Value);
        Assert.Equal(201, status.StatusCode);
        Assert.Equal("ORD-2002", created.Number);
        Assert.Equal(540.50m, created.Amount);
        Assert.True(created.Id > 0);
    }

    [Fact]
    public void Create_saves_order_to_database()
    {
        using TestDatabase database = new();
        using OrdersContext db = database.NewContext();

        OrderEndpoints.Create(db, TestDatabase.Request());

        using OrdersContext check = database.NewContext();
        Order saved = Assert.Single(check.Orders.ToList());
        Assert.Equal("ООО «Ромашка»", saved.Customer);
        Assert.Equal(540.50m, saved.Amount);
    }

    [Fact]
    public void Create_trims_spaces_around_text()
    {
        using TestDatabase database = new();
        using OrdersContext db = database.NewContext();
        CreateOrderRequest request = TestDatabase.Request(
            number: " ORD-4004 ", customer: " ИП Сидоров ");

        IResult result = OrderEndpoints.Create(db, request);

        OrderDto created = Assert.IsType<OrderDto>(
            Assert.IsAssignableFrom<IValueHttpResult>(result).Value);
        Assert.Equal("ORD-4004", created.Number);
        Assert.Equal("ИП Сидоров", created.Customer);
    }

    [Fact]
    public void Create_answers_with_400_for_bad_request()
    {
        using TestDatabase database = new();
        using OrdersContext db = database.NewContext();

        IResult result = OrderEndpoints.Create(
            db, TestDatabase.Request(customer: " "));

        IStatusCodeHttpResult status =
            Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        ErrorDto error = Assert.IsType<ErrorDto>(
            Assert.IsAssignableFrom<IValueHttpResult>(result).Value);
        Assert.Equal(400, status.StatusCode);
        Assert.Equal("заказчик не указан", error.Error);
    }

    [Fact]
    public void Bad_request_does_not_add_a_row()
    {
        using TestDatabase database = new();
        using OrdersContext db = database.NewContext();

        OrderEndpoints.Create(db, TestDatabase.Request(amount: 0m));

        using OrdersContext check = database.NewContext();
        Assert.Empty(check.Orders.ToList());
    }
}
```

`IStatusCodeHttpResult` и `IValueHttpResult` дают доступ к коду и телу ответа:
тест проверяет контракт, а не строку JSON.

**Выполните:** прогоните тесты.

```bash
dotnet test Practice11.slnx --nologo -v q
```

**Ожидаемый вывод:**

```text
Passed!  - Failed:     0, Passed:    13, Skipped:     0, Total:    13,
Duration: 1 s - OrdersApi.Tests.dll (net10.0)
```

В консоли итоговая строка печатается одной строкой; здесь она перенесена, чтобы
не выходить за 80 знаков.

**Проверка:** в строке `Passed!` стоит `Failed: 0` и `Passed: 13`, а код
возврата команды равен 0 — это видно по `echo $?` сразу после запуска.

**Скриншот:**

![Фактический прогон: тесты эталона зелёные](assets/screenshots/4-p11/step-07.png)

На снимке фактический вывод `dotnet test` для решения практики: одна тестовая
сборка, тринадцать пройденных тестов, ноль упавших. Сборка к этому моменту уже
выполнена, поэтому на снимке команда запущена с ключом `--no-build`.

**Если пошло не так:** `CS0246` про `OrderEndpoints` значит, что не выполнена
команда `dotnet add` с ключевым словом `reference`. Красный тест
`Create_saves_order_to_database` говорит, что в `Create` пропал
`db.SaveChanges()`. Красный тест на код ответа — в обработчике стоит
`Results.Ok` вместо `Results.Created` или вместо `Results.BadRequest`.

## Варианты заданий

Контракт во всех вариантах один: адрес `/api/orders` отдаёт список и принимает
`POST` с полями `number`, `customer`, `amount`; годный заказ получает код 201,
испорченный — код 400 и объяснение. Меняются предметная область и данные
заказа. В таблице записано, что должно прийти в ответ на ваш заказ; после
успешного создания в списке две записи (образец из шага 3 и ваша), после отказа
— одна.

| № | Данные и предметная область | Ожидаемый результат для данных варианта |
|---|---|---|
| 1 | Канцтовары: `ORD-2001`, «ООО «Ромашка»», сумма 1850.53 | код 201, в списке две записи, сумма второй `1850.53` |
| 2 | Аптека: `ORD-2002`, «ИП Сидорова», сумма 640.25 | код 201, две записи, сумма `640.25` |
| 3 | Кофейня: `ORD-2003`, «Кофейня «Зерно»», сумма 320.47 | код 201, две записи, сумма `320.47` |
| 4 | Автосервис: `ORD-2004`, «Автодом», сумма 12500.68 | код 201, две записи, сумма `12500.68` |
| 5 | Книжный магазин: `ORD-2005`, «Читай-город», сумма 799.99 | код 201, две записи, сумма `799.99` |
| 6 | Спорттовары: `ORD-2006`, «Спортмастер», сумма 4300.15 | код 201, две записи, сумма `4300.15` |
| 7 | Электроника: `ORD-2007`, «ТехноМир», сумма 59999.42 | код 201, две записи, сумма `59999.42` |
| 8 | Зоомагазин: `ORD-2008`, «Кот и пёс», сумма 1250.75 | код 201, две записи, сумма `1250.75` |
| 9 | Такси: `ORD-2009`, поле `customer` пустое, сумма 320.11 | код 400, `{"error":"заказчик не указан"}`, одна запись |
| 10 | Доставка продуктов: `ORD-2010`, «Самокат», сумма 2349.93 | код 201, две записи, сумма `2349.93` |
| 11 | Химчистка: `ORD-2011`, «Чистота», сумма 950.64 | код 201, две записи, сумма `950.64` |
| 12 | Прокат велосипедов: в поле `number` три пробела, «ВелоПрокат», сумма 1100.37 | код 400, `{"error":"номер заказа не указан"}`, одна запись |
| 13 | Билетная касса: `ORD-2013`, «Театр оперы», сумма 3600.27 | код 201, две записи, сумма `3600.27` |
| 14 | Ремонт техники: `ORD-2014`, «МастерБыт», сумма 0 | код 400, `{"error":"сумма должна быть больше нуля"}`, одна запись |
| 15 | Цветочный магазин: `ORD-2015`, «Флора», сумма 2100.38 | код 201, две записи, сумма `2100.38` |

Приёмочный критерий варианта: `curl` с данными вашего варианта возвращает код
и тело из столбца «Ожидаемый результат», а последующий запрос списка
показывает ожидаемое число записей. Суммы в вариантах записаны с двумя
значащими цифрами после запятой, поэтому они совпадают и в ответе на создание,
и в списке.

## Критерии оценки

| Критерий | Баллы |
|---|---|
| Решение собирается, сервис запускается | 15 |
| `AddDbContext` регистрирует контекст, таблица создаётся по модели | 15 |
| `MapGet` отдаёт список из базы с кодом 200 | 15 |
| `MapPost` создаёт запись и отвечает кодом 201 с телом | 20 |
| Проверка полей возвращает код 400 и понятное сообщение | 15 |
| Ответ собран из DTO, служебных полей в нём нет | 10 |
| Тесты добавлены, `dotnet test` зелёный | 10 |

## Контрольные вопросы

1. Почему контекст базы приходит в обработчик параметром, а не создаётся через
   `new` внутри метода?
2. Что изменится в ответе, если вернуть из `List` объекты `Order` вместо
   `OrderDto`?
3. Чем `Results.Created` отличается от `Results.Ok` и что попадает в заголовок
   `Location`?
4. Почему проверка полей возвращает `false` и текст ошибки, а не бросает
   исключение?
5. Почему сумма `540.50` в ответе на создание и в списке выглядит по-разному?

## Требования к репозиторию

- Проекты `src/OrdersApi` и `tests/OrdersApi.Tests` в решении `Practice11.slnx`.
- `dotnet build` и `dotnet test` проходят без ошибок.
- В `README.md` указаны номер варианта, адрес сервиса и команда запуска.
- Файл `orders.db` не добавлен в репозиторий: база создаётся при первом
  запуске.

## Материалы

- [Настройка DbContext](https://learn.microsoft.com/ru-ru/ef/core/dbcontext-configuration/)
  — регистрация контекста и время жизни.
- [Запросы в EF Core](https://learn.microsoft.com/ru-ru/ef/core/querying/)
  — проекция `Select` и сортировка.
- [Веб-API ASP.NET Core](https://learn.microsoft.com/ru-ru/aspnet/core/web-api/)
  — обработчики, коды ответов, JSON.
- Эталон решения есть у преподавателя: `solutions/practice-11/`.
