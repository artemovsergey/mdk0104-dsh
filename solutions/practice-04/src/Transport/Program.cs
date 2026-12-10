using Transport;

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.WriteLine(
    "Перевозки в формате «вид;маршрут;км;величина», "
    + "пустая строка завершает ввод.");

var fleet = new List<Vehicle>();
int rejected = 0;

while (true)
{
    string? line = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(line))
    {
        break;
    }

    Vehicle? vehicle = Fleet.TryCreate(line, out string error);
    if (vehicle is null)
    {
        rejected++;
        Console.WriteLine($"отклонено: {line} — {error}");
        continue;
    }

    fleet.Add(vehicle);
    Console.WriteLine($"принято: {vehicle.Report()}");
}

decimal total = fleet.Sum(vehicle => vehicle.Cost());
Console.WriteLine($"рейсов: {fleet.Count}, отклонено: {rejected}");
Console.WriteLine($"стоимость перевозок: {total:0.00}");
