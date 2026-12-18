using Haversack.Tools.Pm;
using Shouldly;
using Xunit;
using static Haversack.Tools.Tests.Pm.Tickets;

namespace Haversack.Tools.Tests.Pm;

/// <summary><c>check</c>, <c>next</c> and <c>status</c>: what each says, word for word, and its exit code.</summary>
public sealed class ReadingCommandTests : IDisposable
{
    private const string _acceptance = "### US-01-01 — A\n@US-01-01 @R-LOC-01\n";
    private const string _rules = "| R-LOC-01 | A |\n";

    private readonly Workspace _pm = new();

    public void Dispose() => _pm.Dispose();

    [Fact]
    public void Check_OnACoherentBoard_ReportsNothing_AndExitsZero()
    {
        WriteFeature("a", _acceptance, _rules);
        _pm.Shell.Holding(Make(1) with { Body = Body + "US-01-01" });

        _pm.Run("check").ShouldBe(new Answer(Exit.Done, "1 tickets: nothing to report.\n", ""));
    }

    [Fact]
    public void Check_ListsEachProblem_AndExitsOne()
    {
        WriteFeature("a", _acceptance, _rules);
        _pm.Shell.Holding(Make(1) with { Priority = null });

        _pm.Run("check").ShouldBe(new Answer(
            Exit.Problems,
            "- US-01-01 is in no ticket\n- R-LOC-01 is in no ticket\n- T1 — Faire (#9) has no priority\n",
            ""));
    }

    [Fact]
    public void Check_ReadsThePagesOfEveryFeature_InTheOrdinalOrderOfTheirPaths()
    {
        WriteFeature("a-b", "### US-02-01 — B\n", _rules);
        WriteFeature("a", _acceptance, "");
        _pm.Shell.Holding(Make(1) with { Body = Body + "R-LOC-01" });

        _pm.Run("check").Out.ShouldBe("- US-02-01 is in no ticket\n- US-01-01 is in no ticket\n");
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void Check_WithoutPagesOfAcceptanceOrOfRules_IsRefused(bool acceptance, bool rules)
    {
        WriteFeature("a", acceptance ? _acceptance : null, rules ? _rules : null);

        _pm.Run("check").ShouldBe(new Answer(Exit.Refused, "", "pm: docs/features/ holds no acceptance page or no page of rules.\n"));
        _pm.Shell.Calls.ShouldBeEmpty();
    }

    [Fact]
    public void Next_GivesEachSectionThatHoldsATicket_InItsOrder()
    {
        _pm.Shell.Holding(
            InProgress(1),
            Ready(2) with { Rank = 9 },
            Ready(3) with { Rank = 4, Priority = null },
            Make(4) with { Priority = "Could" },
            Make(5),
            Make(6) with { Blockers = [9] },
            Make(7).WithoutCode() with { Epic = 2, EpicTitle = "Epic 2 — B" },
            Make(8) with { Epic = 2, EpicTitle = "Epic 2 — B" },
            Make(9).WithoutCode() with { Epic = 2, EpicTitle = "Epic 2 — B", Blockers = [9] },
            Make(10).WithoutCode());

        _pm.Run("next").ShouldBe(new Answer(Exit.Done, """
            Started, to finish first:
            - T1 — Faire (#9) [Must, M] https://github.com/o/r/issues/9
            Ready, in the order of the board:
            - T3 — Faire (#11) [no priority, S] https://github.com/o/r/issues/11
            - T2 — Faire (#10) [Must, S] https://github.com/o/r/issues/10
            Not blocked in epic 1, to refine:
            - T5 — Faire (#13) [Must, no size] https://github.com/o/r/issues/13
            - T10 — Faire (#18) [Must, no size] https://github.com/o/r/issues/18
            - T4 — Faire (#12) [Could, no size] https://github.com/o/r/issues/12
            Without code, not blocked:
            - T7 — Faire (#15) [Must, no size] https://github.com/o/r/issues/15

            """, ""));
    }

    [Fact]
    public void Next_LeavesOutAnEmptySection()
    {
        _pm.Shell.Holding(Make(1));

        _pm.Run("next").Out.ShouldBe("Not blocked in epic 1, to refine:\n- T1 — Faire (#9) [Must, no size] https://github.com/o/r/issues/9\n");
    }

    [Fact]
    public void Status_SaysWhatIsDone_Started_Blocked_ThenEachEpic_AndTheMedianCycleTime()
    {
        _pm.Shell.Holding(
            Make(1).ClosedOn("2027-01-10T00:00:00Z", "2027-01-12T00:00:00Z"),
            Make(2).ClosedOn("2027-01-01T00:00:00Z", "2027-01-03T12:00:00Z"),
            Make(3).ClosedOn("2027-01-14T00:00:00Z", "2027-01-15T00:00:00Z") with { Dropped = true },
            InProgress(4) with { Started = On("2027-01-17T13:00:00Z") },
            Make(5) with { Blockers = [12], Epic = 2, EpicTitle = "Epic 2 — b" },
            Make(6) with { Blockers = [12, 99] },
            Make(7) with { Epic = 2, EpicTitle = "Epic 10 — Z" });

        _pm.Run("status", "--days", "10").ShouldBe(new Answer(Exit.Done, """
            Done in the last 10 days:
            - T1 — Faire (#9)
            Started:
            - T4 — Faire (#12): In progress, 2 days
            Blocked in epic 1:
            - T6 — Faire (#14): by T4 (#12), #99
            Epics, done on total:
            - Epic 1 — A: 2 / 4
            - Epic 10 — Z: 0 / 1
            - Epic 2 — b: 0 / 1
            Cycle time: median 2.2 days over 2 tickets

            """, ""));
    }

    [Fact]
    public void Status_LooksBackSevenDays_AndSaysWhenNoCycleIsMeasured()
    {
        _pm.Shell.Holding(Make(1) with { Open = false, Status = "Done", Closed = On("2027-01-14T00:00:00Z") }, Make(2) with { Open = false, Status = "Done", Closed = On("2027-01-12T00:00:00Z") });

        _pm.Run("status").Out.ShouldBe("""
            Done in the last 7 days:
            - T1 — Faire (#9)
            Started:
            Blocked in epic none:
            Epics, done on total:
            - Epic 1 — A: 2 / 2
            Cycle time: not measured yet, no ticket went from In progress to closed

            """);
    }

    private void WriteFeature(string folder, string? acceptance, string? rules)
    {
        if (acceptance is not null)
        {
            _pm.Write($"docs/features/{folder}/acceptation.md", acceptance);
        }

        if (rules is not null)
        {
            _pm.Write($"docs/features/{folder}/regles.md", rules);
        }
    }
}
