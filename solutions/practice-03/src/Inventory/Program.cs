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
