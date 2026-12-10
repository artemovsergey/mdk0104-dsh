namespace OrdersApi;

public class Order
{
    public int Id { get; set; }

    public string Number { get; set; } = string.Empty;

    public string Customer { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public string ManagerComment { get; set; } = string.Empty;
}
