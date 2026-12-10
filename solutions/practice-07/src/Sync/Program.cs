using CashDesk;

var account = new Account(1000m);
var tasks = new List<Task>();
for (int i = 0; i < 6; i++)
{
    string name = $"касса {i + 1}";
    tasks.Add(Task.Run(() => account.TryWithdraw(name, 200m)));
}

await Task.WhenAll(tasks);
Console.WriteLine($"остаток: {account.Balance:0.00}");
Console.WriteLine($"операций: {account.LogCount}");
Console.WriteLine($"списаний: {account.SuccessCount}");
