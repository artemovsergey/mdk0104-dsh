using System.Globalization;

namespace Payments;

public static class Ledger
{
    public static IPriceable? TryCreate(string? line, out string error)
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

        string kind = parts[0].Trim().ToLowerInvariant();
        string title = parts[1].Trim();
        string sumText = parts[2].Trim();

        decimal sum = 0m;
        bool parsed = decimal.TryParse(sumText.Replace(',', '.'),
            NumberStyles.Number, CultureInfo.InvariantCulture, out sum);
        if (!parsed)
        {
            error = $"сумма не разобрана: «{sumText}»";
            return null;
        }

        try
        {
            return kind switch
            {
                "наличные" => new CashPayment(title, sum),
                "карта" => new CardPayment(title, sum),
                "онлайн" => new OnlinePayment(title, sum),
                "перевод" => new TransferPayment(title, sum),
                "долг" => new Debt(title, sum),
                _ => throw new ArgumentException(
                    $"неизвестный вид записи: «{kind}»", nameof(kind)),
            };
        }
        catch (ArgumentException problem)
        {
            error = problem.Message.Split('\n')[0].Trim();
            return null;
        }
    }
}
