using Calc;

if (!Calculator.TryParseExpression("12 / 4", out double left, out string op, out double right))
{
    Console.WriteLine("Не удалось разобрать выражение");
    return;
}

Console.WriteLine($"{left} {op} {right} = {Calculator.Apply(left, right, op)}");
