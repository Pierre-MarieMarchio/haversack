using System.Globalization;
using System.Text.RegularExpressions;

namespace Haversack.Tools.Pm;

/// <summary>The route a ticket takes, as « Choisir le parcours » of the method page names it.</summary>
internal enum Route
{
    SmallFix,
    Simple,
    Risky,
}

/// <summary>
/// The brief of one ticket, <c>docs/plans/T&lt;n&gt;/brief.md</c>, which git ignores: its sections and tables, and what
/// each gate finds missing in it. Its words are the French ones of <c>docs/guides/travailler-avec-des-agents.md</c>.
/// </summary>
internal sealed partial class Brief
{
    public const string ToWrite = "À écrire";

    private const string _existing = "Conception existante";
    private const string _assumptions = "Hypothèses et questions";
    private const string _criteria = "Critères et preuves";
    private const string _findings = "Constats";

    private static readonly IReadOnlyList<string> _sections =
        ["But, dedans, dehors", _existing, "Faits vérifiés", _assumptions, "Conception", _criteria, _findings, "Journal"];

    private static readonly IReadOnlyDictionary<string, Route> _routes = new Dictionary<string, Route>(StringComparer.Ordinal)
    {
        ["petit correctif"] = Route.SmallFix,
        ["ticket simple"] = Route.Simple,
        ["ticket risqué"] = Route.Risky,
    };

    // What follows the word of a settled state, and what to ask for when it is not there.
    private const string _plain = @"(\W.*)?";
    private const string _reason = @"\W+\w.*";
    private const string _ticket = @"\W.*(#|\bT)\d+.*";
    private const string _date = @"\W.*\d{4}-\d{2}-\d{2}.*";

    private static readonly IReadOnlyList<State> _existingStates =
        [new("suivi", _plain, ""), new("reporté", _ticket, "the number of the ticket it is deferred to"), new("écart", _date, "the date the owner decided it")];

    private static readonly IReadOnlyList<State> _assumptionStates =
        [new("confirmée", _reason, "the source that confirms it"), new("décidée", _date, "the date the owner decided it"), new("démentie", _reason, "the source that refutes it")];

    private static readonly IReadOnlyList<State> _criterionStates =
        [new("prouvé", _plain, ""), new("reporté", _ticket, "the number of the ticket it is deferred to")];

    private static readonly IReadOnlyList<State> _findingStates =
        [new("corrigé", _plain, ""), new("écarté", _reason, "the proof or the reason"), new("ticket", _ticket, "the number of the ticket it became")];

    private readonly string _text;

    /// <summary>A brief typed on any system: its line ends are read as <c>\n</c>.</summary>
    public Brief(string text) => _text = text.ReplaceLineEndings("\n");

    public static string RelativePath(int t) => $"docs/plans/T{t}/brief.md";

    /// <summary>The ticket a branch made by <c>pm start</c> names, such as 3 for <c>feat/T3-create-campaign</c>.</summary>
    public static int? TicketOf(string branch) =>
        TicketBranch().Match(branch) is { Success: true } found ? int.Parse(found.Groups[1].Value, CultureInfo.InvariantCulture) : null;

    /// <summary>
    /// The criteria of a ticket: its checkboxes from its acceptance heading to the next one. The issue form writes its
    /// headings one level lower than a ticket typed by hand; a pipe would split a cell of the brief's table.
    /// </summary>
    public static IReadOnlyList<string> Acceptance(string body)
    {
        var part = AcceptancePart().Match(body.ReplaceLineEndings("\n"));
        return part.Success ? [.. Criterion().Matches(part.Groups[2].Value).Select(m => m.Groups[1].Value.Replace('|', '/'))] : [];
    }

    public static string Skeleton(Ticket one, string branch, string commit, DateOnly today)
    {
        var rows = string.Concat(Acceptance(one.Body).Select(criterion => $"| {criterion} | | | à faire |\n"));
        var started = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return $"""
            # {one.Title} : cadrage

            - Ticket : #{one.Number}
            - Branche : {branch}
            - Commit de départ : {commit}, le {started}
            - Parcours : à choisir (petit correctif, ticket simple ou ticket risqué), avec la raison
            - Cadrage approuvé le : en attente

            ## But, dedans, dehors

            {ToWrite} : le but en une phrase, ce que le ticket livre, ce qu'il ne livre pas, ce qui prouvera qu'il est fini.

            ## {_existing}

            {ToWrite} : les pages lues, ou ce qui a été cherché sans rien trouver.

            | Prévu | Dans ce ticket | État |
            |---|---|---|

            ## Faits vérifiés

            | Fait | Source |
            |---|---|

            ## {_assumptions}

            | N° | Hypothèse ou question | Si elle est fausse | État |
            |---|---|---|---|

            ## Conception

            {ToWrite}.

            ## {_criteria}

            | Critère | Tranche | Preuve | État |
            |---|---|---|---|
            {rows}
            ## {_findings}

            | N° | Constat | Venu de | État |
            |---|---|---|---|

            ## Journal

            """;
    }

    public Route? ChosenRoute =>
        RouteLine().Match(_text) is { Success: true } line
            ? _routes.Where(pair => line.Groups[1].Value.StartsWith(pair.Key, StringComparison.OrdinalIgnoreCase)).Select(pair => (Route?)pair.Value).FirstOrDefault()
            : null;

    /// <summary>What stands before the first line of production code: an unwritten part, an open question, no approval.</summary>
    public IReadOnlyList<string> FramingProblems()
    {
        var found = new List<string>();
        found.AddRange(_sections.Where(title => Section(title) is null).Select(title => $"the section « {title} » is missing"));
        found.AddRange(_sections.Where(title => Section(title) is { } part && Unwritten(part)).Select(title => $"the section « {title} » is still to write"));
        if (ChosenRoute is null)
        {
            found.Add("the route is not chosen: petit correctif, ticket simple or ticket risqué, with the reason");
        }

        if (Section(_existing) is { } existing && !HoldsASentence(existing))
        {
            found.Add($"the section « {_existing} » holds no sentence: name the pages read, or what was searched for and not found");
        }

        found.AddRange(StateProblems(_existing, _existingStates, "the planned element"));
        found.AddRange(StateProblems(_assumptions, _assumptionStates, "the assumption or question"));
        var criteria = Rows(_criteria);
        if (Section(_criteria) is not null && criteria.Count == 0)
        {
            found.Add($"the section « {_criteria} » holds no criterion: copy those of the ticket");
        }

        found.AddRange(criteria.Where(row => row.Count < 4 || row[2].Length == 0).Select(row => $"the criterion « {Short(row[0])} » has no proof planned"));
        if (!Approved().IsMatch(_text))
        {
            found.Add("the owner has not approved the framing: no date, as 2026-12-18, after « Cadrage approuvé le »");
        }

        return found;
    }

    /// <summary>What stands before the pull request, past the framing: a criterion without its proof, an unsettled finding.</summary>
    public IReadOnlyList<string> DeliveryProblems() =>
        [.. FramingProblems(), .. StateProblems(_criteria, _criterionStates, "the criterion"), .. StateProblems(_findings, _findingStates, "the finding")];

    /// <summary>The rows of « Constats »: the number of each, and where it came from.</summary>
    public IReadOnlyList<(string Number, string Source)> Findings() =>
        [.. Rows(_findings).Select(row => (row[0], row.Count > 2 ? row[2] : ""))];

    private string? Section(string title)
    {
        var found = Regex.Match(_text, $@"^## {Regex.Escape(title)}[ \t]*$(.*?)(?=^## |\z)", RegexOptions.Multiline | RegexOptions.Singleline, TimeSpan.FromSeconds(1));
        return found.Success ? found.Groups[1].Value : null;
    }

    /// <summary>The rows of a section's table, without its heading and its separator, as their trimmed cells.</summary>
    private List<IReadOnlyList<string>> Rows(string title) =>
        [.. (Section(title) ?? "").Split('\n')
            .Where(line => line.StartsWith('|'))
            .Skip(2)
            .Select(line => (IReadOnlyList<string>)[.. line.Trim().Trim('|').Split('|').Select(cell => cell.Trim())])];

    private IEnumerable<string> StateProblems(string title, IReadOnlyList<State> settled, string what)
    {
        foreach (var row in Rows(title))
        {
            var state = row[^1];
            var named = $"{what} « {Short(row[0])} » is {(state.Length > 0 ? state : "without a state")}";
            var word = settled.FirstOrDefault(s => Regex.IsMatch(state, $@"^{s.Word}\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1)));
            if (word is null || state.Contains('?', StringComparison.Ordinal))
            {
                yield return $"{named}: it needs {string.Join(" or ", settled.Select(s => s.Word))}";
            }
            else if (!Regex.IsMatch(state, $@"^{word.Word}{word.Rest}\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1)))
            {
                yield return $"{named}: it lacks {word.Lacking}";
            }
        }
    }

    /// <summary>A line that starts with the placeholder of the skeleton; a text that only quotes it is written.</summary>
    private static bool Unwritten(string part) => part.Split('\n').Any(line => line.StartsWith(ToWrite, StringComparison.Ordinal));

    private static bool HoldsASentence(string part) =>
        part.Split('\n').Any(line => !string.IsNullOrWhiteSpace(line) && !line.StartsWith('|') && !line.StartsWith("###", StringComparison.Ordinal));

    private static string Short(string cell) => cell.Length <= 60 ? cell : cell[..57] + "...";

    /// <param name="Rest">What must follow the word for the state to be settled.</param>
    /// <param name="Lacking">What to ask for when it does not.</param>
    private sealed record State(string Word, string Rest, string Lacking);

    [GeneratedRegex(@"^[a-z]+/T(\d+)-")]
    private static partial Regex TicketBranch();

    [GeneratedRegex(@"^(#{2,3}) Critères d['’]acceptation[ \t]*$(.*?)(?=^\1 |\z)", RegexOptions.Multiline | RegexOptions.Singleline)]
    private static partial Regex AcceptancePart();

    [GeneratedRegex(@"^- \[[ xX]\] (.+)$", RegexOptions.Multiline)]
    private static partial Regex Criterion();

    [GeneratedRegex(@"^- Parcours : (.*)$", RegexOptions.Multiline)]
    private static partial Regex RouteLine();

    [GeneratedRegex(@"^- Cadrage approuvé le : \d{4}-\d{2}-\d{2}", RegexOptions.Multiline)]
    private static partial Regex Approved();
}
