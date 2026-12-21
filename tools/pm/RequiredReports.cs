using System.Text.RegularExpressions;

namespace Haversack.Tools.Pm;

/// <summary>A report an agent left in the ticket's folder: its file name without <c>.md</c>, and its text.</summary>
internal sealed record Report(string Name, string Text);

/// <summary>
/// A report that an agent owes a gate, and that the brief answers. A report starts with its model and its effort, and its
/// section « Constats » numbers each finding <c>1.</c>, <c>2.</c>… at the start of a line; the brief answers finding
/// <c>n</c> by a row of its own « Constats » that names the report it comes from, numbered <paramref name="Row"/> then
/// <c>n</c>, as <c>R1</c>.
/// </summary>
/// <param name="Step">The gate that waits for it.</param>
/// <param name="Routes">The routes of the tickets that owe it.</param>
/// <param name="Name">The file name without <c>.md</c>; a report named after a commit adds <c>-&lt;short sha&gt;</c> to it.</param>
/// <param name="AfterCommit">Whether the report is named after the commit it read, so that the commits made later are known.</param>
/// <param name="Row">The letter of the brief's rows for its findings, or nothing when the brief has no row for them.</param>
/// <param name="Cumulative">Whether a later pass goes on with the numbers of the pass before, so that a row is one finding.</param>
/// <param name="Agent">The agent that writes it.</param>
/// <param name="Skill">The skill that gives its form.</param>
internal sealed record Requirement(string Step, IReadOnlyList<Route> Routes, string Name, bool AfterCommit, string? Row, bool Cumulative, string Agent, string Skill)
{
    public static readonly Requirement SecondLook = new(GateCommand.Code, [Route.Risky], "second-regard", false, "S", false, "second-regard", "second-look");

    public static readonly Requirement Measures = new(GateCommand.Code, [Route.Risky], "mesures", false, null, false, "mesureur", "measure-facts");

    public static readonly Requirement Guarantees = new(GateCommand.PullRequest, [Route.Simple, Route.Risky], "garanties", true, "G", true, "garanties", "check-guarantees");

    public static readonly Requirement Review = new(GateCommand.PullRequest, [Route.Simple, Route.Risky], "relecture", true, "R", true, "reviewer", "review-ticket");

    public static readonly IReadOnlyList<Requirement> All = [SecondLook, Measures, Guarantees, Review];

    public string FileName => AfterCommit ? $"{Name}-<short sha>.md" : $"{Name}.md";
}

/// <summary>What each gate finds missing among the reports that the agents owe it, and among the rows of the brief that answer them.</summary>
internal static partial class RequiredReports
{
    /// <summary>The commits of the branch, newest first as <c>git rev-list</c> gives them, that a report of this requirement is named after.</summary>
    public static IReadOnlyList<string> Read(Requirement required, IEnumerable<string> reports, IReadOnlyList<string> commits)
    {
        var named = reports.Select(report => Hash(required, report)).OfType<string>().ToList();
        return [.. commits.Where(commit => named.Exists(hash => commit.StartsWith(hash, StringComparison.Ordinal)))];
    }

    /// <summary>
    /// What a gate waits for, past a small fix, which owes none: each report its route owes, with its first line, and a row
    /// of the brief for each finding of the latest. A ticket whose route is not chosen owes what a simple ticket owes.
    /// A row number taken twice is named once, though each report that numbers its findings on finds it.
    /// </summary>
    /// <param name="answered">The rows of the brief's « Constats »: their number, then where each came from.</param>
    public static IReadOnlyList<string> Problems(string step, Route? route, IReadOnlyList<Report> reports, IReadOnlyList<string> commits, IReadOnlyList<(string Number, string Source)> answered) =>
        [.. Requirement.All
            .Where(required => required.Step == step && required.Routes.Contains(route ?? Route.Simple))
            .SelectMany(required => Problems(required, reports, commits, answered))
            .Distinct()];

    private static List<string> Problems(Requirement required, IReadOnlyList<Report> reports, IReadOnlyList<string> commits, IReadOnlyList<(string Number, string Source)> answered)
    {
        var passes = Passes(required, reports, commits);
        if (passes is not [var latest, ..])
        {
            return [$"no report is named {required.FileName}{(required.AfterCommit ? " after a commit of this branch" : "")}: the agent `{required.Agent}` writes it, through the skill `{required.Skill}`"];
        }

        List<string> problems = [];
        if (!ModelLine().IsMatch(latest.Text))
        {
            problems.Add($"the report {latest.Name}.md does not start with « Modèle, effort : <model id> (déclaré : <model>), <effort> »: the skill `{required.Skill}` gives its first line");
        }

        if (required.Row is not { } row)
        {
            return problems;
        }

        if (Findings(latest) is not { } findings)
        {
            problems.Add($"the report {latest.Name}.md has no section « Constats »: the skill `{required.Skill}` gives its form");
            return problems;
        }

        if (required.Cumulative)
        {
            problems.AddRange(NumberingProblems(latest, passes.Skip(1), findings, answered));
        }

        problems.AddRange(findings
            .Where(n => !answered.Any(answer => answer.Number == $"{row}{n}" && answer.Source.Contains(latest.Name, StringComparison.Ordinal)))
            .Select(n => $"the finding {n} of {latest.Name}.md has no row in « Constats »: add {row}{n}, from {latest.Name}, with its state"));
        return problems;
    }

    /// <summary>The reports of a requirement, the latest first: those named after a commit of the branch, or the one of its name.</summary>
    private static List<Report> Passes(Requirement required, IReadOnlyList<Report> reports, IReadOnlyList<string> commits) =>
        required.AfterCommit
            ? [.. Read(required, reports.Select(report => report.Name), commits).Select(commit => reports.First(report => Hash(required, report.Name) is { } hash && commit.StartsWith(hash, StringComparison.Ordinal)))]
            : [.. reports.Where(report => report.Name == required.Name)];

    private static List<string> NumberingProblems(Report latest, IEnumerable<Report> earlierPasses, List<int> findings, IReadOnlyList<(string Number, string Source)> answered)
    {
        List<string> problems = [.. answered
            .GroupBy(row => row.Number, StringComparer.Ordinal)
            .Where(rows => rows.Count() > 1)
            .Select(rows => $"{rows.Count()} rows of « Constats » are numbered {rows.Key}: number each finding once")];

        var earlier = earlierPasses.Select(report => (report.Name, Last: Findings(report)?.DefaultIfEmpty().Max() ?? 0)).OrderByDescending(report => report.Last).FirstOrDefault();
        if (earlier.Name is not null && findings.Count > 0 && earlier.Last >= findings.Min())
        {
            problems.Add($"the report {latest.Name}.md numbers a finding {findings.Min()}, which {earlier.Name}.md already numbers: a later pass goes on from {earlier.Last + 1}");
        }

        return problems;
    }

    /// <summary>The commit a report is named after, such as <c>4ff7f95</c> for <c>relecture-4ff7f95</c>, or nothing when it is named otherwise.</summary>
    private static string? Hash(Requirement required, string report) =>
        required.AfterCommit && report.StartsWith($"{required.Name}-", StringComparison.Ordinal) && report[(required.Name.Length + 1)..] is { Length: >= 7 and <= 40 } hash && hash.All(char.IsAsciiHexDigitLower)
            ? hash
            : null;

    /// <summary>The numbers of the findings of a report, or nothing when it has no section « Constats ».</summary>
    private static List<int>? Findings(Report report) =>
        FindingsPart().Match(report.Text.ReplaceLineEndings("\n")) is { Success: true } part
            ? [.. Finding().Matches(part.Groups[1].Value).Select(finding => int.Parse(finding.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture)).Distinct()]
            : null;

    [GeneratedRegex(@"\AModèle, effort : \S")]
    private static partial Regex ModelLine();

    [GeneratedRegex(@"^## (?:\d+\. )?Constats[ \t]*\n(.*?)(?=^## |\z)", RegexOptions.Multiline | RegexOptions.Singleline)]
    private static partial Regex FindingsPart();

    [GeneratedRegex(@"^([1-9][0-9]{0,3})\. ", RegexOptions.Multiline)]
    private static partial Regex Finding();
}
