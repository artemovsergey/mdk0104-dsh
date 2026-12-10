namespace Transport;

public abstract class Vehicle
{
    protected Vehicle(string route, decimal distanceKm)
    {
        if (string.IsNullOrWhiteSpace(route))
        {
            throw new ArgumentException(
                "маршрут не может быть пустым", nameof(route));
        }

        if (distanceKm <= 0m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(distanceKm), distanceKm,
                "расстояние должно быть больше нуля");
        }

        Route = route.Trim();
        DistanceKm = distanceKm;
    }

    public string Route { get; }

    public decimal DistanceKm { get; }

    public virtual string Kind => "транспорт";

    public abstract decimal Cost();

    public virtual string Report()
    {
        return $"{Kind} «{Route}», {DistanceKm:0.#} км: {Cost():0.00}";
    }
}
