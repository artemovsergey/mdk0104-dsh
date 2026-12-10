namespace UnitCalc;

/// <summary>
/// Преобразования, которые студент пишет на практике 1.
/// </summary>
public static class Conversions
{
    /// <summary>Переводит градусы Цельсия в градусы Фаренгейта.</summary>
    public static double CelsiusToFahrenheit(double celsius)
    {
        return celsius * 9 / 5 + 32;
    }

    /// <summary>Переводит километры в метры: значение может выйти за int.</summary>
    public static long KilometersToMeters(double kilometers)
    {
        double meters = kilometers * 1000;
        if (meters > long.MaxValue)
        {
            throw new OverflowException("Слишком большое расстояние");
        }

        return (long)Math.Round(meters);
    }

    /// <summary>Разбирает цену из строки с точкой или запятой.</summary>
    public static bool TryParsePrice(string text, out decimal price)
    {
        string normalized = text
            .Replace(",", ".")
            .Replace("\u00a0", string.Empty)
            .Replace(" ", string.Empty);
        return decimal.TryParse(
            normalized,
            System.Globalization.NumberStyles.Number,
            System.Globalization.CultureInfo.InvariantCulture,
            out price);
    }

    /// <summary>Считает цену со скидкой и округляет до копеек.</summary>
    public static decimal ApplyDiscount(decimal price, int percent)
    {
        if (percent < 0 || percent > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(percent));
        }

        decimal factor = (100 - percent) / 100m;
        return Math.Round(price * factor, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>Сумма баллов с проверкой переполнения.</summary>
    public static int SumScores(int[] scores)
    {
        int sum = 0;
        foreach (int score in scores)
        {
            sum = checked(sum + score);
        }

        return sum;
    }
}
