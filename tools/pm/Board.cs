using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Haversack.Tools.Pm;

/// <summary>An option of a field, or a view: what the board calls it, and its id.</summary>
internal sealed record Named(string Name, string Id);

internal sealed record Field(string Name, string Id, IReadOnlyList<Named> Options);

/// <summary>The board, its fields and views, and every issue of the repository as a <see cref="Ticket"/>.</summary>
internal sealed partial record Board(string Id, IReadOnlyDictionary<string, Field> Fields, IReadOnlyList<Named> Views, IReadOnlyList<Ticket> Tickets)
{
    private const string _items = """
        query($o:String!,$b:Int!,$c:String){user(login:$o){projectV2(number:$b){id
        fields(first:50){nodes{... on ProjectV2SingleSelectField{id name options{id name}}}}
        views(first:20){nodes{id name}}
        items(first:100,after:$c){pageInfo{hasNextPage endCursor} nodes{id content{... on Issue{number}}
        status:fieldValueByName(name:"Status"){... on ProjectV2ItemFieldSingleSelectValue{name}}
        priority:fieldValueByName(name:"Priorité"){... on ProjectV2ItemFieldSingleSelectValue{name}}
        size:fieldValueByName(name:"Taille"){... on ProjectV2ItemFieldSingleSelectValue{name}}}}}}}
        """;

    private const string _issues = """
        query($o:String!,$n:String!,$c:String){repository(owner:$o,name:$n){issues(first:50,after:$c){
        pageInfo{hasNextPage endCursor} nodes{number title body state stateReason closedAt url
        labels(first:20){nodes{name}} milestone{number title} assignees(first:5){totalCount}
        blockedBy(first:50){nodes{number state}}
        timelineItems(first:100,itemTypes:[PROJECT_V2_ITEM_STATUS_CHANGED_EVENT]){nodes{
        ... on ProjectV2ItemStatusChangedEvent{createdAt status}}}}}}}
        """;

    /// <exception cref="RefusalException">The board has no field of that name.</exception>
    public Field Field(string name) => Fields.TryGetValue(name, out var found) ? found : throw new RefusalException($"the board has no field {name}.");

    public static Board Load(GitHub github)
    {
        var itemPages = Pages(github, _items, new JsonObject { ["o"] = GitHub.Owner, ["b"] = GitHub.BoardNumber }, data => data["user"]!["projectV2"]!["items"]!);
        var project = itemPages[0]["user"]!["projectV2"]!;
        var cards = new Dictionary<int, (JsonNode Card, int Rank)>();
        foreach (var card in itemPages.SelectMany(page => Nodes(page["user"]!["projectV2"]!["items"]!)))
        {
            // A draft has no content, and a pull request on the board has no issue number: neither is a ticket.
            if (card["content"]?["number"] is { } number)
            {
                cards[(int)number] = (card, cards.Count);
            }
        }

        var fields = Nodes(project["fields"]!)
            .Where(field => field["name"] is not null)
            .Select(field => new Field(
                (string)field["name"]!,
                (string)field["id"]!,
                [.. field["options"]!.AsArray().Select(o => new Named((string)o!["name"]!, (string)o["id"]!))]))
            .ToDictionary(field => field.Name, StringComparer.Ordinal);
        var views = Nodes(project["views"]!).Select(view => new Named((string)view["name"]!, (string)view["id"]!)).ToList();
        var tickets = Pages(github, _issues, new JsonObject { ["o"] = GitHub.Owner, ["n"] = GitHub.Name }, data => data["repository"]!["issues"]!)
            .SelectMany(page => Nodes(page["repository"]!["issues"]!))
            .Select(issue => cards.TryGetValue((int)issue["number"]!, out var found) ? ToTicket(issue, found.Card, found.Rank) : ToTicket(issue, null, cards.Count))
            .ToList();
        return new Board((string)project["id"]!, fields, views, tickets);
    }

    /// <summary>The <c>data</c> of every page, each asked for with the cursor the previous one ended on.</summary>
    /// <param name="connection">Where a page holds its <c>pageInfo</c> and its <c>nodes</c>.</param>
    private static List<JsonNode> Pages(GitHub github, string query, JsonObject variables, Func<JsonNode, JsonNode> connection)
    {
        var pages = new List<JsonNode>();
        string? cursor = null;
        bool more;
        do
        {
            var asked = (JsonObject)variables.DeepClone();
            asked["c"] = cursor;
            var data = github.Graphql(query, asked);
            pages.Add(data);
            var pageInfo = connection(data)["pageInfo"]!;
            more = (bool)pageInfo["hasNextPage"]!;
            cursor = (string?)pageInfo["endCursor"];
        }
        while (more);
        return pages;
    }

    private static IEnumerable<JsonNode> Nodes(JsonNode connection) => connection["nodes"]!.AsArray().OfType<JsonNode>();

    private static Ticket ToTicket(JsonNode issue, JsonNode? card, int rank)
    {
        var title = (string)issue["title"]!;
        var epicTitle = (string?)issue["milestone"]?["title"];
        var number = TicketNumber().Match(title);
        var epic = EpicNumber().Match(epicTitle ?? "");
        var started = issue["timelineItems"]!["nodes"]!.AsArray()
            .Where(change => (string?)change?["status"] == Column.InProgress)
            .Select(change => When((string)change!["createdAt"]!))
            .ToList();
        return new Ticket(
            Number: (int)issue["number"]!,
            Title: title,
            Body: (string)issue["body"]!,
            Url: (string)issue["url"]!,
            T: number.Success ? int.Parse(number.Groups[1].Value, CultureInfo.InvariantCulture) : null,
            Open: (string?)issue["state"] == "OPEN",
            Dropped: (string?)issue["stateReason"] == "NOT_PLANNED",
            Closed: (string?)issue["closedAt"] is { } closed ? When(closed) : null,
            Labels: [.. issue["labels"]!["nodes"]!.AsArray().Select(label => (string)label!["name"]!)],
            Epic: epic.Success ? int.Parse(epic.Groups[1].Value, CultureInfo.InvariantCulture) : null,
            EpicTitle: epicTitle,
            Assigned: (int)issue["assignees"]!["totalCount"]! > 0,
            Blockers: [.. issue["blockedBy"]!["nodes"]!.AsArray().Where(b => (string?)b!["state"] == "OPEN").Select(b => (int)b!["number"]!)],
            Started: started.Count > 0 ? started.Min() : null,
            Card: (string?)card?["id"],
            Rank: rank,
            Status: (string?)card?["status"]?["name"],
            Priority: (string?)card?["priority"]?["name"],
            Size: (string?)card?["size"]?["name"]);
    }

    private static DateTimeOffset When(string text) => DateTimeOffset.Parse(text, CultureInfo.InvariantCulture);

    [GeneratedRegex(@"^T(\d+) — \S")]
    private static partial Regex TicketNumber();

    [GeneratedRegex(@"^Epic (\d+) ")]
    private static partial Regex EpicNumber();
}
