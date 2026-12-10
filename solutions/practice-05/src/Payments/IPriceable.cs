namespace Payments;

public interface IPriceable
{
    string Title { get; }

    decimal Amount();
}
