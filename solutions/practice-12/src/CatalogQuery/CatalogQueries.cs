using Microsoft.EntityFrameworkCore;

namespace CatalogQuery;

public static class CatalogQueries
{
    public static IQueryable<Product> Filter(
        CatalogContext db, PageRequest request)
    {
        IQueryable<Product> query = db.Products;

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            string search = request.Search.Trim();
            query = query.Where(p => p.Name.Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(request.Category))
        {
            string category = request.Category.Trim();
            query = query.Where(p => p.Category == category);
        }

        return query;
    }

    public static IQueryable<Product> Sort(IQueryable<Product> query)
    {
        return query
            .OrderBy(p => p.Category)
            .ThenBy(p => p.Price)
            .ThenBy(p => p.Id);
    }

    public static PageResult<Product> GetPage(
        CatalogContext db, PageRequest request)
    {
        IQueryable<Product> query = Filter(db, request);
        int total = query.Count();

        List<Product> items = Sort(query)
            .Skip((request.SafePage - 1) * request.SafeSize)
            .Take(request.SafeSize)
            .ToList();

        return new PageResult<Product>(
            items, request.SafePage, request.SafeSize, total);
    }
}
