namespace Payments;

public class CardPayment : Payment
{
    public const decimal AcquiringRate = 0.015m;

    public CardPayment(string title, decimal amount)
        : base(title, amount)
    {
    }

    public override string Kind => "картой";

    public override decimal Fee()
    {
        return Math.Round(Amount() * AcquiringRate, 2,
            MidpointRounding.AwayFromZero);
    }
}
