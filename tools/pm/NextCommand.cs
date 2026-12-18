namespace Haversack.Tools.Pm;

internal sealed class NextCommand : ICommand
{
    public string Name => "next";

    public string Summary => "what to do next";

    public Syntax Syntax => Syntax.None;

    public int Run(Call call)
    {
        var tickets = call.Board.Tickets;
        var epic = Flow.CurrentEpic(tickets);
        Section(call.Out, "Started, to finish first:", tickets.Where(x => x.IsStarted));
        Section(call.Out, "Ready, in the order of the board:", tickets.Where(x => x.Open && x.Status == Column.Ready).OrderBy(x => x.Rank));
        Section(call.Out, $"Not blocked in epic {Flow.EpicName(epic)}, to refine:", Flow.Candidates(tickets));
        Section(call.Out, "Without code, not blocked:", tickets.Where(x => x.Open && !x.HasCode && x.Blockers.Count == 0 && x.Epic != epic));
        return Exit.Done;
    }

    private static void Section(TextWriter output, string title, IEnumerable<Ticket> found)
    {
        var lines = found.Select(x => $"- {x.Name} [{x.Priority ?? "no priority"}, {x.Size ?? "no size"}] {x.Url}").ToList();
        if (lines.Count == 0)
        {
            return;
        }

        output.WriteLine(title);
        foreach (var line in lines)
        {
            output.WriteLine(line);
        }
    }
}
