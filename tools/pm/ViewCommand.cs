using System.Text.Json.Nodes;

namespace Haversack.Tools.Pm;

internal sealed class ViewCommand : ICommand
{
    private const string _filter = "mutation($v:ID!,$f:String!){updateProjectV2View(input:{viewId:$v,filter:$f}){clientMutationId}}";

    public string Name => "view";

    public string Summary => "show another epic";

    public Syntax Syntax { get; } = new([new Positional("epic", IsNumber: true)], [Option.DryRun]);

    public int Run(Call call)
    {
        var epic = call.Arguments.NumberAt(0);
        var board = call.Board;
        var title = board.Tickets.FirstOrDefault(x => x.Epic == epic)?.EpicTitle ?? throw new RefusalException($"epic {epic} does not exist.");
        var view = board.Views.FirstOrDefault(v => v.Name == Views.Current) ?? throw new RefusalException($"no view {Views.Current}.");
        call.Out.WriteLine($"{Views.Current} -> {title}");
        if (!call.Arguments.Flag(Option.DryRun.Name))
        {
            call.GitHub.Graphql(_filter, new JsonObject { ["v"] = view.Id, ["f"] = $"milestone:\"{title}\"" });
        }

        return Exit.Done;
    }
}
