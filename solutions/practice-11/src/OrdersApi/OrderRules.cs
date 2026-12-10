namespace OrdersApi;

public static class OrderRules
{
    public const decimal MinimalAmount = 0.01m;

    public static bool TryValidate(
        CreateOrderRequest? request, out string error)
    {
        error = string.Empty;

        if (request is null)
        {
            error = "тело запроса не разобрано";
            return false;
        }

        if (string.IsNullOrWhiteSpace(request.Number))
        {
            error = "номер заказа не указан";
            return false;
        }

        if (string.IsNullOrWhiteSpace(request.Customer))
        {
            error = "заказчик не указан";
            return false;
        }

        if (request.Amount < MinimalAmount)
        {
            error = "сумма должна быть больше нуля";
            return false;
        }

        return true;
    }
}
