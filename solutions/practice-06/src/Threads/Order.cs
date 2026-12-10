namespace Threads;

public readonly record struct Order(string Id, int DurationMs);

public static class OrderParser
{
    public const int MaxDurationMs = 60_000;

    public static bool TryParse(string? text, out Order order)
    {
        order = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        int colon = text.LastIndexOf(':');
        if (colon <= 0 || colon == text.Length - 1)
        {
            return false;
        }

        string id = text[..colon].Trim();
        string durationText = text[(colon + 1)..].Trim();
        if (id.Length == 0 || !int.TryParse(durationText, out int duration))
        {
            return false;
        }

        if (duration < 0 || duration > MaxDurationMs)
        {
            return false;
        }

        order = new Order(id, duration);
        return true;
    }
}
