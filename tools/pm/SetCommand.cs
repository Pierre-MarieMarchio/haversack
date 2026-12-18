namespace Haversack.Tools.Pm;

internal sealed class SetCommand : ICommand
{
    public string Name => "set";

    public string Summary => "change the column, priority or size";

    public Syntax Syntax { get; } = new([new Positional("ticket")], [
        Option.Text("status", Column.Backlog, Column.Ready),
        Option.Text("priority", Priorities.All),
        Option.Text("size", Sizes.All),
        Option.DryRun,
    ]);

    public int Run(Call call)
    {
        var arguments = call.Arguments;
        var tickets = call.Board.Tickets;
        var one = tickets.Find(arguments.Positional(0)!);
        if (arguments.Value("status") == Column.Ready
            && Readiness.ReadyProblems(one with { Size = arguments.Value("size") ?? one.Size }, tickets) is { Count: > 0 } problems)
        {
            throw Readiness.Refusal(one, "is not ready", problems);
        }

        (string Field, string? Value)[] wanted =
        [
            (BoardField.Status, arguments.Value("status")),
            (BoardField.Priority, arguments.Value("priority")),
            (BoardField.Size, arguments.Value("size")),
        ];
        var given = wanted.Where(pair => !string.IsNullOrEmpty(pair.Value)).ToList();
        if (given.Count > 0 && one.Card is null)
        {
            throw new RefusalException($"{one.Name} is not on the board.");
        }

        foreach (var (field, value) in given)
        {
            call.Out.WriteLine($"{one.Name}: {field} -> {value}");
            if (!arguments.Flag(Option.DryRun.Name))
            {
                call.SetField(one.Card!, field, value!);
            }
        }

        return Exit.Done;
    }
}
