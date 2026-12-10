using Payments;

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.WriteLine("Записи в формате «вид;назначение;сумма», "
    + "пустая строка завершает ввод.");

var ledger = new List<IPriceable>();
int rejected = 0;

while (true)
{
    string? line = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(line))
    {
        break;
    }

    IPriceable? item = Ledger.TryCreate(line, out string error);
    if (item is null)
    {
        rejected++;
        Console.WriteLine($"отклонено: {line} — {error}");
        continue;
    }

    ledger.Add(item);
    Console.WriteLine($"принято: {item.Title}: {item.Amount():0.00}");
}

decimal sum = ledger.Sum(item => item.Amount());
decimal withFee = ledger.OfType<Payment>().Sum(item => item.Total());
decimal debts = ledger.OfType<Debt>().Sum(item => item.Amount());
Console.WriteLine($"записей: {ledger.Count}, отклонено: {rejected}");
Console.WriteLine($"сумма записей: {sum:0.00}");
Console.WriteLine($"платежи с комиссией: {withFee:0.00}");
Console.WriteLine($"долги: {debts:0.00}");
