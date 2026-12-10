namespace Transport;

public sealed class ExpressVan : Van
{
    public const decimal UrgentFee = 750m;

    public ExpressVan(string route, decimal distanceKm, int hours)
        : base(route, distanceKm, hours)
    {
    }

    public override string Kind => "срочный фургон";

    public override decimal Cost()
    {
        return base.Cost() + UrgentFee;
    }
}
