namespace Haversack.Tools.Pm;

internal sealed class SetCommand : ICommand
{
    public string Name => "set";

    public string Summary => "change the column, priority or size";

    public Syntax Syntax { get; } = new([new Positional("ticket")], [
        Option.Text("status", "Backlog", "Ready"),
        Option.Text("priority", Rules.Priorities),
        Option.Text("size", "S", "M", "L"),
        Option.DryRun,
    ]);

    public int Run(Call call)
    {
        var arguments = call.Arguments;
        var tickets = call.Board.Tickets;
        var one = Rules.Find(tickets, arguments.Positional(0)!);
        if (arguments.Value("status") == "Ready"
            && Rules.ReadyProblems(one with { Size = arguments.Value("size") ?? one.Size }, tickets) is { Count: > 0 } problems)
        {
            throw new RefusalException($"{Rules.Name(one)} is not ready:\n" + string.Join('\n', problems.Select(p => $"- it {p}")));
        }

        (string Field, string? Value)[] wanted = [("Status", arguments.Value("status")), ("Priorité", arguments.Value("priority")), ("Taille", arguments.Value("size"))];
        foreach (var (field, value) in wanted)
        {
            if (string.IsNullOrEmpty(value))
            {
                continue;
            }

            call.Out.WriteLine($"{Rules.Name(one)}: {field} -> {value}");
            if (!arguments.Flag(Option.DryRun.Name))
            {
                call.GitHub.SetField(call.Board, one.Card, field, value);
            }
        }

        return Exit.Done;
    }
}
