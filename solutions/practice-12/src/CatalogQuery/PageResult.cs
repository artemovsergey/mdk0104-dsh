namespace CatalogQuery;

public sealed record PageResult<T>(
    IReadOnlyList<T> Items, int Page, int Size, int Total)
{
    public int Pages => Total == 0 ? 0 : (Total + Size - 1) / Size;

    public bool HasNext => Page < Pages;
}
