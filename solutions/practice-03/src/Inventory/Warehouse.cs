namespace Inventory;

public class Warehouse
{
    private readonly List<Product> _products = new();

    public IReadOnlyList<Product> Products => _products;

    public int Count => _products.Count;

    public decimal Total => _products.Sum(product => product.Total);

    public void Add(Product product)
    {
        ArgumentNullException.ThrowIfNull(product);
        if (Find(product.Name) is not null)
        {
            throw new InvalidOperationException(
                $"товар «{product.Name}» уже есть на складе");
        }

        _products.Add(product);
    }

    public Product? Find(string name)
    {
        return _products.FirstOrDefault(product => string.Equals(
            product.Name, name, StringComparison.OrdinalIgnoreCase));
    }
}
