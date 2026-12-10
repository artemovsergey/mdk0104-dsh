namespace Payments;

public sealed class CashPayment : Payment
{
    public CashPayment(string title, decimal amount)
        : base(title, amount)
    {
    }

    public override string Kind => "наличные";

    public override decimal Fee() => 0m;
}
