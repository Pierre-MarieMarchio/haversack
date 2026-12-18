using System.Text.RegularExpressions;

namespace Haversack.Tools.Pm;

/// <summary>A report the skill <c>review-ticket</c> left in the ticket's folder: its file name without <c>.md</c>, and its text.</summary>
internal sealed record Report(string Name, string Text);

/// <summary>
/// Whether a session that wrote none of the change has read it, and whether the brief answers what it found. The skill
/// <c>review-ticket</c> names its report <c>relecture-&lt;short sha&gt;.md</c> after the commit it read, and numbers its
/// findings <c>1.</c>, <c>2.</c>… at the start of a line of its section « Constats ». The brief answers finding
/// <c>n</c> by a row <c>R&lt;n&gt;</c> of its own « Constats » that names the report it comes from.
/// </summary>
internal static partial class Review
{
    /// <summary>The commits of the branch, newest first as <c>git rev-list</c> gives them, that a report is named after.</summary>
    public static IReadOnlyList<string> Read(IEnumerable<string> reports, IReadOnlyList<string> commits)
    {
        var named = reports.Select(report => ReportName().Match(report)).Where(match => match.Success).Select(match => match.Groups[1].Value).ToList();
        return [.. commits.Where(commit => named.Exists(hash => commit.StartsWith(hash, StringComparison.Ordinal)))];
    }

    /// <summary>
    /// Past a small fix, the pull request waits for a report named after a commit of the branch, and for a row of the
    /// brief that answers each finding of the latest one. A report of corrections goes on with the numbers of the
    /// reports before it, so that each row <c>R&lt;n&gt;</c> of the brief is one finding.
    /// </summary>
    /// <param name="answered">The rows of the brief's « Constats »: their number, then where each came from.</param>
    public static IReadOnlyList<string> Problems(Route? route, IReadOnlyList<Report> reports, IReadOnlyList<string> commits, IReadOnlyList<(string Number, string Source)> answered)
    {
        if (route == Route.SmallFix)
        {
            return [];
        }

        var read = Read([.. reports.Select(report => report.Name)], commits);
        if (read.Count == 0)
        {
            return ["no report of a review is named relecture-<short sha>.md after a commit of this branch: the skill review-ticket writes it, in a session that wrote none of the change"];
        }

        var latest = Named(reports, read[0]);
        if (Findings(latest) is not { } findings)
        {
            return [$"the report {latest.Name}.md has no section « Constats »: the skill review-ticket gives its form"];
        }

        List<string> problems = [.. answered
            .GroupBy(row => row.Number, StringComparer.Ordinal)
            .Where(rows => rows.Count() > 1)
            .Select(rows => $"{rows.Count()} rows of « Constats » are numbered {rows.Key}: number each finding once")];

        var earlier = read.Skip(1).Select(commit => Named(reports, commit)).Select(report => (report.Name, Last: Findings(report)?.DefaultIfEmpty().Max() ?? 0)).OrderByDescending(report => report.Last).FirstOrDefault();
        if (earlier.Name is not null && findings.Count > 0 && earlier.Last >= findings.Min())
        {
            problems.Add($"the report {latest.Name}.md numbers a finding {findings.Min()}, which {earlier.Name}.md already numbers: a report of corrections goes on from {earlier.Last + 1}");
        }

        problems.AddRange(findings
            .Where(n => !answered.Any(row => row.Number == $"R{n}" && row.Source.Contains(latest.Name, StringComparison.Ordinal)))
            .Select(n => $"the finding {n} of {latest.Name}.md has no row in « Constats »: add R{n}, from {latest.Name}, with its state"));
        return problems;
    }

    private static Report Named(IReadOnlyList<Report> reports, string commit) =>
        reports.First(report => ReportName().Match(report.Name) is { Success: true } name && commit.StartsWith(name.Groups[1].Value, StringComparison.Ordinal));

    /// <summary>The numbers of the findings of a report, or nothing when it has no section « Constats ».</summary>
    private static List<int>? Findings(Report report) =>
        FindingsPart().Match(report.Text.ReplaceLineEndings("\n")) is { Success: true } part
            ? [.. Finding().Matches(part.Groups[1].Value).Select(finding => int.Parse(finding.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture)).Distinct()]
            : null;

    [GeneratedRegex(@"^relecture-([0-9a-f]{7,40})\z")]
    private static partial Regex ReportName();

    [GeneratedRegex(@"^## (?:\d+\. )?Constats[ \t]*\n(.*?)(?=^## |\z)", RegexOptions.Multiline | RegexOptions.Singleline)]
    private static partial Regex FindingsPart();

    [GeneratedRegex(@"^([1-9][0-9]{0,3})\. ", RegexOptions.Multiline)]
    private static partial Regex Finding();
}
