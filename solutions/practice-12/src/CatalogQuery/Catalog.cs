namespace CatalogQuery;

/// <summary>Поиск и постраничный вывод товаров каталога.</summary>
public class Catalog
{
    private readonly CatalogContext _context;

    public Catalog(CatalogContext context) => _context = context;

    public int Count(string? search = null) => Filter(search).Count();

    public List<Product> Page(string? search, int page, int size)
    {
        if (page < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        if (size < 1 || size > 50)
        {
            throw new ArgumentOutOfRangeException(nameof(size));
        }

        return Filter(search)
            .OrderBy(product => product.Price)
            .ThenBy(product => product.Name)
            .Skip((page - 1) * size)
            .Take(size)
            .ToList();
    }

    private IQueryable<Product> Filter(string? search)
    {
        IQueryable<Product> query = _context.Products;
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(product => product.Name.Contains(search));
        }

        return query;
    }
}
