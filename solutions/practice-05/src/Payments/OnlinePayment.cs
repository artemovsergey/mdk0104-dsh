namespace Payments;

public sealed class OnlinePayment : CardPayment
{
    public const decimal ServiceFee = 20m;

    public OnlinePayment(string title, decimal amount)
        : base(title, amount)
    {
    }

    public override string Kind => "онлайн";

    public override decimal Fee() => base.Fee() + ServiceFee;
}
