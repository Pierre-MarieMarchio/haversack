using System.Globalization;
using System.Text.Json.Nodes;

namespace Haversack.Tools.Pm;

internal sealed class CreateCommand : ICommand
{
    private const string _addToBoard = "mutation($p:ID!,$c:ID!){addProjectV2ItemById(input:{projectId:$p,contentId:$c}){item{id}}}";

    public string Name => "create";

    public string Summary => "create a ticket in Backlog";

    public Syntax Syntax { get; } = new([], [
        Option.Text("title").Mandatory(),
        Option.Text("type", [.. Rules.Types.Keys]).Mandatory(),
        Option.Number("epic").Mandatory(),
        Option.Text("priority", Rules.Priorities).Mandatory(),
        Option.Text("body-file").Mandatory(),
        Option.Repeated("label"),
        Option.Repeated("blocked-by"),
        Option.DryRun,
    ]);

    public int Run(Call call)
    {
        var arguments = call.Arguments;
        var tickets = call.Board.Tickets;
        var number = tickets.Max(x => x.T) + 1 ?? throw new RefusalException("no ticket has a number to follow: a title reads « T<n> — … ».");
        var epicNumber = arguments.Number("epic", 0);
        var epic = tickets.FirstOrDefault(x => x.Epic == epicNumber) ?? throw new RefusalException($"epic {epicNumber} has no ticket to find it by.");
        var blockers = arguments.Values("blocked-by").Select(reference => Rules.Find(tickets, reference)).ToList();
        var title = $"T{number} — {arguments.Value("title")}";
        var body = BodyFile.Read(arguments.Value("body-file")!);
        var priority = arguments.Value("priority")!;
        string[] labels = [arguments.Value("type")!, .. arguments.Values("label")];
        var blockedBy = blockers.Count > 0 ? string.Join(", ", blockers.Select(Rules.Name)) : "nothing";
        call.Out.WriteLine($"{title}\n- {epic.EpicTitle}\n- labels: {string.Join(", ", labels)}\n- priority: {priority}\n- blocked by: {blockedBy}\n\n{body}");
        if (arguments.Flag(Option.DryRun.Name))
        {
            return Exit.Done;
        }

        var url = call.Shell.Run(
            "gh",
            ["issue", "create", "-R", GitHub.Repository, "--title", title, "--body-file", "-", "--milestone", epic.EpicTitle!, .. labels.SelectMany(label => new[] { "--label", label })],
            body);
        var made = call.GitHub.Rest($"issues/{url[(url.LastIndexOf('/') + 1)..]}");
        var madeNumber = ((int)made["number"]!).ToString(CultureInfo.InvariantCulture);
        foreach (var blocker in blockers)
        {
            var id = call.GitHub.Rest($"issues/{blocker.Number}")["id"]!.DeepClone();
            call.GitHub.Rest($"issues/{madeNumber}/dependencies/blocked_by", new JsonObject { ["issue_id"] = id });
        }

        var board = call.Board;
        var card = (string)call.GitHub.Graphql(_addToBoard, new JsonObject { ["p"] = board.Id, ["c"] = made["node_id"]!.DeepClone() })["addProjectV2ItemById"]!["item"]!["id"]!;
        call.GitHub.SetField(board, card, "Status", "Backlog");
        call.GitHub.SetField(board, card, "Priorité", priority);
        call.Out.WriteLine($"Created: {(string)made["html_url"]!}");
        return Exit.Done;
    }
}
