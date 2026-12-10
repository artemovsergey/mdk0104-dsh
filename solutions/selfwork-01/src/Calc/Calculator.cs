namespace Calc;

public static class Calculator
{
    public static double Apply(double left, double right, string operation)
    {
        return operation switch
        {
            "+" => left + right,
            "-" => left - right,
            "*" => left * right,
            "/" => right == 0
                ? throw new DivideByZeroException("Деление на ноль")
                : left / right,
            _ => throw new ArgumentException($"Неизвестная операция {operation}"),
        };
    }

    public static bool TryParseExpression(
        string text, out double left, out string operation, out double right)
    {
        left = 0;
        right = 0;
        operation = string.Empty;
        string[] parts = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 3)
        {
            return false;
        }

        if (!double.TryParse(parts[0], out left)
            || !double.TryParse(parts[2], out right))
        {
            return false;
        }

        operation = parts[1];
        return true;
    }
}
