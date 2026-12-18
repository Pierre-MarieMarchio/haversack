using System.Globalization;
using System.Text.RegularExpressions;

namespace Haversack.Tools.Pm;

/// <summary>The rules of the board CONTRIBUTING.md writes: numbers, types, columns, limits and citations.</summary>
internal static partial class BoardRules
{
    public const int ReadyLimit = 3;

    /// <summary>How many tickets of a family In progress and In review hold together: with code, or without.</summary>
    public static int StartedLimit(bool withCode) => withCode ? 3 : 1;

    public static string Family(bool withCode) => withCode ? "with code" : "without code";

    public static IReadOnlyList<string> Problems(IReadOnlyList<Ticket> tickets)
    {
        var found = new List<string>();
        var numbers = tickets.Where(x => x.T is not null).Select(x => x.T!.Value).ToList();
        found.AddRange(numbers.CountBy(n => n).Where(pair => pair.Value > 1).OrderBy(pair => pair.Key)
            .Select(pair => $"T{pair.Key} is given to {pair.Value} tickets"));
        var byNumber = tickets.GroupBy(x => x.Number).ToDictionary(group => group.Key, group => group.Last().T);
        foreach (var x in tickets.OrderBy(x => x.Number))
        {
            found.AddRange(TicketProblems(x, tickets, byNumber).Select(problem => $"{x.Name} {problem}"));
        }

        foreach (var withCode in new[] { true, false })
        {
            var started = tickets.Where(x => x.IsStarted && x.HasCode == withCode).ToList();
            if (started.Count > StartedLimit(withCode))
            {
                found.Add($"{started.Count} tickets {Family(withCode)} are started, over the limit of {StartedLimit(withCode)}: "
                    + string.Join(", ", started.Select(x => x.Name)));
            }
        }

        var ready = tickets.Count(x => x.Open && x.Status == Column.Ready);
        if (ready > ReadyLimit)
        {
            found.Add($"Ready holds {ready} tickets, over its limit of {ReadyLimit}");
        }

        return found;
    }

    private static IEnumerable<string> TicketProblems(Ticket x, IReadOnlyList<Ticket> tickets, Dictionary<int, int?> byNumber)
    {
        if (x.T is null)
        {
            yield return "has no number: its title must read « T<n> — <verb and result> »";
        }

        var kinds = x.Labels.Count(TicketTypes.Branches.ContainsKey);
        if (kinds != 1)
        {
            yield return $"has {kinds} types: one of story, task or bug";
        }

        if (x.Card is null)
        {
            yield return "is not on the board";
        }

        if (x.Open)
        {
            foreach (var problem in OpenProblems(x, tickets))
            {
                yield return problem;
            }
        }
        else if (x.Card is not null && x.Status != Column.Done)
        {
            yield return $"is closed but in {x.Status ?? "no column"}";
        }

        foreach (Match cite in CitedTicket().Matches(x.Body))
        {
            var (number, t) = (cite.Groups[1].Value, cite.Groups[2].Value);
            if (byNumber.GetValueOrDefault(int.Parse(number, CultureInfo.InvariantCulture)) != int.Parse(t, CultureInfo.InvariantCulture))
            {
                yield return $"cites #{number} as T{t}, which is wrong";
            }
        }
    }

    private static IEnumerable<string> OpenProblems(Ticket x, IReadOnlyList<Ticket> tickets)
    {
        if (x.Epic is null)
        {
            yield return "has no epic";
        }

        if (x.Priority is null)
        {
            yield return "has no priority";
        }
        else if (!Priorities.All.Contains(x.Priority))
        {
            yield return $"has the priority {x.Priority}, not one of {string.Join(", ", Priorities.All)}";
        }

        if (x.Card is not null && x.Status is null)
        {
            yield return "is in no column";
        }

        if (x.Status == Column.Done)
        {
            yield return "is in Done but open";
        }

        if (x.IsStarted && !x.Assigned)
        {
            yield return "is started and assigned to nobody";
        }

        if (x.Status == Column.Ready)
        {
            foreach (var problem in Readiness.ReadyProblems(x, tickets))
            {
                yield return problem;
            }
        }
    }

    [GeneratedRegex(@"#(\d+) \(T(\d+)\)")]
    private static partial Regex CitedTicket();
}
