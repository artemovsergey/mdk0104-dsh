# Прогон практики 4-p9 слепым студентом

**Дата:** 2026-12-10
**Вердикт:** не прошёл
**Где текст не сработал:**

1. **Шаг 3.** Класс `OrdersContext` в тексте нигде не объявлен: дан только
   фрагмент `protected override void OnModelCreating(ModelBuilder model)`.
   Не сказано, от чего наследоваться, как объявить `DbSet<Order> Orders`, какой
   конструктор нужен и какой `using` подключить. Пришлось писать класс целиком
   самому (наследование `DbContext`, конструктор с
   `DbContextOptions<OrdersContext>`, `DbSet<Order> Orders => Set<Order>()`,
   `using Microsoft.EntityFrameworkCore;`).
2. **Шаг 4.** `Program.cs` напечатан без директив `using`. Скопированный
   буквально код не компилируется:
   `src/CodeFirst/Program.cs(1,19): error CS0246: The type or namespace name
   'DbContextOptionsBuilder<>' could not be found`. Пришлось самому добавлять
   `using Microsoft.EntityFrameworkCore;` — без этого не находится и метод
   `UseSqlite`.
3. **Шаг 4.** В проверке сказано «в каталоге проекта появился файл `orders.db`»,
   но при запуске `dotnet run --project src/CodeFirst` из корня решения файл
   создался в корне решения, а не в `src/CodeFirst`. В `src/CodeFirst/orders.db`
   файла нет. Команда шага 5 `ls -la orders.db` сработала только потому, что я
   остался в том же каталоге, откуда запускал программу.
4. **Шаг 4.** Про классы `Order` и `OrdersContext` не сказано, в каких файлах
   их создавать («добавьте класс `Order` в проект»); путь указан только у
   `OrderBook.cs` и `Program.cs`.
5. **Шаг 6.** «Создайте проект тестов, добавьте `InMemory` и напишите
   проверки» — ни одной команды (`dotnet new xunit`, `dotnet add package
   Microsoft.EntityFrameworkCore.InMemory`, `dotnet add ... reference`,
   `dotnet sln add`), ни кода тестов, ни указания удалить шаблонный
   `UnitTest1.cs`. Дан только хелпер `NewContext`. Шесть тестов, о которых
   говорит ожидаемый вывод, пришлось придумывать самому; число 6 угадывается
   только из строки `Passed: 6`.

**Что получилось:**

Работал в `/tmp/student-4-p9`. Шаг 1 прошёл как написано:

```text
dotnet new sln -n Practice09            → Practice09.slnx
dotnet new console -o src/CodeFirst -f net10.0
dotnet add src/CodeFirst package Microsoft.EntityFrameworkCore.Sqlite \
    --version 10.0.0                    → Restored ... (in 319 ms)
grep PackageReference src/CodeFirst/CodeFirst.csproj
  <PackageReference Include="Microsoft.EntityFrameworkCore.Sqlite" Version="10.0.0" />
```

Предупреждение `NU1903` про `SQLitePCLRaw.lib.e_sqlite3` 2.1.11 действительно
появляется — текст шага 6 об этом честно предупреждает.

Шаг 4 после добавления `using` дал ровно заявленный вывод:

```text
заказов: 3
итог Иванова: 722.00
```

Шаг 5: `ls -la orders.db` → `-rw-r--r-- 1 user1 user1 12288 ... orders.db`.

Схема в созданной базе (проверил через `sqlite3` из Python) совпала с
оговорками текста:

```text
CREATE TABLE "Orders" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Orders" PRIMARY KEY AUTOINCREMENT,
    "Customer" TEXT NOT NULL,
    "Product" TEXT NOT NULL,
    "Quantity" INTEGER NOT NULL,
    "Price" TEXT NOT NULL
)
```

То есть `Total` в таблицу не попал, `HasMaxLength(80)` в SQLite длину не
ограничил, `decimal` лёг как `TEXT` — как и написано в шагах 2–3.

Шаг 6 после самодельной настройки (`dotnet new xunit`, пакет `InMemory` 10.0.0,
reference, `dotnet sln add`, удаление `UnitTest1.cs`, шесть тестов) дал:

```text
Passed!  - Failed: 0, Passed: 6, Skipped: 0, Total: 6,
Duration: 1 s - CodeFirst.Tests.dll (net10.0)
```

Заявленные числа достигнуты, но только после трёх существенных догадок
(класс контекста, `using` в `Program.cs`, весь шаг 6).

**Вывод для текста:** привести объявление класса `OrdersContext` целиком,
добавить `using Microsoft.EntityFrameworkCore;` в `Program.cs`, назвать файлы
для `Order.cs` и `OrdersContext.cs` и расписать шаг 6 командами и кодом шести
тестов, чтобы результат не зависел от догадки.
