using System.Globalization;

namespace Haversack.Tools.Pm;

/// <summary>How the work moves: the current epic, what to refine next, and how long a ticket takes.</summary>
internal static class Flow
{
    public static int? CurrentEpic(IEnumerable<Ticket> tickets) => tickets.Where(x => x.Open && x.Epic is not null).Min(x => x.Epic);

    /// <summary>The number of an epic, or « none » when no open ticket has one.</summary>
    public static string EpicName(int? epic) => epic?.ToString(CultureInfo.InvariantCulture) ?? "none";

    /// <summary>The open tickets of the current epic in the Backlog and not blocked, by priority, then by number.</summary>
    public static IReadOnlyList<Ticket> Candidates(IReadOnlyList<Ticket> tickets)
    {
        var epic = CurrentEpic(tickets);
        return [.. tickets
            .Where(x => x.Open && x.Epic == epic && x.Status == Column.Backlog && x.Blockers.Count == 0)
            .OrderBy(x => Priorities.Rank(x.Priority))
            .ThenBy(x => x.T ?? int.MaxValue)];
    }

    /// <summary>Days from the first move to In progress to the close; a ticket never started on the board has none.</summary>
    public static IReadOnlyDictionary<int, double> CycleDays(IEnumerable<Ticket> tickets)
    {
        var days = new Dictionary<int, double>();
        foreach (var x in tickets.Where(x => x is { Closed: not null, Started: not null, Dropped: false, T: not null }))
        {
            days[x.T!.Value] = (x.Closed!.Value - x.Started!.Value).TotalDays;
        }

        return days;
    }

    public static double Median(IReadOnlyCollection<double> values)
    {
        var sorted = values.Order().ToList();
        var middle = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
    }
}
