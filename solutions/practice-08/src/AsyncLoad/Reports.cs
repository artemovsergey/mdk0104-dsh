namespace AsyncLoad;

public static class Reports
{
    public static Report[] CreateDefault()
    {
        string[] lines =
        {
            "sales.csv:300:10,20,30",
            "stock.csv:100:5,5",
            "visits.csv:200:1,2,3",
        };

        var reports = new List<Report>();
        foreach (string line in lines)
        {
            if (!Report.TryParse(line, out Report report))
            {
                throw new InvalidDataException($"строка не разобрана: {line}");
            }

            reports.Add(report);
        }

        return reports.ToArray();
    }
}
