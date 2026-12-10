namespace Payments;

public sealed class TransferPayment : Payment
{
    public const decimal TransferRate = 0.01m;
    public const decimal MinimumFee = 30m;

    public TransferPayment(string title, decimal amount)
        : base(title, amount)
    {
    }

    public override string Kind => "переводом";

    public override decimal Fee()
    {
        decimal percent = Math.Round(Amount() * TransferRate, 2,
            MidpointRounding.AwayFromZero);
        return Math.Max(MinimumFee, percent);
    }
}
