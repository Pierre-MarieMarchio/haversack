using Haversack.Tools.Pm;
using Shouldly;
using Xunit;
using static Haversack.Tools.Tests.Pm.Tickets;

namespace Haversack.Tools.Tests.Pm;

/// <summary>The rules of the board that <c>check</c>, <c>next</c>, <c>status</c>, <c>start</c> and <c>set</c> apply.</summary>
public sealed class RulesTests
{
    private static readonly string[] _acceptance =
        ["### US-01-01 — A\n@US-01-01 @R-LOC-01\n### US-01-02 — B\n@US-01-02 @R-LOC-02\n### US-01-03 — C\n"];

    private static readonly string[] _rules = ["| R-LOC-01 | A |\n| R-LOC-02 | B |\n| R-LOC-03 | C |\n"];

    private static readonly Dictionary<string, Ticket[]> _incoherences = new()
    {
        ["T1 is given to 2 tickets"] = [Make(1), Make(1) with { Number = 99 }],
        ["has no number"] = [Make(1) with { T = null, Title = "Faire" }],
        ["has 2 types"] = [Make(1) with { Labels = ["story", "bug"] }],
        ["is not on the board"] = [Make(1) with { Card = null, Status = null }],
        ["has no epic"] = [Make(1) with { Epic = null }],
        ["has no priority"] = [Make(1) with { Priority = null }],
        ["is in no column"] = [Make(1) with { Status = null }],
        ["is in Done but open"] = [Make(1) with { Status = "Done" }],
        ["is closed but in Backlog"] = [Make(1) with { Open = false }],
        ["assigned to nobody"] = [Make(1) with { Status = "In review" }],
        ["more than one ticket with code is started"] = [InProgress(1), InProgress(2)],
        ["more than one ticket without code is started"] = [InProgress(1).WithoutCode(), InProgress(2).WithoutCode()],
        ["Ready holds 4 tickets"] = [Ready(1), Ready(2), Ready(3), Ready(4)],
        ["cites #9 as T7"] = [Make(1) with { Body = "#9 (T7)" }],
    };

    private static readonly Dictionary<string, Ticket> _notReady = new()
    {
        ["has no size"] = Make(1),
        ["is an L"] = Make(1) with { Size = "L" },
        ["is blocked by T2 (#10)"] = Make(1) with { Blockers = [10] },
        ["has 1 acceptance criteria"] = Make(1) with { Body = "## But\n- [ ] one" },
        ["has no « But »"] = Make(1) with { Body = "- [ ] a\n- [ ] b" },
    };

    public static TheoryData<string> Incoherences => [.. _incoherences.Keys];

    public static TheoryData<string> NotReady => [.. _notReady.Keys];

    [Fact]
    public void ARange_AndTheRulesOfACitedStory_Count() =>
        Rules.Uncovered(["US-01-01 à US-01-03", "R-LOC-03"], _acceptance, _rules).ShouldBeEmpty();

    [Fact]
    public void AForgottenStory_AndRule_AreNamed() =>
        Rules.Uncovered(["US-01-01, US-01-03"], _acceptance, _rules).ShouldBe(["US-01-02", "R-LOC-02", "R-LOC-03"]);

    [Fact]
    public void ADroppedTicket_CarriesNothing()
    {
        Ticket[] tickets = [Make(1) with { Body = Body + "US-01-01 à US-01-03, R-LOC-03" }];

        Rules.Check(tickets, _acceptance, _rules).ShouldBeEmpty();
        Rules.Check([tickets[0] with { Open = false, Status = "Done", Dropped = true }], _acceptance, _rules)
            .ShouldBe(["US-01-01 is in no ticket", "US-01-02 is in no ticket", "US-01-03 is in no ticket", "R-LOC-01 is in no ticket", "R-LOC-02 is in no ticket", "R-LOC-03 is in no ticket"]);
    }

    [Fact]
    public void ACoherentBoard_HasNoProblem() =>
        Rules.BoardProblems([Make(1) with { Open = false, Status = "Done" }, InProgress(2), Ready(3), Make(4) with { Blockers = [10] }])
            .ShouldBeEmpty();

    [Theory]
    [MemberData(nameof(Incoherences))]
    public void EachIncoherence_IsNamed(string expected) =>
        string.Join('\n', Rules.BoardProblems(_incoherences[expected])).ShouldContain(expected);

    [Theory]
    [MemberData(nameof(NotReady))]
    public void WhatKeepsATicket_OutOfReady(string expected) =>
        string.Join('\n', Rules.ReadyProblems(_notReady[expected], [Make(2)])).ShouldContain(expected);

    [Fact]
    public void OnlyAReadyTicket_Starts_AndAlone()
    {
        var one = Ready(1) with { Size = "M" };

        Rules.StartProblems(one, [one]).ShouldBeEmpty();
        Rules.StartProblems(Make(1) with { Size = "M" }, [])[0].ShouldContain("not in Ready");
        Rules.StartProblems(one, [one, Make(2) with { Status = "In review" }])[0].ShouldContain("waits for T2");
    }

    [Fact]
    public void ATicketWithoutCode_DoesNotHoldBackTheCode()
    {
        var one = Ready(1) with { Size = "M" };
        var other = InProgress(2).WithoutCode();

        Rules.StartProblems(one, [one, other]).ShouldBeEmpty();
        Rules.BoardProblems([one with { Status = "In progress", Assigned = true }, other]).ShouldBeEmpty();
    }

    [Fact]
    public void TheCurrentEpic_IsTheFirstStillOpen() =>
        Rules.CurrentEpic([Make(1) with { Open = false }, Make(2) with { Epic = 3 }, Make(3) with { Epic = 2 }]).ShouldBe(2);

    [Fact]
    public void Candidates_AreUnblocked_AndOrderedByPriorityThenNumber() =>
        Rules.Candidates([Make(1) with { Blockers = [9] }, Make(2) with { Priority = "Could" }, Make(4), Make(3)])
            .Select(x => x.T).ShouldBe([3, 4, 2]);

    [Fact]
    public void TheCycleTime_LeavesOutWhatNeverStarted_OrWasDropped()
    {
        const string started = "2027-01-04T08:00:00Z";
        const string closed = "2027-01-06T20:00:00Z";

        Rules.CycleDays([
            Make(1).ClosedOn(started, closed),
            Make(2).ClosedOn(started, closed) with { Started = null },
            Make(3).ClosedOn(started, closed) with { Dropped = true },
        ]).ShouldBe(new Dictionary<int, double> { [1] = 2.5 });
    }

    [Theory]
    [InlineData("T12", 12)]
    [InlineData("t12", 12)]
    [InlineData("12", 12)]
    public void ATicket_IsFoundByItsNumber(string reference, int t) =>
        Rules.Find([Make(3), Make(12)], reference).T.ShouldBe(t);

    [Theory]
    [InlineData("T12x", "T12x is no ticket number: write T12.")]
    [InlineData("#12", "#12 is no ticket number: write T12.")]
    [InlineData("T13", "T13 does not exist.")]
    public void AWrongReference_IsRefused(string reference, string refusal) =>
        Should.Throw<RefusalException>(() => Rules.Find([Make(12)], reference)).Message.ShouldBe(refusal);
}
