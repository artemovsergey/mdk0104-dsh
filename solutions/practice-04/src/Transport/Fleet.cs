using System.Globalization;

namespace Transport;

public static class Fleet
{
    public static Vehicle? TryCreate(string? line, out string error)
    {
        error = string.Empty;
        if (string.IsNullOrWhiteSpace(line))
        {
            error = "пустая строка";
            return null;
        }

        string[] parts = line.Split(';');
        if (parts.Length != 4)
        {
            error = "нужно ровно четыре поля через точку с запятой";
            return null;
        }

        string kind = parts[0].Trim().ToLowerInvariant();
        string route = parts[1].Trim();
        string distanceText = parts[2].Trim();
        string amountText = parts[3].Trim();

        if (!TryParseNumber(distanceText, out decimal distance))
        {
            error = $"расстояние не разобрано: «{distanceText}»";
            return null;
        }

        if (!TryParseNumber(amountText, out decimal amount))
        {
            error = $"величина не разобрана: «{amountText}»";
            return null;
        }

        if (kind != "грузовик" && amount != decimal.Truncate(amount))
        {
            error = $"для вида «{kind}» нужно целое число";
            return null;
        }

        if (kind != "грузовик" && (amount < 0 || amount > int.MaxValue))
        {
            error = $"для вида «{kind}» величина вне допустимого диапазона";
            return null;
        }

        try
        {
            return kind switch
            {
                "грузовик" => new Truck(route, distance, amount),
                "фургон" => new Van(route, distance, (int)amount),
                "срочный" => new ExpressVan(route, distance, (int)amount),
                "автобус" => new Bus(route, distance, (int)amount),
                _ => throw new ArgumentException(
                    $"неизвестный вид транспорта: «{kind}»", nameof(kind)),
            };
        }
        catch (ArgumentException problem)
        {
            error = problem.Message.Split('\n')[0].Trim();
            return null;
        }
    }

    private static bool TryParseNumber(string text, out decimal value)
    {
        return decimal.TryParse(text.Replace(',', '.'), NumberStyles.Number,
            CultureInfo.InvariantCulture, out value);
    }
}
