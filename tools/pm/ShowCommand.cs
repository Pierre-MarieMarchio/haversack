namespace Haversack.Tools.Pm;

/// <summary>Prints one ticket as GitHub holds it, for a session that reads it without a browser.</summary>
internal sealed class ShowCommand : ICommand
{
    public string Name => "show";

    public string Summary => "print one ticket: its column, labels, epic and text";

    public Syntax Syntax { get; } = new([new Positional("ticket")], []);

    public int Run(Call call)
    {
        var one = call.Board.Tickets.Find(call.Arguments.Positional(0)!);
        var state = one.Status ?? (one.Open ? "open" : "closed");
        var labels = one.Labels.Count > 0 ? string.Join(", ", one.Labels) : "no label";
        call.Out.WriteLine($"{one.Name}\n{one.Url}\n{state}, {labels}, {one.EpicTitle ?? "no epic"}\n\n{one.Body}");
        return Exit.Done;
    }
}
