using Transport;

namespace Transport.Tests;

public class TransportTests
{
    [Fact]
    public void Truck_cost_adds_tonnage()
    {
        var truck = new Truck("Москва — Тула", 185m, 4m);

        Assert.Equal(10495m, truck.Cost());
    }

    [Fact]
    public void Van_cost_adds_hours()
    {
        var van = new Van("Склад — Магазин", 45m, 4);

        Assert.Equal(1860m, van.Cost());
    }

    [Fact]
    public void Express_van_adds_urgent_fee_to_base_cost()
    {
        var express = new ExpressVan("Склад — Аэропорт", 60m, 2);

        Assert.Equal(2730m, express.Cost());
    }

    [Fact]
    public void Bus_cost_counts_passengers()
    {
        var bus = new Bus("Курск — Орёл", 150m, 40);

        Assert.Equal(3180m, bus.Cost());
    }

    [Fact]
    public void Cost_of_list_is_sum_of_actual_types()
    {
        var fleet = new List<Vehicle>
        {
            new Truck("Москва — Тула", 185m, 4m),
            new Van("Склад — Магазин", 45m, 4),
            new ExpressVan("Склад — Аэропорт", 60m, 2),
            new Bus("Курск — Орёл", 150m, 40),
        };

        Assert.Equal(18265m, fleet.Sum(vehicle => vehicle.Cost()));
    }

    [Fact]
    public void Report_uses_kind_of_actual_type()
    {
        var express = new ExpressVan("Склад — Аэропорт", 60m, 2);

        Assert.Equal("срочный фургон «Склад — Аэропорт», 60 км: 2730.00",
            express.Report());
    }

    [Fact]
    public void Base_constructor_rejects_empty_route()
    {
        Assert.Throws<ArgumentException>(() => new Truck("   ", 10m, 1m));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-20)]
    public void Base_constructor_rejects_bad_distance(decimal distance)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new Van("Склад — Магазин", distance, 4));
    }

    [Fact]
    public void Truck_rejects_zero_tonnage()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new Truck("Москва — Тула", 185m, 0m));
    }

    [Fact]
    public void TryCreate_builds_truck_from_line()
    {
        Vehicle? vehicle = Fleet.TryCreate(
            "грузовик;Москва — Тула;185;4", out string error);

        Assert.NotNull(vehicle);
        Assert.Equal(string.Empty, error);
        Assert.IsType<Truck>(vehicle);
        Assert.Equal(10495m, vehicle!.Cost());
    }

    [Fact]
    public void TryCreate_parses_comma_distance()
    {
        Vehicle? vehicle = Fleet.TryCreate(
            "автобус;Курск — Орёл;150,5;40", out _);

        Assert.NotNull(vehicle);
        Assert.Equal(150.5m, vehicle!.DistanceKm);
    }

    [Theory]
    [InlineData("самокат;Парк — Дом;3;1")]
    [InlineData("фургон;Склад — Магазин;45;4,5")]
    [InlineData("автобус;Курск — Орёл;150;сорок")]
    [InlineData("грузовик;Москва — Тула;-20;4")]
    [InlineData("грузовик;;10;1")]
    [InlineData("грузовик;Москва — Тула;10")]
    public void TryCreate_reports_bad_line(string line)
    {
        Vehicle? vehicle = Fleet.TryCreate(line, out string error);

        Assert.Null(vehicle);
        Assert.NotEmpty(error);
    }
}
