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
        var one = tickets.Find(call.Arguments.Positional(0)!);
        if (Readiness.StartProblems(one, tickets) is { Count: > 0 } problems)
        {
            throw Readiness.Refusal(one, "cannot start", problems);
        }

        var branch = one.HasCode ? Branch(call, one) : null;
        IReadOnlyList<Step> steps = [.. branch is null ? [] : new[] { BranchStep(call, branch) }, AssigneeStep(call, one), ColumnStep(call, one)];
        call.Out.WriteLine(one.Name);
        if (branch is null)
        {
            call.Out.WriteLine("- branch: none, a task without code");
        }

        foreach (var step in steps)
        {
            call.Out.WriteLine(step.Plan);
        }

        if (call.Arguments.Flag(Option.DryRun.Name))
        {
            return Exit.Done;
        }

        for (var next = 0; next < steps.Count; next++)
        {
            try
            {
                if (!steps[next].Done)
                {
                    steps[next].Make();
                }
            }
            catch (RefusalException failure)
            {
                var done = next == 0 ? "nothing" : string.Join(", ", steps.Take(next).Select(step => step.Name));
                var left = string.Join(", ", steps.Skip(next).Select(step => step.Name));
                throw new RefusalException($"{failure.Message}\n- done: {done}\n- left: {left}; run start again to finish");
            }
        }

        call.Out.WriteLine($"Started. The pull request closes it with: Closes #{one.Number}");
        if (branch is not null)
        {
            call.Out.WriteLine($"Next, before any production code: frame it. `dotnet cleanarch pm brief T{one.T}` writes the skeleton; a small fix needs none.");
        }
        return Exit.Done;
    }

    /// <summary>
    /// A branch made by an earlier start is switched to, not made again. <c>git branch --list</c> marks the current one
    /// with <c>*</c>, and one checked out in another worktree with <c>+</c>: git refuses to switch to that one, and the
    /// work goes on in its worktree, so both count as done.
    /// </summary>
    private static Step BranchStep(Call call, string branch)
    {
        var listed = call.Shell.Run("git", ["branch", "--list", branch]);
        if (listed.Length == 0)
        {
            return new Step($"the branch {branch}", $"- branch: {branch}", Done: false, () =>
            {
                call.Shell.Run("git", ["fetch", "origin", "develop"]);
                call.Shell.Run("git", ["switch", "--no-track", "-c", branch, "origin/develop"]);
            });
        }

        return listed[0] is '*' or '+'
            ? new Step($"the branch {branch}", $"- branch: {branch}, already done", Done: true, () => { })
            : new Step($"the branch {branch}", $"- branch: {branch}, already made: switch to it", Done: false, () => call.Shell.Run("git", ["switch", branch]));
    }

    /// <summary>Any assignee counts, as for the board's rules.</summary>
    private static Step AssigneeStep(Call call, Ticket one) => new(
        "the assignee",
        one.Assigned ? "- assigned to: already done" : "- assigned to: you",
        one.Assigned,
        () => call.Shell.Run("gh", ["issue", "edit", one.Number.ToString(CultureInfo.InvariantCulture), "-R", GitHub.Repository, "--add-assignee", "@me"]));

    /// <summary>Never done on a restart: a ticket already In progress is refused before any step.</summary>
    private static Step ColumnStep(Call call, Ticket one) =>
        new($"the column {Column.InProgress}", $"- column: {Column.InProgress}", Done: false, () => call.SetField(one.Card!, BoardField.Status, Column.InProgress));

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
        var label = one.Labels.FirstOrDefault(TicketTypes.Branches.ContainsKey)
            ?? throw new RefusalException($"{one.Name} has 0 types: one of story, task or bug.");
        return TicketTypes.Branches[label];
    }

    [GeneratedRegex(@"^[a-z0-9]+(-[a-z0-9]+){0,3}\z")]
    private static partial Regex BranchWords();

    /// <param name="Name">How a failure names it, among the steps done and those left.</param>
    /// <param name="Plan">Its line in the plan shown before anything is written.</param>
    /// <param name="Done">Already done by an earlier start.</param>
    private sealed record Step(string Name, string Plan, bool Done, Action Make);
}
