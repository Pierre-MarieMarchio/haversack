using System.Text.RegularExpressions;

namespace Haversack.Tools.Pm;

/// <summary>The form « Commit messages » of <c>CONTRIBUTING.md</c> gives a commit, and the authors it refuses.</summary>
internal static partial class CommitMessages
{
    private const int _longestSubject = 72;

    public static IReadOnlyList<string> Problems(IEnumerable<string> messages)
    {
        var found = new List<string>();
        foreach (var message in messages)
        {
            var subject = message.ReplaceLineEndings("\n").Split('\n')[0];
            if (!Subject().IsMatch(subject) || subject.Length > _longestSubject || subject.EndsWith('.'))
            {
                found.Add($"the commit « {subject} » does not follow <type>(<scope>): <summary>, {_longestSubject} characters at most");
            }

            if (ToolSignature().IsMatch(message))
            {
                found.Add($"the commit « {subject} » names an AI tool as an author: remove the line");
            }
        }

        return found;
    }

    [GeneratedRegex(@"^[a-z]+(\([a-z0-9-]+\))?!?: \S|^Revert """)]
    private static partial Regex Subject();

    // A person may bear the name of a tool, and a generator may be named: a tool signs with its vendor's address.
    [GeneratedRegex(
        @"^co-authored-by:.*(@(anthropic|openai|cursor|mistral)\.|@aider\.chat|copilot@)|generated with\W+(claude|codex|openai|chatgpt|copilot|mistral|vibe|cursor|gemini|aider)",
        RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex ToolSignature();
}
