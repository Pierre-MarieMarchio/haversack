using System.Globalization;
using System.Text.RegularExpressions;

namespace Haversack.Tools.Pm;

internal sealed partial class StartCommand : ICommand
{
    public string Name => "start";

    public string Summary => "branch, assign and move to In progress";

    public Syntax Syntax { get; } = new([new Positional("ticket"), new Positional("words", Required: false)], [Option.Text("type"), Option.DryRun]);

    public int Run(Call call)
    {
        var tickets = call.Board.Tickets;
        var one = Rules.Find(tickets, call.Arguments.Positional(0)!);
        if (Rules.StartProblems(one, tickets) is { Count: > 0 } problems)
        {
            throw new RefusalException($"{Rules.Name(one)} cannot start:\n" + string.Join('\n', problems.Select(p => $"- it {p}")));
        }

        var branch = one.HasCode ? Branch(call, one) : null;
        call.Out.WriteLine($"{Rules.Name(one)}\n- branch: {branch ?? "none, a task without code"}\n- assigned to: you\n- column: In progress");
        if (call.Arguments.Flag(Option.DryRun.Name))
        {
            return Exit.Done;
        }

        if (branch is not null)
        {
            call.Shell.Run("git", ["fetch", "origin", "develop"]);
            call.Shell.Run("git", ["switch", "--no-track", "-c", branch, "origin/develop"]);
        }

        call.Shell.Run("gh", ["issue", "edit", one.Number.ToString(CultureInfo.InvariantCulture), "-R", GitHub.Repository, "--add-assignee", "@me"]);
        call.GitHub.SetField(call.Board, one.Card, "Status", "In progress");
        call.Out.WriteLine($"Started. The pull request closes it with: Closes #{one.Number}");
        return Exit.Done;
    }

    /// <summary>Checked before anything is written; the working tree is read even for a dry run.</summary>
    private static string Branch(Call call, Ticket one)
    {
        var kind = call.Arguments.Value("type") is { Length: > 0 } given ? given : TypeOf(one);
        if (string.IsNullOrEmpty(kind))
        {
            throw new RefusalException("a task needs --type, such as test, docs or build.");
        }

        var words = call.Arguments.Positional(1) ?? "";
        if (!BranchWords().IsMatch(words))
        {
            throw new RefusalException("give one to four lowercase words without accents, such as sign-in.");
        }

        if (call.Shell.Run("git", ["status", "--porcelain"]).Length > 0)
        {
            throw new RefusalException("the working tree holds changes: commit or stash them first.");
        }

        return $"{kind}/T{one.T}-{words}";
    }

    private static string? TypeOf(Ticket one)
    {
        var label = one.Labels.FirstOrDefault(Rules.Types.ContainsKey)
            ?? throw new RefusalException($"{Rules.Name(one)} has 0 types: one of story, task or bug.");
        return Rules.Types[label];
    }

    [GeneratedRegex(@"^[a-z0-9]+(-[a-z0-9]+){0,3}\z")]
    private static partial Regex BranchWords();
}
