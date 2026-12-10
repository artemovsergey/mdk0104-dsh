using CatalogQuery;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;

PageRequest request = PageRequest.FromArgs(args);

var options = new DbContextOptionsBuilder<CatalogContext>()
    .UseSqlite("Data Source=catalog.db")
    .EnableSensitiveDataLogging()
    .LogTo(PrintSql, new[] { RelationalEventId.CommandExecuted },
        LogLevel.Information, DbContextLoggerOptions.None)
    .Options;

using var db = new CatalogContext(options);
db.Database.EnsureDeleted();
db.Database.EnsureCreated();
CatalogSeed.Fill(db);

PageResult<Product> page = CatalogQueries.GetPage(db, request);

Console.WriteLine($"каталог: {page.Total} товаров");
Console.WriteLine(
    $"поиск «{request.Search}», категория «{request.Category}»");
Console.WriteLine($"страница {page.Page} из {page.Pages}");

int number = (page.Page - 1) * page.Size;
foreach (Product product in page.Items)
{
    number++;
    Console.WriteLine(
        $"{number}. {product.Category} — {product.Name} — " +
        $"{product.Price:0.00}");
}

Console.WriteLine($"показано {page.Items.Count} из {page.Total}");

static void PrintSql(string line)
{
    if (line.Contains("SELECT"))
    {
        Console.WriteLine(line);
    }
}
