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
