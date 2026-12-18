using Haversack.Tools.Pm;
using Shouldly;
using Xunit;
using static Haversack.Tools.Tests.Pm.Tickets;

namespace Haversack.Tools.Tests.Pm;

/// <summary>What <c>check</c> reports of a board that breaks the rules of CONTRIBUTING.md.</summary>
public sealed class BoardRulesTests
{
    private static readonly Dictionary<string, Ticket[]> _incoherences = new()
    {
        ["T1 is given to 2 tickets"] = [Make(1), Make(1) with { Number = 99 }],
        ["has no number"] = [Make(1) with { T = null, Title = "Faire" }],
        ["has 2 types"] = [Make(1) with { Labels = ["story", "bug"] }],
        ["is not on the board"] = [Make(1) with { Card = null, Status = null }],
        ["has no epic"] = [Make(1) with { Epic = null }],
        ["has no priority"] = [Make(1) with { Priority = null }],
        ["has the priority Won't, not one of Must, Should, Could"] = [Make(1) with { Priority = "Won't" }],
        ["is in no column"] = [Make(1) with { Status = null }],
        ["is in Done but open"] = [Make(1) with { Status = Column.Done }],
        ["is closed but in Backlog"] = [Make(1) with { Open = false }],
        ["assigned to nobody"] = [Make(1) with { Status = Column.InReview }],
        ["4 tickets with code are started, over the limit of 3"] = [InProgress(1), InProgress(2), InProgress(3), InProgress(4)],
        ["2 tickets without code are started, over the limit of 1"] = [InProgress(1).WithoutCode(), InProgress(2).WithoutCode()],
        ["Ready holds 4 tickets"] = [Ready(1), Ready(2), Ready(3), Ready(4)],
        ["cites #9 as T7"] = [Make(1) with { Body = "#9 (T7)" }],
    };

    public static TheoryData<string> Incoherences => [.. _incoherences.Keys];

    [Fact]
    public void ACoherentBoard_HasNoProblem() =>
        BoardRules.Problems([Make(1) with { Open = false, Status = Column.Done }, InProgress(2), Ready(3), Make(4) with { Blockers = [10] }])
            .ShouldBeEmpty();

    [Theory]
    [MemberData(nameof(Incoherences))]
    public void EachIncoherence_IsNamed(string expected) =>
        string.Join('\n', BoardRules.Problems(_incoherences[expected])).ShouldContain(expected);

    [Fact]
    public void ThreeTicketsWithCode_AndOneWithout_MayBeStarted() =>
        BoardRules.Problems([InProgress(1), InProgress(2), InProgress(3) with { Status = Column.InReview }, InProgress(4).WithoutCode()])
            .ShouldBeEmpty();

    [Fact]
    public void ATicketWithoutCode_DoesNotHoldBackTheCode() =>
        BoardRules.Problems([InProgress(1), InProgress(2).WithoutCode()]).ShouldBeEmpty();
}
