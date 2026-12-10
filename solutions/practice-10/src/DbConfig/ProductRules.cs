using static DbConfig.ShopContext;

namespace DbConfig;

public static class ProductRules
{
    public static bool IsValid(Product product, out string error)
    {
        error = string.Empty;
        if (string.IsNullOrWhiteSpace(product.Sku))
        {
            error = "артикул не заполнен";
            return false;
        }

        if (product.Sku.Length > SkuMaxLength)
        {
            error = $"артикул длиннее {SkuMaxLength} символов";
            return false;
        }

        if (string.IsNullOrWhiteSpace(product.Name))
        {
            error = "название не заполнено";
            return false;
        }

        if (product.Name.Length > NameMaxLength)
        {
            error = $"название длиннее {NameMaxLength} символов";
            return false;
        }

        if (string.IsNullOrWhiteSpace(product.Category))
        {
            error = "категория не заполнена";
            return false;
        }

        if (product.Category.Length > CategoryMaxLength)
        {
            error = $"категория длиннее {CategoryMaxLength} символов";
            return false;
        }

        if (product.Price < 0m)
        {
            error = "цена отрицательная";
            return false;
        }

        return true;
    }
}
