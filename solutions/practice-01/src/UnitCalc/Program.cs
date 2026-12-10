using UnitCalc;

Console.OutputEncoding = System.Text.Encoding.UTF8;

Console.WriteLine(Conversions.CelsiusToFahrenheit(36.6));
Console.WriteLine(Conversions.KilometersToMeters(12.5));

if (Conversions.TryParsePrice("1 499,90", out decimal price))
{
    Console.WriteLine(price.ToString("0.00"));
    Console.WriteLine(Conversions.ApplyDiscount(price, 15).ToString("0.00"));
}
