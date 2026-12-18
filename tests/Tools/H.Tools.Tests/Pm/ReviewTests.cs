using Haversack.Tools.Pm;
using Shouldly;
using Xunit;

namespace Haversack.Tools.Tests.Pm;

/// <summary>A review counts once its report is named after a commit of the branch, except for a small fix, which has none.</summary>
public sealed class ReviewTests
{
    private static readonly string[] _commits = ["4ff7f95a0c1d2e3f4a5b6c7d8e9f0a1b2c3d4e5f", "8e224ca00112233445566778899aabbccddeeff0"];

    [Theory]
    [InlineData(nameof(Route.Risky))]
    [InlineData(nameof(Route.Simple))]
    [InlineData(null)]
    public void ASimpleOrRiskyTicketWithoutAReport_StopsThePullRequest(string? route) =>
        Review.Problems(route is null ? null : Enum.Parse<Route>(route), [], _commits).ShouldHaveSingleItem().ShouldStartWith("no report of a review is named after a commit of this branch");

    [Theory]
    [InlineData("4ff7f95")]
    [InlineData("relecture-8e224ca")]
    [InlineData("relecture-8e224ca-corrections")]
    public void AReportNamedAfterACommitOfTheBranch_Passes(string report) =>
        Review.Problems(Route.Risky, ["notes", report], _commits).ShouldBeEmpty();

    [Theory]
    [InlineData("notes")]
    [InlineData("0123abc")]
    [InlineData("4ff")]
    [InlineData("relecture-4ff7f9")]
    [InlineData("")]
    public void AReportNamedAfterNothingOfTheBranch_DoesNotCount(string report) =>
        Review.Problems(Route.Risky, [report], _commits).ShouldHaveSingleItem();

    [Fact]
    public void ASmallFix_IsNotAskedForAReport() => Review.Problems(Route.SmallFix, [], _commits).ShouldBeEmpty();

    [Fact]
    public void TheCommitsRead_AreTheOnesOfTheBranchThatAReportNames() =>
        Review.Read(["relecture-8e224ca", "second-regard"], _commits).ShouldBe([_commits[1]]);
}
