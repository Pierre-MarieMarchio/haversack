using System.Text.Json.Nodes;

namespace Haversack.Tools.Pm;

internal sealed class ViewCommand : ICommand
{
    private const string _filter = "mutation($v:ID!,$f:String!){updateProjectV2View(input:{viewId:$v,filter:$f}){clientMutationId}}";

    public string Name => "view";

    public string Summary => "show another epic";

    public Syntax Syntax { get; } = new([new Positional("epic")], [Option.DryRun]);

    public int Run(Call call)
    {
        var reference = call.Arguments.Positional(0)!;
        if (!Integer.TryParse(reference, out var epic))
        {
            throw new WrongUsageException($"argument epic: invalid int value: '{reference}'");
        }

        var board = call.Board;
        var title = board.Tickets.FirstOrDefault(x => x.Epic == epic)?.EpicTitle ?? throw new RefusalException($"epic {epic} does not exist.");
        var view = board.Views.FirstOrDefault(v => v.Name == Rules.CurrentView) ?? throw new RefusalException($"no view {Rules.CurrentView}.");
        call.Out.WriteLine($"{Rules.CurrentView} -> {title}");
        if (!call.Arguments.Flag(Option.DryRun.Name))
        {
            call.GitHub.Graphql(_filter, new JsonObject { ["v"] = view.Id, ["f"] = $"milestone:\"{title}\"" });
        }

        return Exit.Done;
    }
}
