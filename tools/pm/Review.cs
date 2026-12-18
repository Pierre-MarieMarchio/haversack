using System.Text.RegularExpressions;

namespace Haversack.Tools.Pm;

/// <summary>
/// Whether a session that wrote none of the change has read it: the skill <c>review-ticket</c> leaves its report in the
/// ticket's folder, named after the commit it read, such as <c>relecture-4ff7f95.md</c>.
/// </summary>
internal static partial class Review
{
    /// <summary>The commits of the branch, newest first as <c>git rev-list</c> gives them, that a report is named after.</summary>
    public static IReadOnlyList<string> Read(IEnumerable<string> reports, IReadOnlyList<string> commits)
    {
        var named = reports.SelectMany(report => ShortHash().Matches(report)).Select(match => match.Value).ToList();
        return [.. commits.Where(commit => named.Exists(hash => commit.StartsWith(hash, StringComparison.Ordinal)))];
    }

    /// <summary>Past a small fix, the pull request waits for a report named after a commit of the branch.</summary>
    public static IReadOnlyList<string> Problems(Route? route, IEnumerable<string> reports, IReadOnlyList<string> commits) =>
        route == Route.SmallFix || Read(reports, commits).Count > 0
            ? []
            : ["no report of a review is named after a commit of this branch: the skill review-ticket writes it, in a session that wrote none of the change"];

    [GeneratedRegex(@"(?<![0-9a-f])[0-9a-f]{7,40}(?![0-9a-f])")]
    private static partial Regex ShortHash();
}
