namespace Transport;

public class Bus : Vehicle
{
    public const decimal RatePerKm = 18m;
    public const decimal RatePerPassenger = 12m;

    public Bus(string route, decimal distanceKm, int passengers)
        : base(route, distanceKm)
    {
        if (passengers <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(passengers), passengers,
                "пассажиров должно быть больше нуля");
        }

        Passengers = passengers;
    }

    public int Passengers { get; }

    public override string Kind => "автобус";

    public override decimal Cost()
    {
        return DistanceKm * RatePerKm + Passengers * RatePerPassenger;
    }
}
