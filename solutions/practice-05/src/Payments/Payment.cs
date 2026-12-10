namespace Payments;

public abstract class Payment : IPriceable
{
    private readonly decimal _amount;

    protected Payment(string title, decimal amount)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException(
                "назначение платежа не может быть пустым", nameof(title));
        }

        if (amount <= 0m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(amount), amount, "сумма должна быть больше нуля");
        }

        Title = title.Trim();
        _amount = amount;
    }

    public string Title { get; }

    public virtual string Kind => "платёж";

    public decimal Amount() => _amount;

    public abstract decimal Fee();

    public decimal Total() => Amount() + Fee();

    public virtual string Report()
    {
        return $"{Kind} «{Title}»: {Total():0.00}"
            + $" (сумма {Amount():0.00}, комиссия {Fee():0.00})";
    }

    public override string ToString() => Report();
}
