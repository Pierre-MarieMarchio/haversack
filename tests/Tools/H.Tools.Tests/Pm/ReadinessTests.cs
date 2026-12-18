using Haversack.Tools.Pm;
using Shouldly;
using Xunit;
using static Haversack.Tools.Tests.Pm.Tickets;

namespace Haversack.Tools.Tests.Pm;

/// <summary>What keeps a ticket out of Ready, and from starting.</summary>
public sealed class ReadinessTests
{
    private static readonly Dictionary<string, Ticket> _notReady = new()
    {
        ["has no size"] = Make(1),
        ["is an L"] = Make(1) with { Size = Sizes.Large },
        ["is blocked by T2 (#10)"] = Make(1) with { Blockers = [10] },
        ["has 1 acceptance criteria"] = Make(1) with { Body = "## But\n- [ ] one" },
        ["has no « But »"] = Make(1) with { Body = "- [ ] a\n- [ ] b" },
    };

    public static TheoryData<string> NotReady => [.. _notReady.Keys];

    [Theory]
    [MemberData(nameof(NotReady))]
    public void WhatKeepsATicket_OutOfReady(string expected) =>
        string.Join('\n', Readiness.ReadyProblems(_notReady[expected], [Make(2)])).ShouldContain(expected);

    [Fact]
    public void ABug_NeedsNoBut()
    {
        var bug = Ready(1) with { Labels = ["bug"], Body = "- [ ] a\n- [ ] b" };

        Readiness.ReadyProblems(bug, [bug]).ShouldBeEmpty();
        Readiness.ReadyProblems(bug with { Labels = ["story"] }, [bug]).ShouldBe(["has no « But »"]);
    }

    [Fact]
    public void OnlyAReadyTicket_Starts_AndAlone()
    {
        var one = Ready(1) with { Size = Sizes.Medium };

        Readiness.StartProblems(one, [one]).ShouldBeEmpty();
        Readiness.StartProblems(Make(1) with { Size = Sizes.Medium }, [])[0].ShouldContain("not in Ready");
        Readiness.StartProblems(one, [one, Make(2) with { Status = Column.InReview }])[0].ShouldContain("waits for T2");
    }

    [Fact]
    public void ATicketWithoutCode_DoesNotHoldBackTheCode()
    {
        var one = Ready(1) with { Size = Sizes.Medium };

        Readiness.StartProblems(one, [one, InProgress(2).WithoutCode()]).ShouldBeEmpty();
    }

    [Fact]
    public void ARefusal_NamesTheTicket_ThenEachProblemOnItsLine() =>
        Readiness.Refusal(Make(1), "cannot start", ["has no size", "is an L"]).Message
            .ShouldBe("T1 — Faire (#9) cannot start:\n- it has no size\n- it is an L");
}
