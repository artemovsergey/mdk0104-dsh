# Прогон практики 4-p12 слепым студентом

**Дата:** 2026-12-10
**Вердикт:** не прошёл
**Где текст не сработал:**

1. **Шаг 2 — нет кода классов.** «Добавьте класс `Product` с `Id`, `Name`,
   `Price` и контекст `CatalogContext` с `DbSet<Product>`» — не сказано, в
   каких файлах их создавать, какие нужны `using`, есть ли конструктор с
   `DbContextOptions<CatalogContext>`, какого типа `Price` (`decimal`?) и в
   каком пространстве имён всё это лежит. Приведён только фрагмент
   `OnModelCreating`. Оба класса пришлось писать самому, по образцу практик
   9–11.
2. **Шаг 3 — метод добавляется в класс, которого ещё нет.** «Добавьте в класс
   `Catalog` метод `Filter`» — класса `Catalog` в проекте нет (он появится
   только в листинге шага 4), поле `_context` нигде не объявлено. Вставлять
   метод некуда: шаг 3 фактически является частью листинга шага 4, а не
   отдельным действием.
3. **Шаг 3 — проверка опирается на программу из будущего.** «Ожидаемый вывод:
   при запуске программа печатает `всего: 4` и `найдено по «Ручка»: 2`», но
   `Program.cs` появляется только в шаге 4. Проверить шаг 3 нечем.
4. **Шаг 4 — `Program.cs` не компилируется, как написан.** В листинге нет
   `using Microsoft.EntityFrameworkCore;`, а используются
   `DbContextOptionsBuilder<>`, `UseSqlite`, `EnsureCreated`. Фактический
   первый запуск:

   ```text
   error CS0246: The type or namespace name 'DbContextOptionsBuilder<>'
   could not be found (are you missing a using directive or an assembly
   reference?)
   ```

   Строку `using Microsoft.EntityFrameworkCore;` пришлось дописывать самому —
   в тексте её нет.
5. **Шаг 4 — не указано пространство имён.** В листингах `Catalog`,
   `Product`, `CatalogContext` объявлены без `namespace`, а практики 10 и 11
   писали `namespace DbConfig;` / `namespace OrdersApi;`. Я выбрал вариант без
   `namespace` (как в листинге); если студент сделает по образцу предыдущих
   работ, `Program.cs` потребует ещё `using CatalogQuery;` — об этом в тексте
   ничего нет, и ошибка будет та же `CS0246`.
6. **Шаг 5 — добавлять нечего.** «Добавьте проверки в начало метода `Page`» —
   обе проверки (`page < 1`, `size < 1 || size > 50`) уже стоят в листинге
   шага 4. Шаг дублирует код, который студент только что скопировал.
7. **Шаг 5 — проверка ссылается на несуществующие тесты.** «Ожидаемый вывод:
   тесты `Wrong_page_number_is_rejected` и `Wrong_page_size_is_rejected`
   проходят», но тестового проекта к этому моменту нет, и в шаге 6 эти тесты
   тоже не приведены.
8. **Шаг 6 — нет ни одной команды и ни одного теста.** «Создайте проект
   тестов с провайдером `InMemory` и добавьте проверки страниц» — не дано ни
   `dotnet new xunit`, ни `dotnet add … reference`, ни
   `dotnet add … package Microsoft.EntityFrameworkCore.InMemory` (и версии), ни
   имени файла теста, ни класса с `[Fact]`; приведены только два утверждения,
   а переменная `catalog` в них не определена. Буквальный
   `dotnet test Practice12.slnx --nologo -v q` выходит с кодом 0 и не печатает
   вообще ничего: в решении один проект, тестов в нём нет. Заявленный
   результат — `Passed! … Passed: 9 … CatalogQuery.Tests.dll (net10.0)` — из
   текста не получить. Это и есть причина вердикта «не прошёл».
9. **Нумерация и состав расходятся.** В frontmatter `number: 18`, заголовок —
   «Практическая работа 12», `id: 4-p12`; «Требования к репозиторию» требуют
   проект `tests/CatalogQuery.Tests`, которого шаги не создают.
10. **«Материалы» отсылают к эталону.** Последняя строка — «Эталон:
    `solutions/practice-12/` — 9 тестов, `dotnet test` зелёный»; этого
    каталога у студента нет.

**Что получилось:** прогон в чистом каталоге `/tmp/student-4-p12`, SDK .NET
10.0.402. Шаг 1 прошёл дословно: `dotnet new sln -n Practice12`,
`dotnet new console -o src/CatalogQuery -f net10.0`,
`dotnet add src/CatalogQuery package Microsoft.EntityFrameworkCore.Sqlite
--version 10.0.0` (`Package … is compatible`, `Restored`),
`dotnet sln Practice12.slnx add src/CatalogQuery/CatalogQuery.csproj`,
`dotnet sln list` — один проект. Шаг 2 и шаг 3 пришлось выполнять без текста
(см. находки 1–3). Шаг 4: первый запуск упал с `CS0246`; после добавления
`using Microsoft.EntityFrameworkCore;` и `rm -f catalog.db;
dotnet run --project src/CatalogQuery` программа напечатала ровно то, что
обещано:

```text
всего: 4
найдено по «Ручка»: 2
стр. 1: Ручка синяя — 45.50
стр. 2: Ручка красная — 52.00
```

Шаг 5 выполнять было нечего, шаг 6 невыполним: `dotnet test Practice12.slnx`
вернул код 0 без строки `Passed!`, тестовой сборки `CatalogQuery.Tests.dll` не
существует, заявленные девять тестов не появились. До конца практики по её
тексту дойти нельзя.

**Вывод для текста:** переписать шаги 2, 3 и 6 целиком — дать полные листинги
`Product`/`CatalogContext` с `using` и `namespace`, убрать шаг 3 (его код уже
входит в шаг 4), добавить `using Microsoft.EntityFrameworkCore;` в
`Program.cs` и выписать шаг 6 командами (`dotnet new xunit`, `dotnet add …
reference`, `dotnet add … package Microsoft.EntityFrameworkCore.InMemory
--version 10.0.0`) вместе с файлом теста, иначе заявленные девять тестов
получить невозможно.
