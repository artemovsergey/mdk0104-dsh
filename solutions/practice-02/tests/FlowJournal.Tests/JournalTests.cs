using FlowJournal;

namespace FlowJournal.Tests;

public class JournalTests
{
    [Fact]
    public void Entry_with_colon_is_parsed()
    {
        bool parsed = Journal.TryParseEntry("Математика:5", out Entry entry);

        Assert.True(parsed);
        Assert.Equal("Математика", entry.Subject);
        Assert.Equal(5, entry.Grade);
    }

    [Fact]
    public void Entry_without_colon_is_rejected()
    {
        bool parsed = Journal.TryParseEntry("Математика", out _);

        Assert.False(parsed);
    }

    [Theory]
    [InlineData("Физика:9")]
    [InlineData("Физика:1")]
    [InlineData("Физика:четыре")]
    [InlineData(":4")]
    [InlineData("Физика:")]
    [InlineData("")]
    public void Bad_entry_is_rejected(string text)
    {
        bool parsed = Journal.TryParseEntry(text, out _);

        Assert.False(parsed);
    }

    [Fact]
    public void Spaces_around_colon_are_trimmed()
    {
        bool parsed = Journal.TryParseEntry("История : 5", out Entry entry);

        Assert.True(parsed);
        Assert.Equal("История", entry.Subject);
        Assert.Equal(5, entry.Grade);
    }

    [Fact]
    public void Summary_counts_accepted_and_rejected_lines()
    {
        string[] lines = { "Математика:5", "Физика:4", "Химия:три" };

        Summary summary = Journal.Summarize(lines);

        Assert.Equal(2, summary.Accepted);
        Assert.Equal(1, summary.Rejected);
    }

    [Fact]
    public void Summary_average_is_rounded_to_hundredths()
    {
        string[] lines = { "Математика:5", "Физика:4", "Химия:4" };

        Summary summary = Journal.Summarize(lines);

        Assert.Equal(4.33m, summary.Average);
    }

    [Fact]
    public void Summary_keeps_minimum_and_maximum()
    {
        string[] lines = { "Математика:5", "Физика:3", "Химия:4" };

        Summary summary = Journal.Summarize(lines);

        Assert.Equal(3, summary.Min);
        Assert.Equal(5, summary.Max);
    }

    [Fact]
    public void Summary_of_empty_input_has_zero_statistics()
    {
        Summary summary = Journal.Summarize(Array.Empty<string>());

        Assert.Equal(0, summary.Accepted);
        Assert.Equal(0m, summary.Average);
        Assert.Equal(0, summary.Min);
        Assert.Equal(0, summary.Max);
    }
}
