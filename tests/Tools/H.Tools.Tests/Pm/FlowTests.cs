using Haversack.Tools.Pm;
using Shouldly;
using Xunit;
using static Haversack.Tools.Tests.Pm.Tickets;

namespace Haversack.Tools.Tests.Pm;

/// <summary>The current epic, what to refine next, and the cycle time.</summary>
public sealed class FlowTests
{
    [Fact]
    public void TheCurrentEpic_IsTheFirstStillOpen() =>
        Flow.CurrentEpic([Make(1) with { Open = false }, Make(2) with { Epic = 3 }, Make(3) with { Epic = 2 }]).ShouldBe(2);

    [Fact]
    public void Candidates_AreUnblocked_AndOrderedByPriorityThenNumber() =>
        Flow.Candidates([Make(1) with { Blockers = [9] }, Make(2) with { Priority = Priorities.Could }, Make(4), Make(3)])
            .Select(x => x.T).ShouldBe([3, 4, 2]);

    [Fact]
    public void ACandidateWithoutPriority_OrWithOneTheBoardAdded_ComesLast() =>
        Flow.Candidates([Make(1) with { Priority = "Won't" }, Make(2) with { Priority = null }, Make(3) with { Priority = Priorities.Could }])
            .Select(x => x.T).ShouldBe([3, 1, 2]);

    [Fact]
    public void TheCycleTime_LeavesOutWhatNeverStarted_OrWasDropped()
    {
        const string started = "2027-01-04T08:00:00Z";
        const string closed = "2027-01-06T20:00:00Z";

        Flow.CycleDays([
            Make(1).ClosedOn(started, closed),
            Make(2).ClosedOn(started, closed) with { Started = null },
            Make(3).ClosedOn(started, closed) with { Dropped = true },
        ]).ShouldBe(new Dictionary<int, double> { [1] = 2.5 });
    }

    [Theory]
    [InlineData(new[] { 3.0 }, 3.0)]
    [InlineData(new[] { 10.0, 1.0, 2.0 }, 2.0)]
    [InlineData(new[] { 2.5, 10.0, 1.0, 2.0 }, 2.25)]
    public void TheMedian_IsTheMiddleValue_OrTheMeanOfTheTwoInTheMiddle(double[] values, double median) =>
        Flow.Median(values).ShouldBe(median);

    [Theory]
    [InlineData(2, "2")]
    [InlineData(null, "none")]
    public void AnEpic_IsNamedByItsNumber(int? epic, string name) => Flow.EpicName(epic).ShouldBe(name);
}
