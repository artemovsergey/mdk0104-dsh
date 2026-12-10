namespace Payments;

public sealed class Debt : IPriceable
{
    public Debt(string title, decimal amount)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException(
                "назначение долга не может быть пустым", nameof(title));
        }

        if (amount <= 0m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(amount), amount, "сумма долга должна быть больше нуля");
        }

        Title = title.Trim();
        Amount = amount;
    }

    public string Title { get; }

    public decimal Amount { get; }

    decimal IPriceable.Amount() => Amount;
}
