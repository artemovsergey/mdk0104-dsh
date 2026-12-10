---
id: "2-p3"
kind: practice
number: 7
title: "Создание классов и объектов"
hours: 2
prerequisites: ["2-l3"]
outcomes: ["ПК 1.2", "ПК 1.3"]
sources: [csharp-object-oriented, csharp-properties, csharp-decimal,
  csharp-generic-collections]
file: "course/chapter-02/practice-03.md"
planned: false
---

# Практическая работа 3. Создание классов и объектов

**Тема:** класс и объект на примере складского учёта: свойства с проверкой
значения, конструктор, методы, инкапсуляция и разбор ошибочных данных.
**Аудитория:** группа ИБ-243, 3 курс, 5 семестр.
**Время:** 2 часа.
**Пререквизиты:** лекция 3 «Объектно-ориентированное программирование» —
класс, объект, поле, свойство, конструктор, инкапсуляция, исключение;
практика 2 — коллекция `List<T>` и разбор строк через `TryParse`.

## Цель работы

Написать консольную программу учёта товаров на складе. Товар описывает класс
`Product`: он сам проверяет название, цену и количество, меняет остаток только
методами прихода и списания и отказывается принимать противоречивые значения.
Испорченная строка ввода попадает в отчёт как отказ с причиной, а не как
исключение, которое завершает программу.

## Что должно получиться

К концу занятия в вашем репозитории лежит решение `Practice03.slnx` с
проектами `src/Inventory` и `tests/Inventory.Tests`; команда `dotnet test`
заканчивается строкой `Passed!`, а на пять строк ввода из шага 8 программа
печатает одну принятую позицию, четыре причины отказа и стоимость склада
`1078.80`.

## Теоретическая часть

Для работы нужны три факта из лекции 3. Класс описывает данные и правила
работы с ними, а объект — это конкретный товар, созданный по этому описанию;
в лекции об этом раздел 2. Поле хранит значение, свойство (property) даёт к
нему управляемый доступ: в блоке `set` значение проверяют и при необходимости
не принимают.

Конструктор выполняет присваивания при вызове `new` и оставляет объект в
согласованном состоянии: после него все три значения уже проверены. Чужой код
не должен обходить эти проверки, поэтому свойство `Quantity` получает закрытый
сеттер, а остаток меняют только методы `Receive` и `WriteOff`. Такой запрет и
называется инкапсуляцией, ему посвящён раздел 3 лекции.

Ошибочные данные приходят двумя путями. Тот, кто пишет код, получает
исключение: `ArgumentException` при неверном значении и его наследник
`ArgumentOutOfRangeException`, когда значение вышло из диапазона. Тот, кто
набирает строку в консоли, получает отказ с текстом причины, потому что
исключение на каждую опечатку — плохой способ общения с человеком. Правило
раздела 7 лекции: конструктор бросает исключение, когда объект нельзя создать
в корректном состоянии.

## Пошаговая реализация

### Шаг 1. Создать решение и консольный проект

**Зачем:** решение связывает консольную программу и проект тестов, чтобы одна
команда проверяла оба; имя проекта `Inventory` станет пространством имён для
классов товара и склада.

**Выполните:**

```bash
dotnet new sln -n Practice03
dotnet new console -o src/Inventory -f net10.0
dotnet sln Practice03.slnx add src/Inventory/Inventory.csproj
```

**Ожидаемый вывод:**

```text
The template "Solution File" was created successfully.
The template "Console App" was created successfully.
Project `src/Inventory/Inventory.csproj` added to the solution.
```

**Проверка:** команда `dotnet sln Practice03.slnx list` перечисляет ровно один
проект — `src/Inventory/Inventory.csproj`; рядом лежит файл `Practice03.slnx`,
а не `Practice03.sln`.

**Скриншот:**

![Фактический прогон: список проектов решения после шага 1](assets/screenshots/2-p3/step-01.png)

На снимке вывод `dotnet sln list` сразу после создания решения: в нём один
проект, тестовый появится только в шаге 7.

**Если пошло не так:** `MSBUILD : error MSB1003` означает, что команда
запущена в каталоге без файла решения; `NETSDK1045` — что установленный SDK
старше платформы `net10.0`.

### Шаг 2. Сохранить название и цену в полях класса

**Зачем:** название и цену вводит человек, и правило проверки должно жить рядом
с данными, а не повторяться в каждом месте программы, где эти значения
появляются.

**Выполните:** создайте файл `src/Inventory/Product.cs` с классом товара.

```csharp
namespace Inventory;

public class Product
{
    private string _name = string.Empty;
    private decimal _price;

    public string Name
    {
        get => _name;
        set
        {
            string trimmed = (value ?? string.Empty).Trim();
            if (trimmed.Length == 0)
            {
                throw new ArgumentException(
                    "название товара не может быть пустым", nameof(value));
            }

            _name = trimmed;
        }
    }

    public decimal Price
    {
        get => _price;
        set
        {
            if (value <= 0m)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(value), value, "цена должна быть больше нуля");
            }

            _price = Math.Round(value, 2, MidpointRounding.AwayFromZero);
        }
    }
}
```

**Выполните:** замените `src/Inventory/Program.cs`: товар собирается
инициализатором объекта, а неверное название создаётся внутри `try`.

```csharp
using Inventory;

var flour = new Product { Name = "  Мука  ", Price = 89.899m };
Console.WriteLine($"товар: «{flour.Name}», цена {flour.Price:0.00}");

try
{
    var broken = new Product { Name = "  ", Price = 10m };
    Console.WriteLine($"товар создан: {broken.Name}");
}
catch (ArgumentException problem)
{
    Console.WriteLine($"отказ: {problem.Message}");
}
```

```bash
dotnet run --project src/Inventory
```

**Ожидаемый вывод:**

```text
товар: «Мука», цена 89.90
отказ: название товара не может быть пустым (Parameter 'value')
```

**Проверка:** название напечатано без пробелов по краям, а цена округлена до
`89.90`, хотя в коде стояло `89.899`. Вторая строка — отказ сеттера `Name` на
пустом имени. Уберите `try` и `catch`, запустите снова и убедитесь, что
программа завершается с `Unhandled exception` и тем же текстом: проверка стоит
в сеттере, а не в программе.

**Скриншот:**

![Фактический прогон: проверка в сеттере отклоняет пустое название](assets/screenshots/2-p3/step-02.png)

На снимке фактический запуск: цена округлилась до двух знаков, пустое название
отклонено сообщением `ArgumentException`.

**Если пошло не так:** `CS0246` про тип `Product` значит, что в `Program.cs`
нет строки `using Inventory;`. Если в выводе остались пробелы вокруг названия,
проверьте `Trim()` внутри сеттера; если цена напечатана как `89.9`, потерян
`Math.Round`.

### Шаг 3. Проверить все три значения в конструкторе

**Зачем:** у класса без конструктора объект создаётся инициализатором, и
проверки вызываются только для тех свойств, которые кто-то вспомнил заполнить.
Конструктор требует три значения сразу, а закрытый сеттер `Quantity` не даёт
менять остаток в обход методов.

**Выполните:** добавьте в класс константу, поле, конструктор и свойство
`Quantity`, затем переопределите `ToString`. Ниже файл
`src/Inventory/Product.cs` целиком после правки.

```csharp
namespace Inventory;

public class Product
{
    public const int MaxQuantity = 10_000;

    private string _name = string.Empty;
    private decimal _price;
    private int _quantity;

    public Product(string name, decimal price, int quantity)
    {
        Name = name;
        Price = price;
        Quantity = quantity;
    }

    public string Name
    {
        get => _name;
        set
        {
            string trimmed = (value ?? string.Empty).Trim();
            if (trimmed.Length == 0)
            {
                throw new ArgumentException(
                    "название товара не может быть пустым", nameof(value));
            }

            _name = trimmed;
        }
    }

    public decimal Price
    {
        get => _price;
        set
        {
            if (value <= 0m)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(value), value, "цена должна быть больше нуля");
            }

            _price = Math.Round(value, 2, MidpointRounding.AwayFromZero);
        }
    }

    public int Quantity
    {
        get => _quantity;
        private set
        {
            if (value < 0 || value > MaxQuantity)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(value), value,
                    $"количество должно быть от 0 до {MaxQuantity}");
            }

            _quantity = value;
        }
    }

    public override string ToString()
    {
        return $"{Name}: {Quantity} x {Price:0.00}";
    }
}
```

**Выполните:** замените `Program.cs` на три попытки создать товар.

```csharp
using Inventory;

var flour = new Product("  Мука  ", 89.899m, 12);
Console.WriteLine(flour);

try
{
    var sugar = new Product("Сахар", 0m, 5);
    Console.WriteLine(sugar);
}
catch (ArgumentException problem)
{
    Console.WriteLine($"отказ: {problem.Message}");
}

try
{
    var salt = new Product("Соль", 19m, -1);
    Console.WriteLine(salt);
}
catch (ArgumentException problem)
{
    Console.WriteLine($"отказ: {problem.Message}");
}
```

```bash
dotnet run --project src/Inventory
```

**Ожидаемый вывод:**

```text
Мука: 12 x 89.90
отказ: цена должна быть больше нуля (Parameter 'value')
Actual value was 0.
отказ: количество должно быть от 0 до 10000 (Parameter 'value')
Actual value was -1.
```

**Проверка:** первая строка печатает товар через `ToString`, две следующие
пары строк — отказы конструктора. Строка `Actual value was 0.` приходит от
`ArgumentOutOfRangeException` вместе с отвергнутым значением. Напишите в
`Program.cs` строку `flour.Quantity = 999;` и убедитесь, что проект не
собирается: свойство закрыто модификатором `private set`.

**Скриншот:**

![Фактический прогон: конструктор отклоняет нулевую цену и минус в количестве](assets/screenshots/2-p3/step-03.png)

На снимке фактический прогон: товар создан с тремя проверенными значениями,
две попытки с неверными данными отклонены конструктором.

**Если пошло не так:** `CS0200` на строке `flour.Quantity = 999;` — это и есть
инкапсуляция: остаток меняют методы, а не присваивание. `CS1729` означает, что
конструктор вызван не с тремя аргументами; `CS7036` — что пропущен один из них.

### Шаг 4. Добавить методы прихода и списания

**Зачем:** остаток меняется двумя операциями, и каждая проверяет свой аргумент:
списать больше, чем лежит на складе, нельзя, потому что отрицательный остаток
попадает в отчёт как настоящий товар.

**Выполните:** вставьте в класс `Product` перед `ToString` свойство `Total`,
признак `IsEmpty` и два метода.

```csharp
    public decimal Total => Price * Quantity;

    public bool IsEmpty => Quantity == 0;

    public void Receive(int count)
    {
        if (count <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(count), count, "приход должен быть больше нуля");
        }

        Quantity = Quantity + count;
    }

    public void WriteOff(int count)
    {
        if (count <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(count), count, "списание должно быть больше нуля");
        }

        if (count > Quantity)
        {
            throw new InvalidOperationException(
                $"нельзя списать {count}: на складе {Quantity}");
        }

        Quantity = Quantity - count;
    }
```

**Выполните:** добавьте стоимость в `ToString` и замените `Program.cs` на
сценарий прихода и списания.

```csharp
    public override string ToString()
    {
        return $"{Name}: {Quantity} x {Price:0.00} = {Total:0.00}";
    }
```

```csharp
using Inventory;

var flour = new Product("Мука", 89.90m, 12);
Console.WriteLine($"всего на складе: {flour.Total:0.00}");

flour.Receive(8);
flour.WriteOff(5);
Console.WriteLine(flour);
Console.WriteLine($"всего на складе: {flour.Total:0.00}");

try
{
    flour.WriteOff(100);
}
catch (InvalidOperationException problem)
{
    Console.WriteLine($"отказ: {problem.Message}");
}
```

```bash
dotnet run --project src/Inventory
```

**Ожидаемый вывод:**

```text
всего на складе: 1078.80
Мука: 15 x 89.90 = 1348.50
всего на складе: 1348.50
отказ: нельзя списать 100: на складе 15
```

**Проверка:** 12 + 8 - 5 = 15, и обе строки стоимости дают
`15 × 89.90 = 1348.50`. После отказа количество осталось 15, программа
напечатала отказ и завершилась с кодом 0.

**Скриншот:**

![Фактический прогон: приход, списание и отказ списать больше остатка](assets/screenshots/2-p3/step-04.png)

На снимке фактический прогон: остаток вырос до 15, стоимость пересчиталась,
списание 100 отклонено сообщением `InvalidOperationException`.

**Если пошло не так:** если после отказа остаток всё-таки уменьшился, проверка
`count > Quantity` стоит после присваивания; если стоимость напечатана как
`0.00`, свойство `Total` объявлено с сеттером и осталось пустым полем.

### Шаг 5. Отделить ошибочные строки методом TryCreate

**Зачем:** строка из консоли бывает испорченной, и исключение на каждую
опечатку превращается в аварию программы. `TryCreate` возвращает `null` и текст
причины, поэтому вызывающий код сам решает, что показать человеку.

**Выполните:** добавьте первой строкой в `Product.cs` директиву
`using System.Globalization;` и вставьте в класс статический метод `TryCreate`.

```csharp
using System.Globalization;
```

```csharp
    public static Product? TryCreate(string? line, out string error)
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

        if (!decimal.TryParse(parts[1].Trim().Replace(',', '.'),
            NumberStyles.Number, CultureInfo.InvariantCulture,
            out decimal price))
        {
            error = $"цена не разобрана: «{parts[1].Trim()}»";
            return null;
        }

        if (!int.TryParse(parts[2].Trim(), out int quantity))
        {
            error = $"количество не разобрано: «{parts[2].Trim()}»";
            return null;
        }

        try
        {
            return new Product(parts[0], price, quantity);
        }
        catch (ArgumentException problem)
        {
            error = problem.Message.Split('\n')[0].Trim();
            return null;
        }
    }
```

**Выполните:** замените `Program.cs` на разбор четырёх строк.

```csharp
using Inventory;

string[] lines =
{
    "Мука;89,90;12",
    "Сахар; 0 ;5",
    "Соль;19;много",
    "Специи;74.50;3;лишнее",
};

foreach (string line in lines)
{
    Product? product = Product.TryCreate(line, out string error);
    if (product is null)
    {
        Console.WriteLine($"отклонено: {line} — {error}");
    }
    else
    {
        Console.WriteLine($"принято: {product}");
    }
}
```

```bash
dotnet run --project src/Inventory
```

**Ожидаемый вывод:**

```text
принято: Мука: 12 x 89.90 = 1078.80
отклонено: Сахар; 0 ;5 — цена должна быть больше нуля (Parameter 'value')
отклонено: Соль;19;много — количество не разобрано: «много»
отклонено: Специи;74.50;3;лишнее — нужно ровно три поля через точку с
запятой
```

Последняя строка в консоли печатается целиком; в блоке выше она перенесена,
чтобы не выходить за 80 знаков.

**Проверка:** принята одна строка, три отклонены, и причины разные: ноль в
цене, текст вместо количества, лишнее поле. Слова `FormatException` в выводе
нет, потому что числа разбирает `TryParse`, а отказы сеттеров пойманы в
`catch`.

**Скриншот:**

![Фактический прогон: три испорченные строки отклонены с разными причинами](assets/screenshots/2-p3/step-05.png)

На снимке фактический прогон разбора: годная строка принята, три строки
получили отказ с текстом, объясняющим причину.

**Если пошло не так:** если `Мука;89,90;12` отклонена как «цена не разобрана»,
проверьте `Replace(',', '.')`: `decimal.TryParse` с `InvariantCulture` ждёт
точку. Если сообщение об отказе занимает две строки, значит в `error` попало
всё сообщение исключения, а не первая строка после `Split`.

### Шаг 6. Собрать склад и напечатать сводку

**Зачем:** товаров много, и держать их в отдельных переменных нельзя.
Класс `Warehouse` хранит коллекцию, сам считает стоимость и не пропускает
второй товар с тем же именем.

**Выполните:** создайте файл `src/Inventory/Warehouse.cs`.

```csharp
namespace Inventory;

public class Warehouse
{
    private readonly List<Product> _products = new();

    public IReadOnlyList<Product> Products => _products;

    public int Count => _products.Count;

    public decimal Total => _products.Sum(product => product.Total);

    public void Add(Product product)
    {
        ArgumentNullException.ThrowIfNull(product);
        if (Find(product.Name) is not null)
        {
            throw new InvalidOperationException(
                $"товар «{product.Name}» уже есть на складе");
        }

        _products.Add(product);
    }

    public Product? Find(string name)
    {
        return _products.FirstOrDefault(product => string.Equals(
            product.Name, name, StringComparison.OrdinalIgnoreCase));
    }
}
```

**Выполните:** замените `Program.cs` на чтение строк до пустой строки.

```csharp
using Inventory;

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.WriteLine(
    "Товары в формате «Название;цена;количество», "
    + "пустая строка завершает ввод.");

var warehouse = new Warehouse();
int rejected = 0;

while (true)
{
    string? line = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(line))
    {
        break;
    }

    Product? product = Product.TryCreate(line, out string error);
    if (product is null)
    {
        rejected++;
        Console.WriteLine($"отклонено: {line} — {error}");
        continue;
    }

    try
    {
        warehouse.Add(product);
        Console.WriteLine($"принято: {product}");
    }
    catch (InvalidOperationException problem)
    {
        rejected++;
        Console.WriteLine($"отклонено: {line} — {problem.Message}");
    }
}

Console.WriteLine($"позиций: {warehouse.Count}, отклонено: {rejected}");
Console.WriteLine($"стоимость склада: {warehouse.Total:0.00}");
```

```bash
printf 'Мука;89,90;12\nСахар;120;5\nСоль;19;40\n\n' \
    | dotnet run --project src/Inventory
```

**Ожидаемый вывод:**

```text
Товары в формате «Название;цена;количество», пустая строка завершает ввод.
принято: Мука: 12 x 89.90 = 1078.80
принято: Сахар: 5 x 120.00 = 600.00
принято: Соль: 40 x 19.00 = 760.00
позиций: 3, отклонено: 0
стоимость склада: 2438.80
```

**Проверка:** сумма трёх принятых строк `1078.80 + 600.00 + 760.00` совпадает
со строкой «стоимость склада», а число позиций равно числу строк «принято».
Запустите программу без ввода, передав пустой поток: `dotnet run --project
src/Inventory < /dev/null` напечатает `позиций: 0` и стоимость `0.00`.

**Скриншот:**

![Фактический прогон: три товара приняты, сводка по складу](assets/screenshots/2-p3/step-06.png)

На снимке фактический прогон с тремя строками на входе: три строки «принято»,
счётчик позиций и стоимость склада.

**Если пошло не так:** `CS1061` про метод `Add` означает, что в `Program.cs`
нет `using Inventory;`. Если второй товар с тем же именем попадает на склад,
метод `Add` вызван без проверки `Find`; если `InvalidOperationException` валит
программу, вызов `warehouse.Add` стоит вне `try`.

### Шаг 7. Написать тесты и прогнать их

**Зачем:** тест фиксирует правила проверки — пустое имя, нулевая цена, списание
больше остатка, — и следующая правка класса не сможет нарушить их молча.

**Выполните:** создайте проект тестов, свяжите его с программой, добавьте в
решение и удалите шаблонный файл.

```bash
dotnet new xunit -o tests/Inventory.Tests -f net10.0
dotnet add tests/Inventory.Tests reference src/Inventory
dotnet sln Practice03.slnx add \
    tests/Inventory.Tests/Inventory.Tests.csproj
rm tests/Inventory.Tests/UnitTest1.cs
```

**Ожидаемый вывод:**

```text
The template "xUnit Test Project" was created successfully.
Reference `..\..\src\Inventory\Inventory.csproj` added to the project.
Project `tests/Inventory.Tests/Inventory.Tests.csproj` added to the
solution.
```

Строка `Project` с путём к тестовому проекту печатается в консоли одной
строкой; здесь она разбита, чтобы уложиться в 80 знаков.

**Выполните:** создайте файл `tests/Inventory.Tests/ProductTests.cs`.

```csharp
using Inventory;

namespace Inventory.Tests;

public class ProductTests
{
    [Fact]
    public void Name_is_trimmed()
    {
        var product = new Product("  Мука  ", 89.90m, 12);

        Assert.Equal("Мука", product.Name);
    }

    [Fact]
    public void Empty_name_is_rejected()
    {
        Assert.Throws<ArgumentException>(
            () => new Product("   ", 10m, 1));
    }

    [Fact]
    public void Price_is_rounded_to_kopecks()
    {
        var product = new Product("Мука", 89.899m, 1);

        Assert.Equal(89.90m, product.Price);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-250)]
    public void Non_positive_price_is_rejected(decimal price)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new Product("Мука", price, 1));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(10001)]
    public void Quantity_out_of_range_is_rejected(int quantity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new Product("Соль", 19m, quantity));
    }

    [Fact]
    public void WriteOff_reduces_quantity_and_total()
    {
        var product = new Product("Мука", 89.90m, 12);

        product.WriteOff(5);

        Assert.Equal(7, product.Quantity);
        Assert.Equal(629.30m, product.Total);
    }

    [Fact]
    public void WriteOff_more_than_stock_is_rejected()
    {
        var product = new Product("Мука", 89.90m, 12);

        Assert.Throws<InvalidOperationException>(() => product.WriteOff(13));
        Assert.Equal(12, product.Quantity);
    }

    [Fact]
    public void Receive_raises_quantity()
    {
        var product = new Product("Сахар", 120m, 5);

        product.Receive(8);

        Assert.Equal(13, product.Quantity);
    }

    [Fact]
    public void TryCreate_parses_comma_price()
    {
        Product? product = Product.TryCreate(
            "Мука;89,90;12", out string error);

        Assert.NotNull(product);
        Assert.Equal(string.Empty, error);
        Assert.Equal(89.90m, product!.Price);
        Assert.Equal(12, product.Quantity);
    }

    [Theory]
    [InlineData("Мука;89,90")]
    [InlineData("Мука;дорого;12")]
    [InlineData("Мука;89,90;много")]
    [InlineData(";89,90;12")]
    public void TryCreate_reports_bad_line(string line)
    {
        Product? product = Product.TryCreate(line, out string error);

        Assert.Null(product);
        Assert.NotEmpty(error);
    }

    [Fact]
    public void Warehouse_sums_product_totals()
    {
        var warehouse = new Warehouse();
        warehouse.Add(new Product("Мука", 89.90m, 12));
        warehouse.Add(new Product("Сахар", 120m, 5));

        Assert.Equal(1678.80m, warehouse.Total);
        Assert.Equal(2, warehouse.Count);
    }

    [Fact]
    public void Warehouse_rejects_duplicate_name()
    {
        var warehouse = new Warehouse();
        warehouse.Add(new Product("Мука", 89.90m, 12));

        Assert.Throws<InvalidOperationException>(
            () => warehouse.Add(new Product("мука", 100m, 1)));
    }
}
```

Шаблон `net10.0` подключает пространство `Xunit` глобально, поэтому `[Fact]` и
`Assert` видны без отдельной директивы. Если в вашем `.csproj` такой строки нет,
допишите `using Xunit;` первым.

```bash
dotnet test Practice03.slnx --nologo -v q
```

**Ожидаемый вывод:**

```text
Passed!  - Failed:     0, Passed:    18, Skipped:     0, Total:    18,
Duration: 120 ms - Inventory.Tests.dll (net10.0)
```

В консоли итоговая строка печатается одной строкой; здесь она перенесена,
чтобы не выходить за 80 знаков. Число миллисекунд зависит от запуска.

**Проверка:** в строке `Passed!` стоит `Failed: 0` и `Passed: 18`, а код
возврата команды равен 0. Восемнадцать проверок складываются из двенадцати
методов: три метода `[Theory]` дают три, два и четыре случая, остальные девять
методов проверяют по одному правилу класса.

**Скриншот:**

![Фактический прогон: тесты эталона зелёные](assets/screenshots/2-p3/step-07.png)

На снимке фактический вывод `dotnet test` для решения практики: одна тестовая
сборка, восемнадцать пройденных проверок, ноль упавших.

**Если пошло не так:** `CS0246` про тип `Product` означает, что не выполнена
команда `dotnet add tests/Inventory.Tests reference src/Inventory`. Проверка
`Assert.Equal(89.90m, product.Price)` не собирается, если у литерала потерян
суффикс `m`: без него `89.90` — это `double`. Красный тест
`WriteOff_more_than_stock_is_rejected` при верной логике класса говорит,
что остаток меняется до проверки.

### Шаг 8. Проверить ошибочный ввод

**Зачем:** ради этого сценария и написаны проверки: человек ошибается, а
программа обязана напечатать сводку, а не завершиться исключением.

**Выполните:** запустите программу на пяти строках, четыре из которых
испорчены по-разному.

```bash
printf 'Мука;89,90;12\nСахар;0;5\nСоль;19;много\n;89,90;12\nМука;100;3\n\n' \
    | dotnet run --project src/Inventory
```

**Ожидаемый вывод:**

```text
Товары в формате «Название;цена;количество», пустая строка завершает ввод.
принято: Мука: 12 x 89.90 = 1078.80
отклонено: Сахар;0;5 — цена должна быть больше нуля (Parameter 'value')
отклонено: Соль;19;много — количество не разобрано: «много»
отклонено: ;89,90;12 — название товара не может быть пустым (Parameter 'value')
отклонено: Мука;100;3 — товар «Мука» уже есть на складе
позиций: 1, отклонено: 4
стоимость склада: 1078.80
```

**Проверка:** принята одна позиция, у четырёх отказов разные причины: цена,
разбор числа, пустое название и повтор товара. Код возврата команды 0, слов
`Unhandled exception` в выводе нет.

**Скриншот:**

![Фактический прогон: четыре испорченные строки отклонены](assets/screenshots/2-p3/step-08.png)

На снимке фактический запуск с нулевой ценой, текстом вместо количества,
пустым названием и повтором товара: программа напечатала сводку и
завершилась нормально.

**Если пошло не так:** если программа падает на строке `Сахар;0;5`, метод
`TryCreate` не ловит `ArgumentException` вокруг `new Product`. Если повтор
`Мука;100;3` попал в принятые, `Add` не ищет товар с таким именем. Если
количество `999999` принимается, в сеттере `Quantity` нет верхней границы.

## Варианты заданий

Контракт во всех вариантах один: строки `Название;цена;количество`, цена в
рублях с копейками через запятую или точку, количество — целое число от 0 до
10000, пустая строка завершает ввод, повтор названия отклоняется. Меняются
предметная область и набор строк. Столбец «Ожидаемый результат» показывает две
последние строки сводки.

| № | Данные и предметная область | Ожидаемый результат для данных варианта |
|---|---|---|
| 1 | Продуктовый магазин: `Мука;89,90;12`, `Сахар;120;5`, `Соль;19;40`, `Специи;-3;2` | позиций 3, отклонено 1, склад 2438.80 |
| 2 | Аптечный пункт: `Бинт;45,50;30`, `Аспирин;210;10`, `Маска;12;100`, `Йод;60;минус` | позиций 3, отклонено 1, склад 4665.00 |
| 3 | Хозяйственный отдел: `Мыло;59,90;24`, `Порошок;349;8`, `Губка;23,50;50`, `Ведро;0;3` | позиций 3, отклонено 1, склад 5404.60 |
| 4 | Зоомагазин: `Корм;1249,90;6`, `Наполнитель;560;9`, `Игрушка;189,50;15`, `Поводок;450;17;лишнее` | позиций 3, отклонено 1, склад 15381.90 |
| 5 | Канцтовары: `Ручка;35,80;100`, `Бумага;420;12`, `Степлер;560;4`, `Клей;89;2;брак;поле` | позиций 3, отклонено 1, склад 10860.00 |
| 6 | Склад автозапчастей: `Фильтр;890;7`, `Масло;2450,50;5`, `Свеча;640;16`, `Колодки;1700;` | позиций 3, отклонено 1, склад 28722.50 |
| 7 | Кофейня: `Зерно;1150,00;9`, `Сироп;420,90;14`, `Стакан;5,50;400`, `Молоко;89,90;0` | позиций 4, отклонено 0, склад 18442.60 |
| 8 | Магазин электроники: `Кабель;399;25`, `Мышь;1290,50;8`, `Клавиатура;3490;4`, `Наушники;2190;-2` | позиций 3, отклонено 1, склад 34259.00 |
| 9 | Спорттовары: `Мяч;1590;6`, `Скакалка;450,50;12`, `Гантель;1100;10`, `Коврик;899;` | позиций 3, отклонено 1, склад 25946.00 |
| 10 | Стройматериалы: `Цемент;420,50;40`, `Песок;350;20`, `Краска;890,90;15`, `Гипсокартон;740;8;лишнее` | позиций 3, отклонено 1, склад 37183.50 |
| 11 | Книжный магазин: `Учебник;790,50;14`, `Роман;560;22`, `Атлас;1240;5`, `Словарь;дорого;3` | позиций 3, отклонено 1, склад 29587.00 |
| 12 | Химчистка: `Пятновыводитель;340,90;11`, `Парфюм;560;7`, `Мешки;12,40;200`, `Мыло;90;двадцать` | позиций 3, отклонено 1, склад 10149.90 |
| 13 | Цветочный магазин: `Роза;190,50;60`, `Лента;45;30`, `Упаковка;120,80;25`, `Ваза;-10;4` | позиций 3, отклонено 1, склад 15800.00 |
| 14 | Расходники кабинета: `Тонер;2890;3`, `Бумага;420,60;40`, `Картридж;1450,50;5`, `Вата;12;999999` | позиций 3, отклонено 1, склад 32746.50 |
| 15 | Прокат инвентаря: `Велосипед;18900;3`, `Шлем;2350,50;6`, `Фонарь;690;10`, `Замок;450;0` | позиций 4, отклонено 0, склад 77703.00 |

Приёмочный критерий варианта: программа, запущенная на строках своего
варианта, печатает те же три числа, что в столбце «Ожидаемый результат», а
команда `dotnet test Practice03.slnx --nologo -v q` остаётся зелёной.

## Критерии оценки

| Критерий | Баллы |
|---|---|
| Решение собирается, `dotnet run` запускается | 10 |
| Класс `Product` держит состояние в приватных полях, свойства проверяют значения | 20 |
| Конструктор проверяет три значения, `Quantity` меняется только методами | 20 |
| `Receive`, `WriteOff` и `Total` работают и не пропускают противоречий | 15 |
| `TryCreate` разбирает строку и возвращает причину отказа без исключения | 20 |
| Тесты добавлены, `dotnet test` зелёный | 15 |

## Контрольные вопросы

1. Почему у свойства `Quantity` стоит `private set`, а у `Name` и `Price`
   сеттеры открыты?
2. Зачем конструктор присваивает значения через свойства, а не прямо в поля
   `_name`, `_price` и `_quantity`?
3. Чем `Product.TryCreate` удобнее для вызывающего кода, чем `new Product` с
   обработкой исключения снаружи?
4. Почему `Total` объявлено как `=> Price * Quantity` без поля, и что
   изменится, если сохранить стоимость в поле при создании объекта?
5. Где ловится `InvalidOperationException` и почему его не ловит `TryCreate`?

## Требования к репозиторию

- Проекты `src/Inventory` и `tests/Inventory.Tests` в решении
  `Practice03.slnx`.
- `dotnet build` и `dotnet test` проходят без ошибок.
- В `README.md` указаны номер варианта и команда запуска.
- Сообщения об отказах написаны по-русски: человек, который вводит строки,
  понимает причину без чтения кода (результат ПК 1.3).

## Материалы

- [Объектно-ориентированное программирование в C#](https://learn.microsoft.com/ru-ru/dotnet/csharp/fundamentals/object-oriented/)
  — класс, объект, инкапсуляция.
- [Свойства в C#](https://learn.microsoft.com/ru-ru/dotnet/csharp/programming-guide/classes-and-structs/properties)
  — свойство с проверкой значения в сеттере.
- [Типы в C#](https://learn.microsoft.com/ru-ru/dotnet/csharp/fundamentals/types/)
  — ссылочные типы и значение `null`.
- [Тип decimal](https://learn.microsoft.com/ru-ru/dotnet/csharp/language-reference/builtin-types/floating-point-numeric-types)
  — цена и копейки без погрешности.
- [Коллекция List<T>](https://learn.microsoft.com/ru-ru/dotnet/api/system.collections.generic.list-1)
  — список товаров на складе.
- Эталон: `solutions/practice-03/` — 18 проверок, `dotnet test` зелёный.
