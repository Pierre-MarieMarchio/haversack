using Haversack.Tools.Pm;
using Shouldly;
using Xunit;
using static Haversack.Tools.Tests.Pm.Tickets;

namespace Haversack.Tools.Tests.Pm;

/// <summary>Which stories and rules of <c>docs/features/</c> no ticket carries.</summary>
public sealed class CoverageTests
{
    private static readonly string[] _acceptance =
        ["### US-01-01 — A\n@US-01-01 @R-LOC-01\n### US-01-02 — B\n@US-01-02 @R-LOC-02\n### US-01-03 — C\n"];

    private static readonly string[] _rules = ["| R-LOC-01 | A |\n| R-LOC-02 | B |\n| R-LOC-03 | C |\n"];

    [Fact]
    public void ARange_AndTheRulesOfACitedStory_Count() =>
        Coverage.Uncovered(["US-01-01 à US-01-03", "R-LOC-03"], _acceptance, _rules).ShouldBeEmpty();

    [Fact]
    public void AForgottenStory_AndRule_AreNamed() =>
        Coverage.Uncovered(["US-01-01, US-01-03"], _acceptance, _rules).ShouldBe(["US-01-02", "R-LOC-02", "R-LOC-03"]);

    [Fact]
    public void ADroppedTicket_CarriesNothing()
    {
        var one = Make(1) with { Body = Body + "US-01-01 à US-01-03, R-LOC-03" };

        Coverage.Problems([one], _acceptance, _rules).ShouldBeEmpty();
        Coverage.Problems([one with { Open = false, Status = Column.Done, Dropped = true }], _acceptance, _rules)
            .ShouldBe(["US-01-01 is in no ticket", "US-01-02 is in no ticket", "US-01-03 is in no ticket", "R-LOC-01 is in no ticket", "R-LOC-02 is in no ticket", "R-LOC-03 is in no ticket"]);
    }
}
