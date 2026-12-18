using System.Globalization;
using System.Text.Json.Nodes;
using Haversack.Tools.Pm;

namespace Haversack.Tools.Tests.Pm;

/// <summary>The two GraphQL answers that make a board of these tickets, each in one page.</summary>
internal static class BoardFixture
{
    public const string Items = "gh api graphql user";
    public const string Issues = "gh api graphql repository";
    public const string CurrentView = "view-now";

    public static readonly IReadOnlyDictionary<string, string[]> Fields = new Dictionary<string, string[]>
    {
        [BoardField.Status] = [Column.Backlog, Column.Ready, Column.InProgress, Column.InReview, Column.Done],
        [BoardField.Priority] = [.. Priorities.All],
        [BoardField.Size] = [.. Sizes.All],
    };

    public static FakeShell Holding(this FakeShell shell, params Ticket[] tickets) =>
        shell.On(Items, ItemsAnswer(tickets)).On(Issues, IssuesAnswer(tickets));

    private static readonly Dictionary<string, string> _fieldIds = new()
    {
        [BoardField.Status] = "status",
        [BoardField.Priority] = "priority",
        [BoardField.Size] = "size",
    };

    /// <summary>The field and the option a mutation sends to set this value.</summary>
    public static string Sent(string field, string option) => $$"""
        "f":"{{_fieldIds[field]}}","o":"{{OptionId(field, option)}}"
        """;

    private static string OptionId(string field, string option) => $"{_fieldIds[field]}-{option}";

    public static string ItemsAnswer(IEnumerable<Ticket> tickets, params JsonNode[] others)
    {
        var cards = tickets.Where(x => x.Card is not null).OrderBy(x => x.Rank).Select(Card).Concat(others);
        var fields = Fields.Select(field => new JsonObject
        {
            ["id"] = _fieldIds[field.Key],
            ["name"] = field.Key,
            ["options"] = new JsonArray([.. field.Value.Select(option => new JsonObject { ["id"] = OptionId(field.Key, option), ["name"] = option })]),
        });
        JsonNode project = new JsonObject
        {
            ["id"] = "board",
            ["fields"] = new JsonObject { ["nodes"] = new JsonArray([.. fields, new JsonObject()]) },
            ["views"] = Nodes(
                new JsonObject { ["id"] = "view-all", ["name"] = "Tout" },
                new JsonObject { ["id"] = CurrentView, ["name"] = Views.Current }),
            ["items"] = Page(cards),
        };
        return new JsonObject { ["data"] = new JsonObject { ["user"] = new JsonObject { ["projectV2"] = project } } }.ToJsonString();
    }

    public static string IssuesAnswer(IEnumerable<Ticket> tickets, string? next = null) =>
        new JsonObject { ["data"] = new JsonObject { ["repository"] = new JsonObject { ["issues"] = Page(tickets.Select(Issue), next) } } }.ToJsonString();

    private static JsonObject Page(IEnumerable<JsonNode> nodes, string? next = null) => new()
    {
        ["pageInfo"] = new JsonObject { ["hasNextPage"] = next is not null, ["endCursor"] = next },
        ["nodes"] = new JsonArray([.. nodes]),
    };

    private static JsonObject Nodes(params JsonNode[] nodes) => new() { ["nodes"] = new JsonArray(nodes) };

    private static JsonObject Card(Ticket one) => new()
    {
        ["id"] = one.Card,
        ["content"] = new JsonObject { ["number"] = one.Number },
        ["status"] = Selected(one.Status),
        ["priority"] = Selected(one.Priority),
        ["size"] = Selected(one.Size),
    };

    private static JsonObject? Selected(string? name) => name is null ? null : new JsonObject { ["name"] = name };

    private static JsonObject Issue(Ticket one) => new()
    {
        ["number"] = one.Number,
        ["title"] = one.Title,
        ["body"] = one.Body,
        ["state"] = one.Open ? "OPEN" : "CLOSED",
        ["stateReason"] = one switch { { Dropped: true } => "NOT_PLANNED", { Open: true } => null, _ => "COMPLETED" },
        ["closedAt"] = Date(one.Closed),
        ["url"] = one.Url,
        ["labels"] = Nodes([.. one.Labels.Select(label => new JsonObject { ["name"] = label })]),
        ["milestone"] = one.EpicTitle is null ? null : new JsonObject { ["number"] = one.Epic, ["title"] = one.EpicTitle },
        ["assignees"] = new JsonObject { ["totalCount"] = one.Assigned ? 1 : 0 },
        ["blockedBy"] = Nodes([.. one.Blockers.Select(number => new JsonObject { ["number"] = number, ["state"] = "OPEN" })]),
        ["timelineItems"] = Nodes([.. StatusChanges(one)]),
    };

    /// <summary>The latest move first: GitHub promises no order, and the first move to In progress is the one that counts.</summary>
    private static IEnumerable<JsonNode> StatusChanges(Ticket one)
    {
        if (one.Started is { } started)
        {
            yield return new JsonObject { ["createdAt"] = Date(started.AddDays(2)), ["status"] = Column.InProgress };
            yield return new JsonObject { ["createdAt"] = Date(started.AddDays(1)), ["status"] = Column.InReview };
            yield return new JsonObject { ["createdAt"] = Date(started), ["status"] = Column.InProgress };
        }

        yield return new JsonObject();
    }

    private static string? Date(DateTimeOffset? when) => when?.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
}
