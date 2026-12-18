using System.Globalization;
using Haversack.Tools.Pm;
using Shouldly;

namespace Haversack.Tools.Tests.Pm;

/// <summary>Tickets that break no rule of the board until a test changes them.</summary>
internal static class Tickets
{
    public const string Body = "## But\n\nX\n\n- [ ] one\n- [ ] two\n";

    /// <summary>T<paramref name="t"/>, issue number <paramref name="t"/> + 8, a story in the Backlog of epic 1.</summary>
    public static Ticket Make(int t) => new(
        Id: $"I_{t}",
        Number: t + 8,
        Title: $"T{t} — Faire",
        Body: Body,
        Url: $"https://github.com/o/r/issues/{t + 8}",
        T: t,
        Open: true,
        Dropped: false,
        Closed: null,
        Labels: ["story"],
        Epic: 1,
        EpicTitle: "Epic 1 — A",
        Assigned: false,
        Blockers: [],
        Started: null,
        Card: $"card-{t}",
        Rank: t,
        Status: "Backlog",
        Priority: "Must",
        Size: null);

    public static Ticket Ready(int t) => Make(t) with { Status = "Ready", Size = "S" };

    public static Ticket InProgress(int t) => Make(t) with { Status = "In progress", Assigned = true, Size = "M" };

    public static Ticket WithoutCode(this Ticket one) => one with { Labels = ["task", Ticket.WithoutCode] };

    public static Ticket ClosedOn(this Ticket one, string started, string closed) =>
        one with { Open = false, Status = "Done", Started = On(started), Closed = On(closed) };

    public static DateTimeOffset On(string when) => DateTimeOffset.Parse(when, CultureInfo.InvariantCulture);

    /// <summary>Compares the lists of two tickets by their elements, which record equality does not.</summary>
    public static void ShouldMatch(this Ticket actual, Ticket expected)
    {
        actual.Labels.ShouldBe(expected.Labels);
        actual.Blockers.ShouldBe(expected.Blockers);
        (actual with { Labels = expected.Labels, Blockers = expected.Blockers }).ShouldBe(expected);
    }
}
