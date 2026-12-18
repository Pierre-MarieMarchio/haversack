using System.Text.Json.Nodes;

namespace Haversack.Tools.Pm;

internal sealed class NoteCommand : ICommand
{
    private const string _publish = """
        mutation($p:ID!,$b:String!,$s:ProjectV2StatusUpdateStatus!){createProjectV2StatusUpdate(input:{
        projectId:$p,body:$b,status:$s}){clientMutationId}}
        """;

    public string Name => "note";

    public string Summary => "publish a status update";

    public Syntax Syntax { get; } = new([], [
        Option.Text("state", "ON_TRACK", "AT_RISK", "OFF_TRACK", "COMPLETE", "INACTIVE").Mandatory(),
        Option.Text("body-file").Mandatory(),
        Option.DryRun,
    ]);

    public int Run(Call call)
    {
        var state = call.Arguments.Value("state")!;
        var body = BodyFile.Read(call.Arguments.Value("body-file")!);
        var board = call.Board;
        call.Out.WriteLine($"{state}\n\n{body}");
        if (call.Arguments.Flag(Option.DryRun.Name))
        {
            return Exit.Done;
        }

        call.GitHub.Graphql(_publish, new JsonObject { ["p"] = board.Id, ["b"] = body, ["s"] = state });
        call.Out.WriteLine("Published on the board.");
        return Exit.Done;
    }
}
