using System.Globalization;

namespace Haversack.Tools.Pm;

internal sealed class StatusCommand : ICommand
{
    private const int _days = 7;

    public string Name => "status";

    public string Summary => "done, started, blocked, epics, cycle time";

    public Syntax Syntax { get; } = new([], [Option.Number("days")]);

    public int Run(Call call)
    {
        var days = call.Arguments.Number("days", _days);
        var output = call.Out;
        var now = call.Clock.GetUtcNow();
        var tickets = call.Board.Tickets;

        output.WriteLine($"Done in the last {days} days:");
        foreach (var x in tickets.Where(x => x is { Closed: not null, Dropped: false } && x.Closed >= now.AddDays(-days)))
        {
            output.WriteLine($"- {x.Name}");
        }

        output.WriteLine("Started:");
        foreach (var x in tickets.Where(x => x.IsStarted))
        {
            var age = x.Started is { } started ? $", {(int)Math.Floor((now - started).TotalDays)} days" : "";
            output.WriteLine($"- {x.Name}: {x.Status}{age}");
        }

        var epic = Flow.CurrentEpic(tickets);
        output.WriteLine($"Blocked in epic {Flow.EpicName(epic)}:");
        foreach (var x in tickets.Where(x => x.Open && x.Epic == epic && x.Blockers.Count > 0))
        {
            output.WriteLine($"- {x.Name}: by {string.Join(", ", x.Blockers.Select(tickets.Short))}");
        }

        output.WriteLine("Epics, done on total:");
        foreach (var title in tickets.Select(x => x.EpicTitle).OfType<string>().Where(t => t.Length > 0).Distinct().Order(StringComparer.Ordinal))
        {
            var inside = tickets.Where(x => x.EpicTitle == title && !x.Dropped).ToList();
            output.WriteLine($"- {title}: {inside.Count(x => !x.Open)} / {inside.Count}");
        }

        var cycles = Flow.CycleDays(tickets);
        output.WriteLine("Cycle time: " + (cycles.Count > 0
            ? $"median {Flow.Median([.. cycles.Values]).ToString("F1", CultureInfo.InvariantCulture)} days over {cycles.Count} tickets"
            : "not measured yet, no ticket went from In progress to closed"));
        return Exit.Done;
    }
}
