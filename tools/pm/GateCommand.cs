namespace Haversack.Tools.Pm;

/// <summary>
/// What the brief and the commits still lack before the first line of production code, or before the pull request.
/// It reads the working tree and git alone, never GitHub, so that it answers offline and at once.
/// </summary>
internal sealed class GateCommand : ICommand
{
    public const string Code = "code";
    public const string PullRequest = "pr";

    private static readonly Option _smallFix = Option.Flag("small-fix");

    public string Name => "gate";

    public string Summary => "what the brief and the commits lack before code, or before the pull request; offline";

    public Syntax Syntax { get; } = new([new Positional("step", Choices: [Code, PullRequest]), new Positional("ticket", Required: false)], [_smallFix]);

    public int Run(Call call)
    {
        var step = call.Arguments.Positional(0)!;
        var smallFix = call.Arguments.Flag(_smallFix.Name);
        if (smallFix && step == Code)
        {
            throw new WrongUsageException("--small-fix goes with pr: a small fix has no brief, so nothing to gate before its code");
        }

        var t = TicketNumber(call);
        var file = Plans.Brief(call, t);
        if (smallFix && File.Exists(file))
        {
            throw new RefusalException($"T{t} has a brief, {Brief.RelativePath(t)}, so it is not a small fix: gate its pull request without --small-fix, or remove the brief.");
        }

        var problems = new List<string>();
        if (!File.Exists(file))
        {
            if (!smallFix)
            {
                problems.Add($"{Brief.RelativePath(t)} does not exist: `dotnet cleanarch pm brief T{t}` writes its skeleton. Only a small fix has none, and its pull request is gated with `dotnet cleanarch pm gate pr --small-fix`");
            }
        }
        else
        {
            var brief = new Brief(File.ReadAllText(file));
            problems.AddRange(step == Code ? brief.FramingProblems() : brief.DeliveryProblems());
            problems.AddRange(ReportProblems(call, step, file, brief));
        }

        if (step == PullRequest)
        {
            var log = call.Shell.Run("git", ["log", "--no-merges", "--format=%B%x00", "origin/develop..HEAD"]);
            problems.AddRange(CommitMessages.Problems(log.Split('\0').Select(message => message.Trim()).Where(message => message.Length > 0)));
        }

        if (problems.Count == 0)
        {
            call.Out.WriteLine($"T{t}: nothing stands before the {step} gate.");
            return Exit.Done;
        }

        foreach (var problem in problems)
        {
            call.Out.WriteLine($"- {problem}");
        }

        return Exit.Problems;
    }

    private static int TicketNumber(Call call) =>
        call.Arguments.Positional(1) is { } given
            ? Lookup.Number(given)
            : Brief.TicketOf(call.Shell.Run("git", ["branch", "--show-current"]))
                ?? throw new RefusalException("no ticket: name it, as in `dotnet cleanarch pm gate code T12`, or stand on its branch.");

    /// <summary>The reports the route owes this gate; at the pull request, it says which commit the review read, since the commits made after it were not read.</summary>
    private static IReadOnlyList<string> ReportProblems(Call call, string step, string file, Brief brief)
    {
        List<Report> reports = [.. Directory.EnumerateFiles(Path.GetDirectoryName(file)!, "*.md")
            .Where(report => report != file)
            .Select(report => new Report(Path.GetFileNameWithoutExtension(report), File.ReadAllText(report)))];
        var commits = step == PullRequest
            ? call.Shell.Run("git", ["rev-list", "origin/develop..HEAD"]).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            : [];
        if (RequiredReports.Read(Requirement.Review, [.. reports.Select(report => report.Name)], commits) is [var read, ..])
        {
            call.Out.WriteLine($"The review read {read[..7]}: {Array.IndexOf(commits, read)} commit(s) of this branch came after it.");
        }

        return RequiredReports.Problems(step, brief.ChosenRoute, reports, commits, brief.Findings());
    }
}
