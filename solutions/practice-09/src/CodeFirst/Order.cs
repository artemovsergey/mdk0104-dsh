namespace CodeFirst;

/// <summary>Заказ: модель Code First, по ней строится таблица.</summary>
public class Order
{
    public int Id { get; set; }

    public string Customer { get; set; } = string.Empty;

    public string Product { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public decimal Price { get; set; }

    public decimal Total => Price * Quantity;
}
