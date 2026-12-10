---
object: docs/student-run-3-p8.md
lesson: 3-p8
verdict: прошёл
student: student-agent
run_at: 2026-12-10
---

# Прогон практики 3-p8 слепым студентом

**Дата:** 2026-12-10
**Вердикт:** прошёл
**Где текст не сработал:**

1. **Шаг 8.** Сказано «создайте три файла с проверками», но имена файлов не
   заданы — ни в тексте, ни в блоках кода (есть только `namespace AsyncLoad.Tests`
   и имена классов `ReportTests`, `LoaderTests`, `BatchTests`). Пришлось
   догадываться по именам классов: `ReportTests.cs`, `LoaderTests.cs`,
   `BatchTests.cs`. На результат не повлияло.

Больше мест, где пришлось додумывать, не нашлось: все команды, пути и блоки
кода шагов 1–8 сработали как написано.

**Что получилось:**

Работал в `/tmp/student-3-p8`, каталог пустой, ничего не подсматривал.

```text
dotnet new sln -n Practice08            → Practice08.slnx
dotnet new console -o src/AsyncLoad -f net10.0
dotnet sln Practice08.slnx add src/AsyncLoad/AsyncLoad.csproj
dotnet sln Practice08.slnx list         → src/AsyncLoad/AsyncLoad.csproj
dotnet run --project src/AsyncLoad -- manifest
  sales.csv: задержка 300 мс, строки 10,20,30
  stock.csv: задержка 100 мс, строки 5,5
  visits.csv: задержка 200 мс, строки 1,2,3
```

Проверка из шага 2 (замена третьей строки на `visits.csv:200:ошибка`) тоже
совпала: `visits.csv: задержка 200 мс, строки ошибка`.

```text
dotnet run --project src/AsyncLoad -- sequential
  последовательно: около 600 мс, файлов: 3, строк: 8, сумма: 76
dotnet run --project src/AsyncLoad -- parallel
  последовательно: около 600 мс, файлов: 3, строк: 8, сумма: 76
  параллельно: около 300 мс, файлов: 3, строк: 8, сумма: 76
  ускорение: 2.0
dotnet run --project src/AsyncLoad -- first
  первым загружен: stock.csv, строк: 2
dotnet run --project src/AsyncLoad -- cancel
  отменено: archive.csv не загружен за 250 мс
dotnet run --project src/AsyncLoad -- broken
  await: broken.csv: отчёт повреждён
  Result: AggregateException, внутри InvalidDataException
```

Шаг 8: `dotnet new xunit`, `dotnet add ... reference`, `dotnet sln add`,
удаление `UnitTest1.cs`, три файла тестов, затем итог совпал с заявленным:

```text
Passed!  - Failed: 0, Passed: 18, Skipped: 0, Total: 18,
Duration: 1 s - AsyncLoad.Tests.dll (net10.0)
```

Сборка решения: `0 Warning(s), 0 Error(s)`. Уточнение текста про глобальное
пространство `Xunit` подтвердилось: шаблон `net10.0` добавляет
`<Using Include="Xunit" />` в csproj, директиву подключать не нужно.

**Вывод для текста:** назвать имена трёх файлов тестов в шаге 8 — остальной
текст воспроизводится буквально и даёт заявленный результат.
