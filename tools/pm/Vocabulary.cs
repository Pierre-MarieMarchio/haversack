namespace Haversack.Tools.Pm;

/// <summary>The columns of the board, as its Status field names them.</summary>
internal static class Column
{
    public const string Backlog = "Backlog";
    public const string Ready = "Ready";
    public const string InProgress = "In progress";
    public const string InReview = "In review";
    public const string Done = "Done";
}

/// <summary>The fields of the board that a command writes.</summary>
internal static class BoardField
{
    public const string Status = "Status";
    public const string Priority = "Priorité";
    public const string Size = "Taille";
}

internal static class Priorities
{
    public const string Must = "Must";
    public const string Should = "Should";
    public const string Could = "Could";

    public static readonly IReadOnlyList<string> All = [Must, Should, Could];

    /// <summary>Its place in <see cref="All"/>; past them all for no priority.</summary>
    public static int Rank(string? priority)
    {
        if (priority is null)
        {
            return All.Count;
        }

        return All.Contains(priority) ? All.ToList().IndexOf(priority) : throw new RefusalException($"{priority} is no priority: one of {string.Join(", ", All)}.");
    }
}

internal static class Sizes
{
    public const string Small = "S";
    public const string Medium = "M";
    public const string Large = "L";

    public static readonly IReadOnlyList<string> All = [Small, Medium, Large];
}

internal static class TicketTypes
{
    public const string Bug = "bug";

    /// <summary>Each type label, and the type of a branch it gives; a task leaves it to <c>--type</c>.</summary>
    public static readonly IReadOnlyDictionary<string, string?> Branches = new Dictionary<string, string?>(StringComparer.Ordinal)
    {
        ["story"] = "feat",
        [Bug] = "fix",
        ["task"] = null,
    };
}

internal static class Views
{
    public const string Current = "En ce moment";
}
