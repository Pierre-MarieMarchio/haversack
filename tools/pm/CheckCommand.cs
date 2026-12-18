namespace Haversack.Tools.Pm;

internal sealed class CheckCommand : ICommand
{
    public string Name => "check";

    public string Summary => "every story has a ticket, and the board is coherent";

    public Syntax Syntax => Syntax.None;

    public int Run(Call call)
    {
        var features = Path.Combine(call.Root, "docs", "features");
        var acceptance = Pages(features, "acceptation.md");
        var rules = Pages(features, "regles.md");
        if (acceptance.Count == 0 || rules.Count == 0)
        {
            throw new RefusalException("docs/features/ holds no acceptance page or no page of rules.");
        }

        var tickets = call.Board.Tickets;
        List<string> problems = [.. Coverage.Problems(tickets, acceptance, rules), .. BoardRules.Problems(tickets)];
        if (problems.Count == 0)
        {
            call.Out.WriteLine($"{tickets.Count} tickets: nothing to report.");
            return Exit.Done;
        }

        foreach (var problem in problems)
        {
            call.Out.WriteLine($"- {problem}");
        }

        return Exit.Problems;
    }

    private static List<string> Pages(string folder, string name) =>
        Directory.Exists(folder)
            ? [.. Directory.EnumerateFiles(folder, name, SearchOption.AllDirectories)
                .Order(StringComparer.Ordinal)
                .Select(File.ReadAllText)]
            : [];
}
