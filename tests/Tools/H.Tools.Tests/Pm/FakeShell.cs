using System.Text.RegularExpressions;
using Haversack.Tools.Pm;

namespace Haversack.Tools.Tests.Pm;

/// <summary>
/// Answers <c>gh</c> and <c>git</c> as a test planned, records every call, and fails a test on any call it did not plan:
/// a command that writes when it should not is caught that way.
/// </summary>
/// <remarks>A GraphQL call is named after its first field, such as <c>gh api graphql updateProjectV2ItemFieldValue</c>.</remarks>
internal sealed partial class FakeShell : IShell
{
    private readonly List<(string Command, string? Asked, Func<string> Answer)> _answers = [];

    public List<string> Calls { get; } = [];

    public List<string?> Inputs { get; } = [];

    /// <param name="asked">Answers only when the input holds it, such as one page's cursor.</param>
    public FakeShell On(string command, string answer, string? asked = null)
    {
        _answers.Add((command, asked, () => answer));
        return this;
    }

    public FakeShell Failing(string command, string refusal)
    {
        _answers.Add((command, null, () => throw new RefusalException(refusal)));
        return this;
    }

    public string Run(string program, IReadOnlyList<string> arguments, string? input = null)
    {
        var command = string.Join(' ', arguments.Prepend(program));
        if (command == "gh api graphql --input -")
        {
            command = "gh api graphql " + FirstField().Match(input!).Groups[1].Value;
        }

        Calls.Add(command);
        Inputs.Add(input);
        var planned = _answers.FirstOrDefault(answer => answer.Command == command && (answer.Asked is null || input!.Contains(answer.Asked, StringComparison.Ordinal)));
        return planned.Answer is null ? throw new InvalidOperationException($"No answer is planned for: {command}") : planned.Answer();
    }

    /// <summary>The input of the one call to this command.</summary>
    public string InputOf(string command) => Inputs[Calls.IndexOf(command)]!;

    [GeneratedRegex(@"\{(\w+)")]
    private static partial Regex FirstField();
}
