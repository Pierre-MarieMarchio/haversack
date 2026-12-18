namespace Haversack.Tools.Pm;

/// <summary>Writes the skeleton of a started ticket's brief, with its criteria copied from the ticket.</summary>
internal sealed class BriefCommand : ICommand
{
    public string Name => "brief";

    public string Summary => "write the skeleton of a ticket's brief under docs/plans/, which git ignores";

    public Syntax Syntax { get; } = new([new Positional("ticket")], []);

    public int Run(Call call)
    {
        var one = call.Board.Tickets.Find(call.Arguments.Positional(0)!);
        var t = one.T!.Value;
        var file = Brief.PathOf(call.Root, t);
        if (File.Exists(file))
        {
            throw new RefusalException($"{Brief.RelativePath(t)} exists already: it is the memory of this work, so edit it.");
        }

        var branch = call.Shell.Run("git", ["branch", "--show-current"]);
        if (Brief.TicketOf(branch) != t)
        {
            throw new RefusalException($"the branch {(branch.Length > 0 ? branch : "in hand")} is not the one of {one.Name}: run start first.");
        }

        var commit = call.Shell.Run("git", ["rev-parse", "--short", "HEAD"]);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, Brief.Skeleton(one, branch, commit, DateOnly.FromDateTime(call.Clock.GetLocalNow().DateTime)));
        call.Out.WriteLine($"Written: {Brief.RelativePath(t)}, which git ignores. Fill it as docs/guides/travailler-avec-des-agents.md says, then run `dotnet cleanarch pm gate code`.");
        return Exit.Done;
    }
}
