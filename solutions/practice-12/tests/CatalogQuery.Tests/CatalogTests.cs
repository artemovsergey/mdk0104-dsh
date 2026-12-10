using CatalogQuery;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CatalogQuery.Tests;

public class CatalogTests
{
    private static CatalogContext NewContext()
    {
        var options = new DbContextOptionsBuilder<CatalogContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        var context = new CatalogContext(options);
        context.Products.AddRange(
            new Product { Name = "Ручка синяя", Price = 45.50m },
            new Product { Name = "Ручка красная", Price = 52.00m },
            new Product { Name = "Тетрадь", Price = 89.00m },
            new Product { Name = "Блокнот", Price = 150.00m });
        context.SaveChanges();
        return context;
    }

    [Fact]
    public void Count_without_filter_returns_all_rows()
    {
        using CatalogContext context = NewContext();
        var catalog = new Catalog(context);

        Assert.Equal(4, catalog.Count());
    }

    [Fact]
    public void Search_filters_by_substring()
    {
        using CatalogContext context = NewContext();
        var catalog = new Catalog(context);

        Assert.Equal(2, catalog.Count("Ручка"));
    }

    [Fact]
    public void First_page_returns_cheapest_item()
    {
        using CatalogContext context = NewContext();
        var catalog = new Catalog(context);

        Product first = catalog.Page(null, 1, 1).Single();

        Assert.Equal("Ручка синяя", first.Name);
    }

    [Fact]
    public void Second_page_returns_next_item_by_price()
    {
        using CatalogContext context = NewContext();
        var catalog = new Catalog(context);

        Product second = catalog.Page(null, 2, 1).Single();

        Assert.Equal("Ручка красная", second.Name);
    }

    [Fact]
    public void Pages_do_not_intersect()
    {
        using CatalogContext context = NewContext();
        var catalog = new Catalog(context);

        var first = catalog.Page(null, 1, 2).Select(item => item.Id).ToList();
        var second = catalog.Page(null, 2, 2).Select(item => item.Id).ToList();

        Assert.Empty(first.Intersect(second));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Wrong_page_number_is_rejected(int page)
    {
        using CatalogContext context = NewContext();
        var catalog = new Catalog(context);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => catalog.Page(null, page, 10));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public void Wrong_page_size_is_rejected(int size)
    {
        using CatalogContext context = NewContext();
        var catalog = new Catalog(context);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => catalog.Page(null, 1, size));
    }
}
