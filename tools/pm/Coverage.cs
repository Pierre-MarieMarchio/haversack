using System.Globalization;
using System.Text.RegularExpressions;

namespace Haversack.Tools.Pm;

/// <summary>Whether every story and every rule of <c>docs/features/</c> is carried by a ticket.</summary>
internal static partial class Coverage
{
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

    /// <summary>What no ticket carries, a dropped ticket carrying nothing.</summary>
    public static IEnumerable<string> Problems(IEnumerable<Ticket> tickets, IReadOnlyList<string> acceptance, IReadOnlyList<string> rules) =>
        Uncovered(tickets.Where(x => !x.Dropped).Select(x => x.Body), acceptance, rules).Select(one => $"{one} is in no ticket");

    /// <summary>Each story or rule a text cites, a range such as « US-01-01 à US-01-03 » counting every one in it.</summary>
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

    [GeneratedRegex(@"\b((?:US-\d+|RB-\d+|R-[A-Z]+)-)(\d+)(?: à \1(\d+))?")]
    private static partial Regex CitedRule();

    [GeneratedRegex(@"^#+ (US-\d+-\d+) ", RegexOptions.Multiline)]
    private static partial Regex Story();

    [GeneratedRegex(@"^\| (R(?:B-\d+|-[A-Z]+)-\d+)[a-z]? \|", RegexOptions.Multiline)]
    private static partial Regex Rule();

    [GeneratedRegex(@"^[ \t]*@[^\r\n]+", RegexOptions.Multiline)]
    private static partial Regex Tags();
}
