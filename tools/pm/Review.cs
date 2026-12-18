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
    /// brief that answers each finding of the latest one.
    /// </summary>
    /// <param name="answered">The rows of the brief's « Constats »: their number, then where each came from.</param>
    public static IReadOnlyList<string> Problems(Route? route, IReadOnlyList<Report> reports, IReadOnlyList<string> commits, IReadOnlyList<(string Number, string Source)> answered)
    {
        if (route == Route.SmallFix)
        {
            return [];
        }

        if (Latest(reports, commits) is not { } latest)
        {
            return ["no report of a review is named relecture-<short sha>.md after a commit of this branch: the skill review-ticket writes it, in a session that wrote none of the change"];
        }

        if (FindingsPart().Match(latest.Text.ReplaceLineEndings("\n")) is not { Success: true } part)
        {
            return [$"the report {latest.Name}.md has no section « Constats »: the skill review-ticket gives its form"];
        }

        return [.. Finding().Matches(part.Groups[1].Value)
            .Select(finding => finding.Groups[1].Value)
            .Distinct(StringComparer.Ordinal)
            .Where(n => !answered.Any(row => row.Number == $"R{n}" && row.Source.Contains(latest.Name, StringComparison.Ordinal)))
            .Select(n => $"the finding {n} of {latest.Name}.md has no row in « Constats »: add R{n}, from {latest.Name}, with its state")];
    }

    /// <summary>The report named after the newest commit a report reads.</summary>
    private static Report? Latest(IReadOnlyList<Report> reports, IReadOnlyList<string> commits) =>
        Read([.. reports.Select(report => report.Name)], commits) is [var newest, ..]
            ? reports.First(report => ReportName().Match(report.Name) is { Success: true } name && newest.StartsWith(name.Groups[1].Value, StringComparison.Ordinal))
            : null;

    [GeneratedRegex(@"^relecture-([0-9a-f]{7,40})\z")]
    private static partial Regex ReportName();

    [GeneratedRegex(@"^## (?:\d+\. )?Constats[ \t]*\n(.*?)(?=^## |\z)", RegexOptions.Multiline | RegexOptions.Singleline)]
    private static partial Regex FindingsPart();

    [GeneratedRegex(@"^(\d+)\. ", RegexOptions.Multiline)]
    private static partial Regex Finding();
}
