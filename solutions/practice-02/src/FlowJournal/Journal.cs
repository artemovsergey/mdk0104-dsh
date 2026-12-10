namespace FlowJournal;

public readonly record struct Entry(string Subject, int Grade);

public sealed record Summary(
    int Accepted, int Rejected, decimal Average, int Min, int Max);

public static class Journal
{
    public const int MinGrade = 2;
    public const int MaxGrade = 5;

    public static bool TryParseEntry(string? text, out Entry entry)
    {
        entry = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        int colon = text.LastIndexOf(':');
        if (colon <= 0 || colon == text.Length - 1)
        {
            return false;
        }

        string subject = text[..colon].Trim();
        string gradeText = text[(colon + 1)..].Trim();
        if (subject.Length == 0)
        {
            return false;
        }

        if (!int.TryParse(gradeText, out int grade))
        {
            return false;
        }

        if (grade < MinGrade || grade > MaxGrade)
        {
            return false;
        }

        entry = new Entry(subject, grade);
        return true;
    }

    public static Summary Summarize(IEnumerable<string> lines)
    {
        int accepted = 0;
        int rejected = 0;
        decimal total = 0m;
        int min = MaxGrade;
        int max = MinGrade;

        foreach (string line in lines)
        {
            if (!TryParseEntry(line, out Entry entry))
            {
                rejected++;
                continue;
            }

            accepted++;
            total += entry.Grade;
            min = Math.Min(min, entry.Grade);
            max = Math.Max(max, entry.Grade);
        }

        if (accepted == 0)
        {
            return new Summary(0, rejected, 0m, 0, 0);
        }

        decimal average = Math.Round(
            total / accepted, 2, MidpointRounding.AwayFromZero);
        return new Summary(accepted, rejected, average, min, max);
    }
}
