namespace Transport;

public class Van : Vehicle
{
    public const decimal RatePerKm = 28m;
    public const decimal RatePerHour = 150m;

    public Van(string route, decimal distanceKm, int hours)
        : base(route, distanceKm)
    {
        if (hours <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(hours), hours, "часы аренды должны быть больше нуля");
        }

        Hours = hours;
    }

    public int Hours { get; }

    public override string Kind => "фургон";

    public override decimal Cost()
    {
        return DistanceKm * RatePerKm + Hours * RatePerHour;
    }
}
