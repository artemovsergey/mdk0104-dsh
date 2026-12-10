---
id: "1-p2"
kind: practice
number: 4
title: "Управление потоком выполнения"
hours: 2
prerequisites: ["1-l2"]
outcomes: ["ПК 1.2", "ОК 5"]
sources: [csharp-selection-statements, csharp-iteration-statements,
  csharp-generic-collections, csharp-numeric-conversions]
file: "course/chapter-01/practice-02.md"
planned: false
---

# Практическая работа 2. Управление потоком выполнения

**Тема:** ветвления, циклы и разбор ввода в консольной программе: журнал
оценок, который сам отбрасывает испорченные строки.
**Аудитория:** группа ИБ-243, 3 курс, 5 семестр.
**Время:** 2 часа.
**Пререквизиты:** лекция 2 «Условные выражения, циклы и структуры данных» —
`while`, `foreach` с `break` и `continue`, `switch`-выражение, `List<T>`;
лекция 1 «Основы C# и .NET, типы данных» — `TryParse` и `decimal`.

## Цель работы

Написать программу «журнал оценок»: она принимает строки вида
`Предмет:оценка`, показывает, сколько строк принято и сколько отклонено, и по
команде печатает среднюю, минимальную и максимальную оценку. Плохая строка не
должна завершать программу.

## Что должно получиться

К концу занятия в вашем репозитории лежит решение `Practice02.slnx` с
проектами `src/FlowJournal` и `tests/FlowJournal.Tests`; `dotnet test`
заканчивается строкой `Passed!`, а на ввод `Математика:5`, `Физика:4`,
`Химия:три` программа отвечает `принято: 2, отклонено: 1` и средней `4.50`.

## Теоретическая часть

Управление потоком выполнения — это выбор, какая ветка кода выполнится
следующей. В работе нужны четыре инструмента из лекции 2. Цикл `while (true)` с
`break` повторяет ввод, пока пользователь не нажмёт Enter на пустой строке.
Конструкция `if`/`else` решает, годится ли очередная строка. Цикл `foreach` с
`continue` переходит к следующей строке журнала, не выполняя остаток тела.
Выражение `switch` выбирает реакцию на команду, а ветвь `_` отвечает за
неизвестный ввод: обещать полный список команд заранее никто не может.

Разбор строки опирается на лекцию 1, раздел 6: `int.TryParse` возвращает
`false` вместо исключения, поэтому одна испорченная строка не прерывает
обработку журнала. Средняя оценка считается в `decimal`, чтобы `4.6666`
превращалось в `4.67` тем же округлением, что в шаге 4.

## Пошаговая реализация

### Шаг 1. Создать решение и консольный проект

**Зачем:** решение связывает консольную программу и проект тестов, чтобы одна
команда проверяла оба проекта.

**Выполните:**

```bash
dotnet new sln -n Practice02
dotnet new console -o src/FlowJournal -f net10.0
dotnet sln Practice02.slnx add src/FlowJournal/FlowJournal.csproj
```

**Ожидаемый вывод:**

```text
The template "Solution File" was created successfully.
The template "Console App" was created successfully.
Project `src/FlowJournal/FlowJournal.csproj` added to the solution.
```

**Проверка:** команда `dotnet sln Practice02.slnx list` перечисляет один проект
— `src/FlowJournal/FlowJournal.csproj`; рядом лежит файл `Practice02.slnx`, а не
`Practice02.sln`.

**Скриншот:**

![Фактический прогон: список проектов решения после создания](assets/screenshots/1-p2/step-01.png)

На снимке вывод `dotnet sln list` сразу после шага: в решении ровно один проект,
тестовый появится только в шаге 6.

**Если пошло не так:** `MSBUILD : error MSB1003` означает, что команда запущена
в каталоге без решения; `NETSDK1045` — что установленный SDK старее платформы
`net10.0`.

### Шаг 2. Прочитать строки циклом до пустой строки

**Зачем:** сколько строк наберёт пользователь, заранее неизвестно; цикл
заканчивает ввод по пустой строке, а не по фиксированному числу.

**Выполните:** замените содержимое `src/FlowJournal/Program.cs` на текст ниже и
запустите программу, передав три строки.

```csharp
Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.WriteLine(
    "Оценки в формате «Предмет:оценка», пустая строка — конец ввода.");

var lines = new List<string>();
while (true)
{
    string? line = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(line))
    {
        break;
    }

    lines.Add(line);
}

Console.WriteLine($"прочитано строк: {lines.Count}");
```

```bash
printf 'Математика:5\nФизика:4\nХимия:три\n\n' \
    | dotnet run --project src/FlowJournal
```

**Ожидаемый вывод:**

```text
Оценки в формате «Предмет:оценка», пустая строка — конец ввода.
прочитано строк: 3
```

**Проверка:** число в последней строке совпадает с числом непустых строк на
входе; пустая строка завершила цикл через `break`, а не остановила программу
ошибкой.

**Скриншот:**

![Фактический прогон: цикл прочитал три строки и вышел по пустой](assets/screenshots/1-p2/step-02.png)

На снимке фактический запуск `dotnet run` с тремя строками на входе; в консоли
две строки, последняя сообщает `прочитано строк: 3`.

**Если пошло не так:** если убрать проверку `IsNullOrWhiteSpace`, то после
конца потока `ReadLine()` возвращает `null`, и цикл крутится бесконечно,
добавляя пустые элементы. Ввод без завершающей пустой строки программа
обрабатывает корректно: конец потока тоже даёт `null`.

### Шаг 3. Разобрать строку и отделить неверные

**Зачем:** формат `Предмет:оценка` набирает человек, и часть строк окажется
испорченной; разбор должен вернуть «не разобрано», а не исключение.

**Выполните:** создайте файл `src/FlowJournal/Journal.cs` с классом разбора.

```csharp
namespace FlowJournal;

public readonly record struct Entry(string Subject, int Grade);

public static class Journal
{
    public const int MinGrade = 2;
    public const int MaxGrade = 5;

    public static bool TryParseEntry(string? text, out Entry entry)
    {
        entry = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        int colon = text.LastIndexOf(':');
        if (colon <= 0 || colon == text.Length - 1)
        {
            return false;
        }

        string subject = text[..colon].Trim();
        string gradeText = text[(colon + 1)..].Trim();
        if (subject.Length == 0)
        {
            return false;
        }

        if (!int.TryParse(gradeText, out int grade))
        {
            return false;
        }

        if (grade < MinGrade || grade > MaxGrade)
        {
            return false;
        }

        entry = new Entry(subject, grade);
        return true;
    }
}
```

**Выполните:** добавьте первой строкой в `Program.cs` директиву
`using FlowJournal;` и замените последний `Console.WriteLine` на цикл.

```csharp
foreach (string line in lines)
{
    if (Journal.TryParseEntry(line, out Entry entry))
    {
        Console.WriteLine($"принято: {entry.Subject} — {entry.Grade}");
    }
    else
    {
        Console.WriteLine($"отклонено: {line}");
    }
}
```

```bash
printf 'Математика:5\nФизика:4\nХимия:три\n\n' \
    | dotnet run --project src/FlowJournal
```

**Ожидаемый вывод:**

```text
Оценки в формате «Предмет:оценка», пустая строка — конец ввода.
принято: Математика — 5
принято: Физика — 4
отклонено: Химия:три
```

**Проверка:** строка `Химия:три` попала в «отклонено», а две первые строки
показали предмет и оценку; `FormatException` в консоли нет.

**Скриншот:**

![Фактический прогон: две строки приняты, одна отклонена](assets/screenshots/1-p2/step-03.png)

На снимке фактический прогон после добавления класса: три строки журнала дали
два «принято» и одно «отклонено».

**Если пошло не так:** если `Химия:три` прошла как принятая, в разборе стоит
`int.Parse` вместо `int.TryParse` внутри `try`; если строка с двоеточием в
середине имени отклоняется, проверьте `LastIndexOf`: `IndexOf` возьмёт первое
двоеточие и оставит оценке лишний текст.

### Шаг 4. Посчитать сводку через foreach и continue

**Зачем:** сводку собирают одним проходом по строкам, а `continue` пропускает
неверную строку, не задвигая остаток тела в `else`.

**Выполните:** добавьте в `Journal.cs` запись `Summary` и метод `Summarize`.

```csharp
public sealed record Summary(
    int Accepted, int Rejected, decimal Average, int Min, int Max);
```

```csharp
    public static Summary Summarize(IEnumerable<string> lines)
    {
        int accepted = 0;
        int rejected = 0;
        decimal total = 0m;
        int min = MaxGrade;
        int max = MinGrade;

        foreach (string line in lines)
        {
            if (!TryParseEntry(line, out Entry entry))
            {
                rejected++;
                continue;
            }

            accepted++;
            total += entry.Grade;
            min = Math.Min(min, entry.Grade);
            max = Math.Max(max, entry.Grade);
        }

        if (accepted == 0)
        {
            return new Summary(0, rejected, 0m, 0, 0);
        }

        decimal average = Math.Round(
            total / accepted, 2, MidpointRounding.AwayFromZero);
        return new Summary(accepted, rejected, average, min, max);
    }
```

**Выполните:** замените в `Program.cs` цикл `foreach` из шага 3 на три строки
вывода.

```csharp
Summary summary = Journal.Summarize(lines);
Console.WriteLine(
    $"принято: {summary.Accepted}, отклонено: {summary.Rejected}");
Console.WriteLine($"средняя: {summary.Average:0.00}");
```

```bash
printf 'Математика:5\nФизика:4\nХимия:три\n\n' \
    | dotnet run --project src/FlowJournal
```

**Ожидаемый вывод:**

```text
Оценки в формате «Предмет:оценка», пустая строка — конец ввода.
принято: 2, отклонено: 1
средняя: 4.50
```

**Проверка:** `4.50` — это среднее по оценкам 5 и 4; добавьте четвёртую строку
`История:4`, и средняя станет `4.33`, а счётчики покажут `принято: 3`.

**Скриншот:**

![Фактический прогон: сводка по журналу из трёх строк](assets/screenshots/1-p2/step-04.png)

На снимке фактический запуск после шага 4: две строки сводки, счётчики и
средняя с двумя знаками после запятой.

**Если пошло не так:** сообщение `CS1061` о том, что у типа нет метода
`Summarize`, значит, что в `Program.cs` не добавлен `using FlowJournal;`.
Средняя вида `4.3333` говорит, что пропущен `Math.Round` с
`MidpointRounding.AwayFromZero`.

### Шаг 5. Выбрать реакцию на команду через switch

**Зачем:** после ввода журнала нужны разные отчёты, и `switch`-выражение
держит команды в одном месте, не пуская неизвестную строку в обработку.

**Выполните:** удалите из `Program.cs` строку вывода средней (её печатает
команда `avg`) и добавьте в конец файла цикл меню.

```csharp
while (true)
{
    string? command = Console.ReadLine();
    if (command == null || command == "exit")
    {
        return;
    }

    string answer = command switch
    {
        "avg" => $"средняя: {summary.Average:0.00}",
        "min" => $"минимальная: {summary.Min}",
        "max" => $"максимальная: {summary.Max}",
        _ => $"неизвестная команда: «{command}»",
    };
    Console.WriteLine(answer);
}
```

```bash
printf 'Математика:5\nФизика:4\nХимия:три\n\navg\nmin\nstat\nexit\n' \
    | dotnet run --project src/FlowJournal
```

**Ожидаемый вывод:**

```text
Оценки в формате «Предмет:оценка», пустая строка — конец ввода.
принято: 2, отклонено: 1
средняя: 4.50
минимальная: 4
неизвестная команда: «stat»
```

**Проверка:** `avg` и `min` дали по строке отчёта, `stat` попала в ветвь `_`,
`exit` завершила программу без исключения и с кодом возврата 0.

**Скриншот:**

![Фактический прогон: три команды и неизвестная команда stat](assets/screenshots/1-p2/step-05.png)

На снимке фактический прогон меню: две известные команды, отказ на `stat` и
выход по `exit`.

**Если пошло не так:** если после `exit` программа продолжает спрашивать
команду, выход стоит внутри ветви `switch`, а не в проверке `if` перед ней.
Без ветви `_` компилятор отвечает `CS8509`: выражение `switch` обязано покрывать
все значения строки, а «все остальные» как раз и задаёт `_`.

### Шаг 6. Написать тесты и прогнать их

**Зачем:** тест фиксирует правила разбора, чтобы следующая правка не пропустила
оценку `9` или строку без двоеточия.

**Выполните:** создайте проект тестов и свяжите его с программой.

```bash
dotnet new xunit -o tests/FlowJournal.Tests -f net10.0
dotnet add tests/FlowJournal.Tests reference src/FlowJournal
dotnet sln Practice02.slnx add \
    tests/FlowJournal.Tests/FlowJournal.Tests.csproj
```

**Ожидаемый вывод:**

```text
The template "xUnit Test Project" was created successfully.
Reference `..\..\src\FlowJournal\FlowJournal.csproj` added to the project.
Project `tests/FlowJournal.Tests/FlowJournal.Tests.csproj` added to the
solution.
```

Последняя строка в консоли печатается целиком; в блоке выше она перенесена,
чтобы не выходить за 80 знаков.

**Выполните:** удалите из проекта тестов файл `UnitTest1.cs` и создайте
`tests/FlowJournal.Tests/JournalTests.cs` с проверками.

```csharp
using FlowJournal;

namespace FlowJournal.Tests;

public class JournalTests
{
    [Fact]
    public void Entry_with_colon_is_parsed()
    {
        bool parsed = Journal.TryParseEntry("Математика:5", out Entry entry);

        Assert.True(parsed);
        Assert.Equal("Математика", entry.Subject);
        Assert.Equal(5, entry.Grade);
    }

    [Fact]
    public void Entry_without_colon_is_rejected()
    {
        bool parsed = Journal.TryParseEntry("Математика", out _);

        Assert.False(parsed);
    }

    [Theory]
    [InlineData("Физика:9")]
    [InlineData("Физика:1")]
    [InlineData("Физика:четыре")]
    [InlineData(":4")]
    [InlineData("Физика:")]
    [InlineData("")]
    public void Bad_entry_is_rejected(string text)
    {
        bool parsed = Journal.TryParseEntry(text, out _);

        Assert.False(parsed);
    }

    [Fact]
    public void Spaces_around_colon_are_trimmed()
    {
        bool parsed = Journal.TryParseEntry("История : 5", out Entry entry);

        Assert.True(parsed);
        Assert.Equal("История", entry.Subject);
        Assert.Equal(5, entry.Grade);
    }

    [Fact]
    public void Summary_counts_accepted_and_rejected_lines()
    {
        string[] lines = { "Математика:5", "Физика:4", "Химия:три" };

        Summary summary = Journal.Summarize(lines);

        Assert.Equal(2, summary.Accepted);
        Assert.Equal(1, summary.Rejected);
    }

    [Fact]
    public void Summary_average_is_rounded_to_hundredths()
    {
        string[] lines = { "Математика:5", "Физика:4", "Химия:4" };

        Summary summary = Journal.Summarize(lines);

        Assert.Equal(4.33m, summary.Average);
    }

    [Fact]
    public void Summary_keeps_minimum_and_maximum()
    {
        string[] lines = { "Математика:5", "Физика:3", "Химия:4" };

        Summary summary = Journal.Summarize(lines);

        Assert.Equal(3, summary.Min);
        Assert.Equal(5, summary.Max);
    }

    [Fact]
    public void Summary_of_empty_input_has_zero_statistics()
    {
        Summary summary = Journal.Summarize(Array.Empty<string>());

        Assert.Equal(0, summary.Accepted);
        Assert.Equal(0m, summary.Average);
        Assert.Equal(0, summary.Min);
        Assert.Equal(0, summary.Max);
    }
}
```

Шаблон `net10.0` подключает пространство `Xunit` глобально, поэтому `[Fact]` и
`Assert` видны без отдельной директивы. Если в вашем `.csproj` такой строки нет,
допишите `using Xunit;` первым.

```bash
dotnet test Practice02.slnx --nologo -v q
```

**Ожидаемый вывод:**

```text
Passed!  - Failed:     0, Passed:    13, Skipped:     0, Total:    13,
Duration: 139 ms - FlowJournal.Tests.dll (net10.0)
```

В консоли итоговая строка печатается одной строкой; здесь она перенесена,
чтобы не выходить за 80 знаков.

**Проверка:** в строке `Passed!` стоит `Failed: 0` и `Passed: 13`; код возврата
`dotnet test` равен 0, это видно по `echo $?` сразу после команды.

**Скриншот:**

![Фактический прогон: тесты эталона зелёные](assets/screenshots/1-p2/step-06.png)

На снимке фактический вывод `dotnet test` для решения практики: одна тестовая
сборка, тринадцать пройденных тестов, ноль упавших.

**Если пошло не так:** сообщение `CS0246` про тип `Journal` означает, что не
выполнена команда `dotnet add` с ключевым словом `reference`; красный тест на
средней при верном коде говорит, что в `Summarize` остался `decimal.Round` без
режима округления.

### Шаг 7. Проверить ошибочный ввод

**Зачем:** ради этого сценария защита и написана: человек ошибается, а программа
обязана ответить сводкой, а не упасть.

**Выполните:** запустите программу на журнале из четырёх строк, три из которых
испорчены.

```bash
printf 'Физика:9\nИстория: 5\n:4\nБез оценки\n\navg\nexit\n' \
    | dotnet run --project src/FlowJournal
```

**Ожидаемый вывод:**

```text
Оценки в формате «Предмет:оценка», пустая строка — конец ввода.
принято: 1, отклонено: 3
средняя: 5.00
```

**Проверка:** принята только строка `История: 5`, остальные три отклонены;
код возврата команды 0, слова `Unhandled exception` в выводе нет.

**Скриншот:**

![Фактический прогон: три испорченные строки отклонены](assets/screenshots/1-p2/step-07.png)

На снимке фактический запуск с оценкой `9`, пустой оценкой и строкой без
двоеточия: программа напечатала сводку и завершилась нормально.

**Если пошло не так:** `Unhandled exception: System.FormatException` в выводе
означает, что в разборе остался `int.Parse`; если оценка `9` попала в принятые,
проверьте условие `grade < MinGrade || grade > MaxGrade`.

## Варианты заданий

Контракт во всех вариантах один: строки `Предмет:оценка`, оценки от 2 до 5,
пустая строка завершает ввод, команды `avg`, `min`, `max`, `exit`. Меняются
предметная область и набор строк журнала. Столбец «Ожидаемый результат»
показывает две строки сводки и ответ на команду `avg`.

| № | Данные и предметная область | Ожидаемый результат для данных варианта |
|---|---|---|
| 1 | Школьный журнал, 5 класс: `Математика:5`, `Физика:4`, `Химия:три`, `История:4` | принято 3, отклонено 1, средняя 4.33 |
| 2 | Музыкальная школа: `Сольфеджио:5`, `Хор:5`, `Фортепиано:4`, `Гармония:` | принято 3, отклонено 1, средняя 4.67 |
| 3 | Автошкола: `Теория:5`, `Вождение:4`, `Площадка:6`, `Экзамен:4` | принято 3, отклонено 1, средняя 4.33 |
| 4 | Курсы английского: `Speaking:5`, `Listening:4`, `Writing:5`, `Reading:-1` | принято 3, отклонено 1, средняя 4.67 |
| 5 | Кулинарный техникум: `Технология:4`, `Санитария:3`, `Подача:5`, `Дегустация:четыре` | принято 3, отклонено 1, средняя 4.00 |
| 6 | Сессия колледжа: `Информатика:5`, `Право:4`, `Экономика:3`, `Философия:5` | принято 4, отклонено 0, средняя 4.25 |
| 7 | Художественная школа: `Рисунок:5`, `Живопись:4`, `Композиция:5`, `История искусств:` | принято 3, отклонено 1, средняя 4.67 |
| 8 | Спортивная секция: `Разминка:3`, `Техника:4`, `Спарринг:5`, `Зачёт:2` | принято 4, отклонено 0, средняя 3.50 |
| 9 | Медицинский колледж: `Анатомия:5`, `Фармакология:4`, `Уход:4`, `Хирургия:5` | принято 4, отклонено 0, средняя 4.50 |
| 10 | Охрана труда: `Инструктаж:5`, `Электробезопасность:4`, `Первая помощь:5`, `Практика:пять` | принято 3, отклонено 1, средняя 4.67 |
| 11 | Курсы программирования: `C#:5`, `SQL:4`, `Git:5`, `Тесты:4` | принято 4, отклонено 0, средняя 4.50 |
| 12 | Лингвистический лицей: `Латынь:4`, `Греческий:3`, `Риторика:5`, `Перевод:` | принято 3, отклонено 1, средняя 4.00 |
| 13 | Театральная студия: `Сцена:5`, `Речь:5`, `Пластика:4`, `Вокал:9` | принято 3, отклонено 1, средняя 4.67 |
| 14 | Аграрный колледж: `Растениеводство:4`, `Механизация:4`, `Экономика:5`, `Практика:3` | принято 4, отклонено 0, средняя 4.00 |
| 15 | Поварское дело: `Супы:4`, `Соусы:4`, `Десерты:5`, `Сервировка:три` | принято 3, отклонено 1, средняя 4.33 |

Приёмочный критерий варианта: программа, запущенная на строках своего
варианта, печатает те же три числа, что в столбце «Ожидаемый результат», а
команда `dotnet test Practice02.slnx --nologo -v q` остаётся зелёной.

## Критерии оценки

| Критерий | Баллы |
|---|---|
| Решение собирается, `dotnet run` запускается | 15 |
| Цикл `while` читает строки до пустой строки и выходит через `break` | 15 |
| `TryParseEntry` разбирает формат и проверяет диапазон оценок 2–5 | 20 |
| `foreach` с `continue` считает принятые и отклонённые строки | 15 |
| Средняя считается в `decimal` и округляется до сотых | 15 |
| `switch` обрабатывает команды и неизвестный ввод | 10 |
| Тесты добавлены, `dotnet test` зелёный | 10 |

## Контрольные вопросы

1. Почему ввод заканчивается пустой строкой, хотя слово `exit` программа тоже
   понимает?
2. Что вернёт `Journal.TryParseEntry("Физика:9")` и какое условие сработало
   первым?
3. Зачем в `Summarize` после `rejected++` стоит `continue`, а не `else`?
4. Почему средняя из оценок 5 и 4 печатается как `4.50`, а не `4.5`?
5. Что напечатает программа на команду `stat`, какая ветвь `switch`-выражения
   её обработает и почему цикл меню продолжится?

## Требования к репозиторию

- Проекты `src/FlowJournal` и `tests/FlowJournal.Tests` в решении
  `Practice02.slnx`.
- `dotnet build` и `dotnet test` проходят без ошибок.
- В `README.md` указаны номер варианта и команда запуска.
- Сообщения программы написаны по-русски и понятны человеку, который вводит
  журнал (результат ОК 5).

## Материалы

- [Операторы выбора](https://learn.microsoft.com/ru-ru/dotnet/csharp/language-reference/statements/selection-statements)
  — `if` и `switch`-выражение.
- [Операторы итерации](https://learn.microsoft.com/ru-ru/dotnet/csharp/language-reference/statements/iteration-statements)
  — `while`, `for`, `foreach`, `break` и `continue`.
- [Коллекции и `List<T>`](https://learn.microsoft.com/ru-ru/dotnet/api/system.collections.generic.list-1)
  — растущий список строк журнала.
- [Числовые преобразования](https://learn.microsoft.com/ru-ru/dotnet/csharp/language-reference/builtin-types/numeric-conversions)
  — `TryParse` и явные приведения.
- Эталон: `solutions/practice-02/` — 13 тестов, `dotnet test` зелёный.
