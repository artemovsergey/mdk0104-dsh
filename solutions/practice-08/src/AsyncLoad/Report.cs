namespace AsyncLoad;

public sealed record Report(string Name, int DelayMs, int[]? Rows)
{
    public bool IsBroken => Rows is null;

    public static bool TryParse(string? line, out Report report)
    {
        report = default!;
        if (string.IsNullOrWhiteSpace(line))
        {
            return false;
        }

        string[] parts = line.Split(':');
        if (parts.Length != 3)
        {
            return false;
        }

        string name = parts[0].Trim();
        if (name.Length == 0)
        {
            return false;
        }

        if (!int.TryParse(parts[1], out int delay) || delay <= 0)
        {
            return false;
        }

        string rowsText = parts[2].Trim();
        if (rowsText == "ошибка")
        {
            report = new Report(name, delay, null);
            return true;
        }

        string[] tokens = rowsText.Split(',');
        int[] rows = new int[tokens.Length];
        for (int i = 0; i < tokens.Length; i++)
        {
            if (!int.TryParse(tokens[i], out int value) || value < 0)
            {
                return false;
            }

            rows[i] = value;
        }

        report = new Report(name, delay, rows);
        return true;
    }
}
