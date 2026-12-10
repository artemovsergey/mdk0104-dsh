namespace OrdersApi;

public sealed record OrderDto(
    int Id,
    string Number,
    string Customer,
    decimal Amount);

public sealed record CreateOrderRequest(
    string? Number,
    string? Customer,
    decimal Amount);

public sealed record ErrorDto(string Error);
