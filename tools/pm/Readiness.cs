using System.Text.RegularExpressions;

namespace Haversack.Tools.Pm;

/// <summary>What keeps a ticket out of Ready, and from starting.</summary>
internal static partial class Readiness
{
    public static IReadOnlyList<string> ReadyProblems(Ticket one, IReadOnlyList<Ticket> tickets)
    {
        var found = new List<string>();
        var criteria = Criterion().Count(one.Body);
        if (criteria is < 2 or > 5)
        {
            found.Add($"has {criteria} acceptance criteria, not two to five");
        }

        if (!one.Body.Contains("## But", StringComparison.Ordinal) && !one.Labels.Contains(TicketTypes.Bug))
        {
            found.Add("has no « But »");
        }

        if (one.Size is not (Sizes.Small or Sizes.Medium))
        {
            found.Add(one.Size == Sizes.Large ? "is an L: cut it" : "has no size");
        }

        if (one.Blockers.Count > 0)
        {
            found.Add("is blocked by " + string.Join(", ", one.Blockers.Select(tickets.Short)));
        }

        return found;
    }

    public static IReadOnlyList<string> StartProblems(Ticket one, IReadOnlyList<Ticket> tickets)
    {
        var found = new List<string>();
        if (one.Status != Column.Ready || !one.Open)
        {
            found.Add($"is in {one.Status ?? "no column"}, not in Ready");
        }

        found.AddRange(ReadyProblems(one, tickets));
        var beside = StartedBeside(one, tickets).ToList();
        var limit = BoardRules.StartedLimit(one.HasCode);
        if (beside.Count >= limit)
        {
            found.Add($"waits for {string.Join(", ", beside.Select(x => x.Name))}, already started: {limit} {BoardRules.Family(one.HasCode)} at most");
        }
        return found;
    }

    /// <summary>The tickets already started in the same family: with code, or without.</summary>
    public static IEnumerable<Ticket> StartedBeside(Ticket one, IEnumerable<Ticket> tickets) =>
        tickets.Where(x => x.IsStarted && x.T != one.T && x.HasCode == one.HasCode);

    /// <summary>A refusal that names the ticket, then each of its problems on a line of its own.</summary>
    public static RefusalException Refusal(Ticket one, string verdict, IEnumerable<string> problems) =>
        new($"{one.Name} {verdict}:\n" + string.Join('\n', problems.Select(problem => $"- it {problem}")));

    [GeneratedRegex(@"^- \[[ xX]\]", RegexOptions.Multiline)]
    private static partial Regex Criterion();
}
