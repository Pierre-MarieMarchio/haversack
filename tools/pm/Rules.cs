using System.Globalization;
using System.Text.RegularExpressions;

namespace Haversack.Tools.Pm;

/// <summary>The rules of the board, as CONTRIBUTING.md and the guide to designing a feature write them.</summary>
internal static partial class Rules
{
    public const int ReadyLimit = 3;
    public const string CurrentView = "En ce moment";

    public static readonly IReadOnlyList<string> Priorities = ["Must", "Should", "Could"];

    /// <summary>Each type label, and the type of a branch it gives; a task leaves it to <c>--type</c>.</summary>
    public static readonly IReadOnlyDictionary<string, string?> Types = new Dictionary<string, string?>(StringComparer.Ordinal)
    {
        ["story"] = "feat",
        ["bug"] = "fix",
        ["task"] = null,
    };

    public static string Name(Ticket one) => $"{one.Title} (#{one.Number})";

    public static string Short(int number, IEnumerable<Ticket> tickets) =>
        tickets.FirstOrDefault(x => x.Number == number && x.T is not null) is { } found ? $"T{found.T} (#{number})" : $"#{number}";

    public static Ticket Find(IEnumerable<Ticket> tickets, string reference)
    {
        var wanted = WantedTicket().Match(reference.ToUpperInvariant());
        if (!wanted.Success)
        {
            throw new RefusalException($"{reference} is no ticket number: write T12.");
        }

        var digits = wanted.Groups[1].Value;
        var found = int.TryParse(digits, CultureInfo.InvariantCulture, out var number) ? tickets.FirstOrDefault(x => x.T == number) : null;
        return found ?? throw new RefusalException($"T{digits} does not exist.");
    }

    /// <summary>The tickets already started in the same family: with code, or without.</summary>
    public static IEnumerable<Ticket> StartedBeside(Ticket one, IEnumerable<Ticket> tickets) =>
        tickets.Where(x => x.IsStarted && x.T != one.T && x.HasCode == one.HasCode);

    public static int? CurrentEpic(IEnumerable<Ticket> tickets) => tickets.Where(x => x.Open && x.Epic is not null).Min(x => x.Epic);

    public static IEnumerable<string> Cited(string text)
    {
        foreach (Match match in CitedRule().Matches(text))
        {
            var prefix = match.Groups[1].Value;
            var first = int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
            var last = match.Groups[3].Success ? int.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture) : first;
            for (var number = first; number <= last; number++)
            {
                yield return $"{prefix}{number:00}";
            }
        }
    }

    /// <summary>The stories and the rules no ticket carries. A cited story brings the rules its scenarios are tagged with.</summary>
    public static IReadOnlyList<string> Uncovered(IEnumerable<string> bodies, IReadOnlyList<string> acceptance, IReadOnlyList<string> rules)
    {
        var planned = bodies.SelectMany(Cited).ToHashSet(StringComparer.Ordinal);
        var tagged = acceptance.SelectMany(page => Tags().Matches(page)).Select(line => Cited(line.Value).ToHashSet(StringComparer.Ordinal));
        var carried = tagged.Where(tags => tags.Any(t => t.StartsWith("US-", StringComparison.Ordinal) && planned.Contains(t))).SelectMany(tags => tags).ToList();
        planned.UnionWith(carried);
        var stated = acceptance.SelectMany(page => Story().Matches(page)).Concat(rules.SelectMany(page => Rule().Matches(page)))
            .Select(match => match.Groups[1].Value);
        return [.. stated.Distinct(StringComparer.Ordinal).Where(one => !planned.Contains(one))];
    }

    public static IReadOnlyList<string> ReadyProblems(Ticket one, IReadOnlyList<Ticket> tickets)
    {
        var found = new List<string>();
        var criteria = Criterion().Count(one.Body);
        if (criteria is < 2 or > 5)
        {
            found.Add($"has {criteria} acceptance criteria, not two to five");
        }

        if (!one.Body.Contains("## But", StringComparison.Ordinal) && !one.Labels.Contains("bug"))
        {
            found.Add("has no « But »");
        }

        if (one.Size is not ("S" or "M"))
        {
            found.Add(one.Size == "L" ? "is an L: cut it" : "has no size");
        }

        if (one.Blockers.Count > 0)
        {
            found.Add("is blocked by " + string.Join(", ", one.Blockers.Select(b => Short(b, tickets))));
        }

        return found;
    }

    public static IReadOnlyList<string> StartProblems(Ticket one, IReadOnlyList<Ticket> tickets)
    {
        var found = new List<string>();
        if (one.Status != "Ready" || !one.Open)
        {
            found.Add($"is in {one.Status ?? "no column"}, not in Ready");
        }

        found.AddRange(ReadyProblems(one, tickets));
        found.AddRange(StartedBeside(one, tickets).Select(x => $"waits for {Name(x)}, already started"));
        return found;
    }

    public static IReadOnlyList<string> BoardProblems(IReadOnlyList<Ticket> tickets)
    {
        var found = new List<string>();
        var numbers = tickets.Where(x => x.T is not null).Select(x => x.T!.Value).ToList();
        found.AddRange(numbers.CountBy(n => n).Where(pair => pair.Value > 1).OrderBy(pair => pair.Key)
            .Select(pair => $"T{pair.Key} is given to {pair.Value} tickets"));
        var byNumber = tickets.GroupBy(x => x.Number).ToDictionary(group => group.Key, group => group.Last().T);
        foreach (var x in tickets.OrderBy(x => x.Number))
        {
            found.AddRange(TicketProblems(x, tickets, byNumber).Select(problem => $"{Name(x)} {problem}"));
        }

        foreach (var (family, withCode) in new[] { ("with code", true), ("without code", false) })
        {
            var started = tickets.Where(x => x.IsStarted && x.HasCode == withCode).ToList();
            if (started.Count > 1)
            {
                found.Add($"more than one ticket {family} is started: " + string.Join(", ", started.Select(Name)));
            }
        }

        var ready = tickets.Count(x => x.Open && x.Status == "Ready");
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

        var kinds = x.Labels.Count(Types.ContainsKey);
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
        else if (x.Card is not null && x.Status != "Done")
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

        if (x.Card is not null && x.Status is null)
        {
            yield return "is in no column";
        }

        if (x.Status == "Done")
        {
            yield return "is in Done but open";
        }

        if (x.IsStarted && !x.Assigned)
        {
            yield return "is started and assigned to nobody";
        }

        if (x.Status == "Ready")
        {
            foreach (var problem in ReadyProblems(x, tickets))
            {
                yield return problem;
            }
        }
    }

    public static IReadOnlyList<string> Check(IReadOnlyList<Ticket> tickets, IReadOnlyList<string> acceptance, IReadOnlyList<string> rules)
    {
        var bodies = tickets.Where(x => !x.Dropped).Select(x => x.Body);
        return [.. Uncovered(bodies, acceptance, rules).Select(one => $"{one} is in no ticket"), .. BoardProblems(tickets)];
    }

    public static IReadOnlyList<Ticket> Candidates(IReadOnlyList<Ticket> tickets)
    {
        var epic = CurrentEpic(tickets);
        return [.. tickets
            .Where(x => x.Open && x.Epic == epic && x.Status == "Backlog" && x.Blockers.Count == 0)
            .OrderBy(x => x.Priority is null ? 9 : IndexOf(Priorities, x.Priority))
            .ThenBy(x => x.T ?? 9999)];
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

    private static int IndexOf(IReadOnlyList<string> values, string value)
    {
        var index = values.ToList().IndexOf(value);
        return index >= 0 ? index : throw new RefusalException($"{value} is no priority: one of {string.Join(", ", values)}.");
    }

    [GeneratedRegex(@"^T?(\d+)\z")]
    private static partial Regex WantedTicket();

    [GeneratedRegex(@"#(\d+) \(T(\d+)\)")]
    private static partial Regex CitedTicket();

    [GeneratedRegex(@"\b((?:US-\d+|RB-\d+|R-[A-Z]+)-)(\d+)(?: à \1(\d+))?")]
    private static partial Regex CitedRule();

    [GeneratedRegex(@"^#+ (US-\d+-\d+) ", RegexOptions.Multiline)]
    private static partial Regex Story();

    [GeneratedRegex(@"^\| (R(?:B-\d+|-[A-Z]+)-\d+)[a-z]? \|", RegexOptions.Multiline)]
    private static partial Regex Rule();

    [GeneratedRegex(@"^[ \t]*@[^\r\n]+", RegexOptions.Multiline)]
    private static partial Regex Tags();

    [GeneratedRegex(@"^- \[[ xX]\]", RegexOptions.Multiline)]
    private static partial Regex Criterion();
}
