using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace DbConfig;

public static class ModelReport
{
    public static IReadOnlyList<string> Describe(IModel model)
    {
        IEntityType entity = model.FindEntityType(typeof(Product))
            ?? throw new InvalidOperationException("в модели нет Product");

        List<string> lines = new() { $"таблица: {entity.GetTableName()}" };
        foreach (IProperty property in entity.GetProperties())
        {
            lines.Add(DescribeProperty(property));
        }

        foreach (IIndex index in entity.GetIndexes())
        {
            lines.Add(DescribeIndex(index));
        }

        return lines;
    }

    private static string DescribeProperty(IProperty property)
    {
        List<string> parts = new()
        {
            property.Name,
            property.GetColumnType(),
            property.IsNullable ? "необязательное" : "обязательное",
        };

        if (property.GetMaxLength() is int length)
        {
            parts.Add($"длина {length}");
        }

        if (property.GetPrecision() is int precision)
        {
            parts.Add($"точность {precision},{property.GetScale() ?? 0}");
        }

        return string.Join(", ", parts);
    }

    private static string DescribeIndex(IIndex index)
    {
        string columns = string.Join(", ", index.Properties.Select(p => p.Name));
        string kind = index.IsUnique ? "уникальный индекс" : "индекс поиска";
        return $"{kind}: {columns}";
    }
}
