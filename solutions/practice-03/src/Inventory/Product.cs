namespace Inventory;

public class Product
{
    public const int MaxQuantity = 10_000;

    private string _name = string.Empty;
    private decimal _price;
    private int _quantity;

    public Product(string name, decimal price, int quantity)
    {
        Name = name;
        Price = price;
        Quantity = quantity;
    }

    public string Name
    {
        get => _name;
        set
        {
            string trimmed = (value ?? string.Empty).Trim();
            if (trimmed.Length == 0)
            {
                throw new ArgumentException(
                    "название товара не может быть пустым", nameof(value));
            }

            _name = trimmed;
        }
    }

    public decimal Price
    {
        get => _price;
        set
        {
            if (value <= 0m)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(value), value, "цена должна быть больше нуля");
            }

            _price = Math.Round(value, 2, MidpointRounding.AwayFromZero);
        }
    }

    public int Quantity
    {
        get => _quantity;
        private set
        {
            if (value < 0 || value > MaxQuantity)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(value), value,
                    $"количество должно быть от 0 до {MaxQuantity}");
            }

            _quantity = value;
        }
    }

    public decimal Total => Price * Quantity;

    public bool IsEmpty => Quantity == 0;

    public void Receive(int count)
    {
        if (count <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(count), count, "приход должен быть больше нуля");
        }

        Quantity = Quantity + count;
    }

    public void WriteOff(int count)
    {
        if (count <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(count), count, "списание должно быть больше нуля");
        }

        if (count > Quantity)
        {
            throw new InvalidOperationException(
                $"нельзя списать {count}: на складе {Quantity}");
        }

        Quantity = Quantity - count;
    }

    public override string ToString()
    {
        return $"{Name}: {Quantity} x {Price:0.00} = {Total:0.00}";
    }
}
