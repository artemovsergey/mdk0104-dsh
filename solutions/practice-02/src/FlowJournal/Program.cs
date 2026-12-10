using FlowJournal;

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.WriteLine(
    "Оценки в формате «Предмет:оценка», пустая строка — конец ввода.");

var lines = new List<string>();
while (true)
{
    string? line = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(line))
    {
        break;
    }

    lines.Add(line);
}

Summary summary = Journal.Summarize(lines);
Console.WriteLine(
    $"принято: {summary.Accepted}, отклонено: {summary.Rejected}");

while (true)
{
    string? command = Console.ReadLine();
    if (command == null || command == "exit")
    {
        return;
    }

    string answer = command switch
    {
        "avg" => $"средняя: {summary.Average:0.00}",
        "min" => $"минимальная: {summary.Min}",
        "max" => $"максимальная: {summary.Max}",
        _ => $"неизвестная команда: «{command}»",
    };
    Console.WriteLine(answer);
}
