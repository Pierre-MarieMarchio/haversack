using Haversack.Tools.Pm;
using Shouldly;
using Xunit;

namespace Haversack.Tools.Tests.Pm;

/// <summary>
/// A review counts once its report is named <c>relecture-&lt;sha&gt;</c> after a commit of the branch, and each finding of
/// the latest report has its row in the brief, except for a small fix, which has neither.
/// </summary>
public sealed class ReviewTests
{
    private const string _nothingFound = "## 3. Constats\n\nAucun constat.\n";

    // Newest first, as git rev-list gives them.
    private static readonly string[] _commits = ["4ff7f95a0c1d2e3f4a5b6c7d8e9f0a1b2c3d4e5f", "8e224ca00112233445566778899aabbccddeeff0"];

    [Theory]
    [InlineData(nameof(Route.Risky))]
    [InlineData(nameof(Route.Simple))]
    [InlineData(null)]
    public void ASimpleOrRiskyTicketWithoutAReport_StopsThePullRequest(string? route) =>
        Review.Problems(route is null ? null : Enum.Parse<Route>(route), [], _commits, [])
            .ShouldHaveSingleItem().ShouldStartWith("no report of a review is named relecture-<short sha>.md after a commit of this branch");

    [Theory]
    [InlineData("relecture-4ff7f95")]
    [InlineData("relecture-8e224ca")]
    [InlineData("relecture-8e224ca00112233445566778899aabbccddeeff0")]
    public void AReportNamedAfterACommitOfTheBranch_Passes(string report) =>
        Review.Problems(Route.Risky, [new("notes", ""), new(report, _nothingFound)], _commits, []).ShouldBeEmpty();

    [Theory]
    [InlineData("notes")]
    [InlineData("4ff7f95")]
    [InlineData("second-regard-4ff7f95")]
    [InlineData("relecture-4ff7f95-corrections")]
    [InlineData("relecture-0123abc")]
    [InlineData("relecture-4ff")]
    [InlineData("")]
    public void AReportNamedOtherwise_DoesNotCount(string report) =>
        Review.Problems(Route.Risky, [new(report, _nothingFound)], _commits, []).ShouldHaveSingleItem().ShouldStartWith("no report of a review");

    [Fact]
    public void ASmallFix_IsNotAskedForAReport() => Review.Problems(Route.SmallFix, [], _commits, []).ShouldBeEmpty();

    [Fact]
    public void TheCommitsRead_AreTheOnesOfTheBranchThatAReportNames() =>
        Review.Read(["relecture-8e224ca", "second-regard-4ff7f95"], _commits).ShouldBe([_commits[1]]);

    [Fact]
    public void AFindingOfTheReport_WithoutItsRowInTheBrief_StopsThePullRequest()
    {
        const string text = "## 3. Constats\n\n1. `A.cs:3`, wrong.\n   2. a nested item is no finding\n2. `B.cs:9`, harder.\n\n## 4. Not checked\n\n3. not a finding\n";

        Review.Problems(Route.Risky, [new("relecture-4ff7f95", text)], _commits, [("R1", "relecture-4ff7f95"), ("2", "relecture-4ff7f95")])
            .ShouldBe(["the finding 2 of relecture-4ff7f95.md has no row in « Constats »: add R2, from relecture-4ff7f95, with its state"]);
    }

    [Fact]
    public void ARowFromAnotherReport_AnswersNothing() =>
        Review.Problems(Route.Risky, [new("relecture-4ff7f95", "## Constats\n\n1. x\n")], _commits, [("R1", "relecture-8e224ca")])
            .ShouldHaveSingleItem().ShouldStartWith("the finding 1 of relecture-4ff7f95.md");

    [Fact]
    public void OnlyTheLatestReport_IsAnswered() =>
        Review.Problems(Route.Risky, [new("relecture-8e224ca", "## Constats\n\n1. x\n"), new("relecture-4ff7f95", _nothingFound)], _commits, [])
            .ShouldBeEmpty();

    [Fact]
    public void AReportOfCorrections_GoesOnWithTheNumbersOfTheReportBefore() =>
        Review.Problems(
                Route.Risky,
                [new("relecture-8e224ca", "## 3. Constats\n\n1. a\n2. b\n"), new("relecture-4ff7f95", "## 3. Constats\n\n3. c\n\n## 5. More\n\n1. not a finding\n")],
                _commits,
                [("R1", "relecture-8e224ca"), ("R2", "relecture-8e224ca"), ("R3", "relecture-4ff7f95")])
            .ShouldBeEmpty();

    [Fact]
    public void AReportOfCorrectionsThatNumbersAgainFromOne_StopsThePullRequest() =>
        Review.Problems(
                Route.Risky,
                [new("relecture-8e224ca", "## 3. Constats\n\n1. a\n2. b\n"), new("relecture-4ff7f95", "## 3. Constats\n\n1. c\n")],
                _commits,
                [("R1", "relecture-8e224ca"), ("R2", "relecture-8e224ca"), ("R1", "relecture-4ff7f95")])
            .ShouldBe([
                "2 rows of « Constats » are numbered R1: number each finding once",
                "the report relecture-4ff7f95.md numbers a finding 1, which relecture-8e224ca.md already numbers: a report of corrections goes on from 3",
            ]);

    [Fact]
    public void TwoRowsOfTheBriefWithOneNumber_StopThePullRequest() =>
        Review.Problems(Route.Risky, [new("relecture-4ff7f95", _nothingFound)], _commits, [("3", ""), ("R1", "a"), ("3", "")])
            .ShouldBe(["2 rows of « Constats » are numbered 3: number each finding once"]);

    [Fact]
    public void AReportWithoutItsFindingsSection_StopsThePullRequest() =>
        Review.Problems(Route.Risky, [new("relecture-4ff7f95", "1. x\n")], _commits, [])
            .ShouldBe(["the report relecture-4ff7f95.md has no section « Constats »: the skill review-ticket gives its form"]);
}
