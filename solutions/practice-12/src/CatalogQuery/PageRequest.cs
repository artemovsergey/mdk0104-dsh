namespace CatalogQuery;

public sealed record PageRequest(
    string? Search = null,
    string? Category = null,
    int Page = 1,
    int Size = PageRequest.DefaultSize)
{
    public const int DefaultSize = 3;
    public const int MaxSize = 20;

    public int SafePage => Page < 1 ? 1 : Page;

    public int SafeSize => Math.Clamp(Size, 1, MaxSize);

    public static PageRequest FromArgs(string[] args)
    {
        return new PageRequest(
            Text(args, "--search"),
            Text(args, "--category"),
            Number(args, "--page", 1),
            Number(args, "--size", DefaultSize));
    }

    private static string? Text(string[] args, string name)
    {
        int index = Array.IndexOf(args, name);
        if (index < 0 || index + 1 >= args.Length)
        {
            return null;
        }

        string value = args[index + 1].Trim();
        return value.Length == 0 ? null : value;
    }

    private static int Number(string[] args, string name, int fallback)
    {
        string? value = Text(args, name);
        return int.TryParse(value, out int number) ? number : fallback;
    }
}
