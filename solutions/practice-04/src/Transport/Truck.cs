namespace Transport;

public class Truck : Vehicle
{
    public const decimal RatePerKm = 55m;
    public const decimal RatePerTon = 80m;

    public Truck(string route, decimal distanceKm, decimal tons)
        : base(route, distanceKm)
    {
        if (tons <= 0m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(tons), tons, "груз должен быть больше нуля");
        }

        Tons = tons;
    }

    public decimal Tons { get; }

    public override string Kind => "грузовик";

    public override decimal Cost()
    {
        return DistanceKm * RatePerKm + Tons * RatePerTon;
    }
}
