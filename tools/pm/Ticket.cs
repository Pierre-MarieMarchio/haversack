namespace Haversack.Tools.Pm;

/// <summary>An issue of the repository, with its card on the board when it has one.</summary>
/// <param name="T">The number its title gives, « T&lt;n&gt; — … », and not the issue number GitHub gives.</param>
/// <param name="Dropped">Closed as not planned.</param>
/// <param name="Blockers">The issue numbers of the open issues that block it.</param>
/// <param name="Started">Its first move to In progress on the board.</param>
/// <param name="Card">The id of its card on the board, if it is on it.</param>
/// <param name="Rank">Its place on the board; past every card when it is not on it.</param>
internal sealed record Ticket(
    int Number,
    string Title,
    string Body,
    string Url,
    int? T,
    bool Open,
    bool Dropped,
    DateTimeOffset? Closed,
    IReadOnlyList<string> Labels,
    int? Epic,
    string? EpicTitle,
    bool Assigned,
    IReadOnlyList<int> Blockers,
    DateTimeOffset? Started,
    string? Card,
    int Rank,
    string? Status,
    string? Priority,
    string? Size)
{
    public const string WithoutCode = "hors-code";

    public string Name => $"{Title} (#{Number})";

    public bool IsStarted => Open && Status is Column.InProgress or Column.InReview;

    public bool HasCode => !Labels.Contains(WithoutCode);
}
