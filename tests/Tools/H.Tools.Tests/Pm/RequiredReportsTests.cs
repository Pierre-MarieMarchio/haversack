using Haversack.Tools.Pm;
using Shouldly;
using Xunit;

namespace Haversack.Tools.Tests.Pm;

/// <summary>
/// Each gate waits for the reports its route owes: named as the skill names it, first line and findings in the form it
/// gives, each finding answered by a row of the brief. A small fix owes none.
/// </summary>
public sealed class RequiredReportsTests
{
    internal const string Model = "Modèle, effort : claude-sonnet-5-5 (déclaré : sonnet), high\n\n";

    private const string _nothingFound = Model + "## 3. Constats\n\nAucun constat.\n";

    // Newest first, as git rev-list gives them.
    private static readonly string[] _commits = ["4ff7f95a0c1d2e3f4a5b6c7d8e9f0a1b2c3d4e5f", "8e224ca00112233445566778899aabbccddeeff0"];

    private static IReadOnlyList<string> AtPullRequest(Route? route, IReadOnlyList<Report> reports, IReadOnlyList<(string Number, string Source)> answered) =>
        RequiredReports.Problems(GateCommand.PullRequest, route, reports, _commits, answered);

    private static IReadOnlyList<string> AtCode(Route? route, IReadOnlyList<Report> reports, IReadOnlyList<(string Number, string Source)> answered) =>
        RequiredReports.Problems(GateCommand.Code, route, reports, [], answered);

    [Theory]
    [InlineData(nameof(Route.Risky))]
    [InlineData(nameof(Route.Simple))]
    [InlineData(null)]
    public void ASimpleOrRiskyTicketWithoutReports_StopsThePullRequest(string? route) =>
        AtPullRequest(route is null ? null : Enum.Parse<Route>(route), [], [])
            .ShouldBe(
            [
                "no report is named garanties-<short sha>.md after a commit of this branch: the agent `garanties` writes it, through the skill `check-guarantees`",
                "no report is named relecture-<short sha>.md after a commit of this branch: the agent `reviewer` writes it, through the skill `review-ticket`",
            ]);

    [Theory]
    [InlineData("relecture-4ff7f95")]
    [InlineData("relecture-8e224ca")]
    [InlineData("relecture-8e224ca00112233445566778899aabbccddeeff0")]
    public void AReviewNamedAfterACommitOfTheBranch_Passes(string report) =>
        AtPullRequest(Route.Risky, [new("notes", ""), new(report, _nothingFound), new("garanties-4ff7f95", _nothingFound)], []).ShouldBeEmpty();

    [Theory]
    [InlineData("notes")]
    [InlineData("4ff7f95")]
    [InlineData("second-regard-4ff7f95")]
    [InlineData("relecture-4ff7f95-corrections")]
    [InlineData("relecture-0123abc")]
    [InlineData("relecture-4ff")]
    [InlineData("relecture-4ff7f9")]
    [InlineData("")]
    public void AReviewNamedOtherwise_DoesNotCount(string report) =>
        AtPullRequest(Route.Risky, [new(report, _nothingFound), new("garanties-4ff7f95", _nothingFound)], [])
            .ShouldHaveSingleItem().ShouldStartWith("no report is named relecture-<short sha>.md");

    [Theory]
    [InlineData("garanties-0123abc")]
    [InlineData("garanties-4ff7f95-again")]
    [InlineData("garanties-4ff7f9")]
    [InlineData("relecture-4ff7f95")]
    public void GuaranteesNamedOtherwise_DoNotCount(string report) =>
        AtPullRequest(Route.Risky, [new(report, _nothingFound), new("relecture-4ff7f95", _nothingFound)], [])
            .ShouldHaveSingleItem().ShouldStartWith("no report is named garanties-<short sha>.md");

    [Theory]
    [InlineData(GateCommand.Code)]
    [InlineData(GateCommand.PullRequest)]
    public void ASmallFix_OwesNoReport(string step) => RequiredReports.Problems(step, Route.SmallFix, [], _commits, []).ShouldBeEmpty();

    [Fact]
    public void ASimpleTicket_OwesNoReportAtTheCodeGate() => AtCode(Route.Simple, [], []).ShouldBeEmpty();

    [Fact]
    public void ARiskyTicketWithoutItsReports_StopsTheCode() =>
        AtCode(Route.Risky, [], [])
            .ShouldBe(
            [
                "no report is named second-regard.md: the agent `second-regard` writes it, through the skill `second-look`",
                "no report is named mesures.md: the agent `mesureur` writes it, through the skill `measure-facts`",
            ]);

    [Fact]
    public void ARiskyTicketWithItsReports_PassesTheCode() =>
        AtCode(Route.Risky, [new("second-regard", _nothingFound), new("mesures", Model + "Aucun fait ne change le plan.\n")], []).ShouldBeEmpty();

    [Fact]
    public void ATicketWhoseRouteIsNotChosen_OwesNoSecondLookAtTheCode() => AtCode(null, [], []).ShouldBeEmpty();

    [Fact]
    public void AFindingOfTheSecondLook_WithoutItsRowInTheBrief_StopsTheCode()
    {
        const string text = Model + "## Constats\n\n1. `brief.md`, no test.\n2. `Brief.cs:9`, wrong.\n";
        Report[] reports = [new("second-regard", text), new("mesures", Model)];

        AtCode(Route.Risky, reports, [("S1", "second-regard"), ("R2", "second-regard")])
            .ShouldBe(["the finding 2 of second-regard.md has no row in « Constats »: add S2, from second-regard, with its state"]);
        AtCode(Route.Risky, reports, [("S1", "second-regard"), ("S2", "relecture-4ff7f95")])
            .ShouldHaveSingleItem().ShouldStartWith("the finding 2 of second-regard.md");
    }

    [Fact]
    public void ASecondLookWithoutItsFindingsSection_StopsTheCode() =>
        AtCode(Route.Risky, [new("second-regard", Model + "1. x\n"), new("mesures", Model)], [])
            .ShouldBe(["the report second-regard.md has no section « Constats »: the skill `second-look` gives its form"]);

    [Fact]
    public void AFindingOfTheGuarantees_WithoutItsRowInTheBrief_StopsThePullRequest()
    {
        var guarantees = new Report("garanties-4ff7f95", Model + "## Constats\n\n1. `A.cs:3`, survives.\n2. `B.cs:9`, survives.\n");
        Report[] reports = [guarantees, new("relecture-4ff7f95", _nothingFound)];

        AtPullRequest(Route.Risky, reports, [("G1", "garanties-4ff7f95"), ("R2", "garanties-4ff7f95")])
            .ShouldBe(["the finding 2 of garanties-4ff7f95.md has no row in « Constats »: add G2, from garanties-4ff7f95, with its state"]);
        AtPullRequest(Route.Risky, reports, [("G1", "garanties-4ff7f95"), ("G2", "garanties-4ff7f95")]).ShouldBeEmpty();
    }

    [Fact]
    public void OnlyTheLatestGuarantees_AreAnswered() =>
        AtPullRequest(
                Route.Risky,
                [new("garanties-8e224ca", Model + "## Constats\n\n1. x\n"), new("garanties-4ff7f95", _nothingFound), new("relecture-4ff7f95", _nothingFound)],
                [])
            .ShouldBeEmpty();

    [Theory]
    [InlineData("")]
    [InlineData("Modèle, effort :")]
    [InlineData("Modèle, effort : ")]
    [InlineData("Modèle, effort :  ")]
    [InlineData("Modèle : sonnet\n")]
    [InlineData("\nModèle, effort : claude-sonnet-5-5 (déclaré : sonnet), high")]
    public void AReportWithoutItsModelLine_StopsTheGate(string first)
    {
        var text = first + "\n## Constats\n\nAucun constat.\n";

        AtCode(Route.Risky, [new("second-regard", text), new("mesures", text)], [])
            .ShouldBe(
            [
                "the report second-regard.md does not start with « Modèle, effort : <model id> (déclaré : <model>), <effort> »: the skill `second-look` gives its first line",
                "the report mesures.md does not start with « Modèle, effort : <model id> (déclaré : <model>), <effort> »: the skill `measure-facts` gives its first line",
            ]);
        AtPullRequest(Route.Simple, [new("garanties-4ff7f95", text), new("relecture-4ff7f95", text)], [])
            .ShouldBe(
            [
                "the report garanties-4ff7f95.md does not start with « Modèle, effort : <model id> (déclaré : <model>), <effort> »: the skill `check-guarantees` gives its first line",
                "the report relecture-4ff7f95.md does not start with « Modèle, effort : <model id> (déclaré : <model>), <effort> »: the skill `review-ticket` gives its first line",
            ]);
    }

    [Fact]
    public void OnlyTheLatestReview_NeedsItsModelLine() =>
        AtPullRequest(
                Route.Risky,
                [new("relecture-8e224ca", "## Constats\n\n1. x\n"), new("relecture-4ff7f95", _nothingFound), new("garanties-4ff7f95", _nothingFound)],
                [])
            .ShouldBeEmpty();

    [Fact]
    public void TheCommitsRead_AreTheOnesOfTheBranchThatAReportNames() =>
        RequiredReports.Read(Requirement.Review, ["relecture-8e224ca", "garanties-4ff7f95"], _commits).ShouldBe([_commits[1]]);

    [Fact]
    public void AFindingOfTheReview_WithoutItsRowInTheBrief_StopsThePullRequest()
    {
        const string text = Model + "## 3. Constats\n\n1. `A.cs:3`, wrong.\n   2. a nested item is no finding\n2. `B.cs:9`, harder.\n\n## 4. Not checked\n\n3. not a finding\n";

        AtPullRequest(Route.Risky, [new("relecture-4ff7f95", text), new("garanties-4ff7f95", _nothingFound)], [("R1", "relecture-4ff7f95"), ("2", "relecture-4ff7f95")])
            .ShouldBe(["the finding 2 of relecture-4ff7f95.md has no row in « Constats »: add R2, from relecture-4ff7f95, with its state"]);
    }

    [Fact]
    public void ARowFromAnotherReport_AnswersNothing() =>
        AtPullRequest(Route.Risky, [new("relecture-4ff7f95", Model + "## Constats\n\n1. x\n"), new("garanties-4ff7f95", _nothingFound)], [("R1", "relecture-8e224ca")])
            .ShouldHaveSingleItem().ShouldStartWith("the finding 1 of relecture-4ff7f95.md");

    [Fact]
    public void OnlyTheLatestReview_IsAnswered() =>
        AtPullRequest(
                Route.Risky,
                [new("relecture-8e224ca", Model + "## Constats\n\n1. x\n"), new("relecture-4ff7f95", _nothingFound), new("garanties-4ff7f95", _nothingFound)],
                [])
            .ShouldBeEmpty();

    [Fact]
    public void AReportOfCorrections_GoesOnWithTheNumbersOfTheReportBefore() =>
        AtPullRequest(
                Route.Risky,
                [
                    new("relecture-8e224ca", Model + "## 3. Constats\n\n1. a\n2. b\n"),
                    new("relecture-4ff7f95", Model + "## 3. Constats\n\n3. c\n\n## 5. More\n\n1. not a finding\n"),
                    new("garanties-4ff7f95", _nothingFound),
                ],
                [("R1", "relecture-8e224ca"), ("R2", "relecture-8e224ca"), ("R3", "relecture-4ff7f95")])
            .ShouldBeEmpty();

    [Fact]
    public void AReportOfCorrectionsThatNumbersAgainFromOne_StopsThePullRequest() =>
        AtPullRequest(
                Route.Risky,
                [
                    new("relecture-8e224ca", Model + "## 3. Constats\n\n1. a\n2. b\n"),
                    new("relecture-4ff7f95", Model + "## 3. Constats\n\n1. c\n"),
                    new("garanties-4ff7f95", _nothingFound),
                ],
                [("R1", "relecture-8e224ca"), ("R2", "relecture-8e224ca"), ("R1", "relecture-4ff7f95")])
            .ShouldBe([
                "2 rows of « Constats » are numbered R1: number each finding once",
                "the report relecture-4ff7f95.md numbers a finding 1, which relecture-8e224ca.md already numbers: a later pass goes on from 3",
            ]);

    [Fact]
    public void ASecondPassOfGuarantees_GoesOnWithTheNumbersOfThePassBefore() =>
        AtPullRequest(
                Route.Risky,
                [
                    new("garanties-8e224ca", Model + "## Constats\n\n1. a\n2. b\n"),
                    new("garanties-4ff7f95", Model + "## Constats\n\n3. c\n"),
                    new("relecture-4ff7f95", _nothingFound),
                ],
                [("G1", "garanties-8e224ca"), ("G2", "garanties-8e224ca"), ("G3", "garanties-4ff7f95")])
            .ShouldBeEmpty();

    [Fact]
    public void ASecondPassOfGuaranteesThatNumbersAgainFromOne_StopsThePullRequest() =>
        AtPullRequest(
                Route.Risky,
                [
                    new("garanties-8e224ca", Model + "## Constats\n\n1. a\n2. b\n"),
                    new("garanties-4ff7f95", Model + "## Constats\n\n1. c\n"),
                    new("relecture-4ff7f95", _nothingFound),
                ],
                [("G1", "garanties-8e224ca"), ("G2", "garanties-8e224ca"), ("G1", "garanties-4ff7f95")])
            .ShouldBe([
                "2 rows of « Constats » are numbered G1: number each finding once",
                "the report garanties-4ff7f95.md numbers a finding 1, which garanties-8e224ca.md already numbers: a later pass goes on from 3",
            ]);

    [Fact]
    public void AReportOfCorrectionsThatRepeatsTheLastNumberOfTheReportBefore_StopsThePullRequest() =>
        AtPullRequest(
                Route.Risky,
                [
                    new("relecture-8e224ca", Model + "## 3. Constats\n\n1. a\n2. b\n"),
                    new("relecture-4ff7f95", Model + "## 3. Constats\n\n2. c\n"),
                    new("garanties-4ff7f95", _nothingFound),
                ],
                [("R1", "relecture-8e224ca"), ("R2", "relecture-8e224ca"), ("R2", "relecture-4ff7f95")])
            .ShouldBe([
                "2 rows of « Constats » are numbered R2: number each finding once",
                "the report relecture-4ff7f95.md numbers a finding 2, which relecture-8e224ca.md already numbers: a later pass goes on from 3",
            ]);

    [Fact]
    public void AReportOfCorrectionsWhoseSmallestNumberIsTaken_StopsThePullRequest_WhateverItsLargest() =>
        AtPullRequest(
                Route.Risky,
                [
                    new("relecture-8e224ca", Model + "## 3. Constats\n\n1. a\n2. b\n"),
                    new("relecture-4ff7f95", Model + "## 3. Constats\n\n1. c\n5. d\n"),
                    new("garanties-4ff7f95", _nothingFound),
                ],
                [("R1", "relecture-8e224ca"), ("R2", "relecture-8e224ca"), ("R1", "relecture-4ff7f95"), ("R5", "relecture-4ff7f95")])
            .ShouldBe([
                "2 rows of « Constats » are numbered R1: number each finding once",
                "the report relecture-4ff7f95.md numbers a finding 1, which relecture-8e224ca.md already numbers: a later pass goes on from 3",
            ]);

    [Fact]
    public void AReportOfCorrections_GoesOnFromTheHighestNumberOfAllThePassesBefore()
    {
        string[] commits = ["cccccccaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"];
        Report[] reports =
        [
            new("relecture-aaaaaaa", Model + "## 3. Constats\n\n1. a\n2. b\n"),
            new("relecture-bbbbbbb", Model + "## 3. Constats\n\n3. c\n4. d\n"),
            new("relecture-ccccccc", Model + "## 3. Constats\n\n3. e\n"),
            new("garanties-ccccccc", _nothingFound),
        ];

        RequiredReports.Problems(GateCommand.PullRequest, Route.Risky, reports, commits, [("R3", "relecture-bbbbbbb"), ("R3", "relecture-ccccccc")])
            .ShouldBe([
                "2 rows of « Constats » are numbered R3: number each finding once",
                "the report relecture-ccccccc.md numbers a finding 3, which relecture-bbbbbbb.md already numbers: a later pass goes on from 5",
            ]);
    }

    [Fact]
    public void ANestedItem_IsNoFinding_WhateverItsNumber() =>
        AtPullRequest(
                Route.Risky,
                [new("relecture-4ff7f95", Model + "## 3. Constats\n\n1. a\n   7. a nested item\n"), new("garanties-4ff7f95", _nothingFound)],
                [("R1", "relecture-4ff7f95")])
            .ShouldBeEmpty();

    [Fact]
    public void AFindingNumberedTwice_IsNamedOnce() =>
        AtPullRequest(
                Route.Risky,
                [new("relecture-4ff7f95", Model + "## 3. Constats\n\n1. a\n2. b\n1. again\n"), new("garanties-4ff7f95", _nothingFound)],
                [])
            .ShouldBe([
                "the finding 1 of relecture-4ff7f95.md has no row in « Constats »: add R1, from relecture-4ff7f95, with its state",
                "the finding 2 of relecture-4ff7f95.md has no row in « Constats »: add R2, from relecture-4ff7f95, with its state",
            ]);

    [Fact]
    public void AnItemNumberedZero_IsNoFinding() =>
        AtPullRequest(
                Route.Risky,
                [new("relecture-4ff7f95", Model + "## 3. Constats\n\n0. x\n1. a\n"), new("garanties-4ff7f95", _nothingFound)],
                [("R1", "relecture-4ff7f95")])
            .ShouldBeEmpty();

    [Fact]
    public void AReportWithWindowsLineEndings_IsReadLikeAnyOther() =>
        AtPullRequest(
                Route.Risky,
                [new("relecture-4ff7f95", Model.Replace("\n", "\r\n", StringComparison.Ordinal) + "## 3. Constats\r\n\r\n1. a\r\n2. b\r\n"), new("garanties-4ff7f95", _nothingFound)],
                [("R1", "relecture-4ff7f95"), ("R2", "relecture-4ff7f95")])
            .ShouldBeEmpty();

    [Fact]
    public void AReportOfTwelveFindings_IsAnsweredUpToTheLast()
    {
        var findings = string.Concat(Enumerable.Range(1, 12).Select(n => $"{n}. finding {n}\n"));
        (string Number, string Source)[] answered = [.. Enumerable.Range(1, 11).Select(n => ($"R{n}", "relecture-4ff7f95"))];

        AtPullRequest(Route.Risky, [new("relecture-4ff7f95", Model + "## 3. Constats\n\n" + findings), new("garanties-4ff7f95", _nothingFound)], answered)
            .ShouldBe(["the finding 12 of relecture-4ff7f95.md has no row in « Constats »: add R12, from relecture-4ff7f95, with its state"]);
    }

    [Fact]
    public void ALineThatStartsWithADecimalNumber_IsNoFinding() =>
        AtPullRequest(
                Route.Risky,
                [new("relecture-4ff7f95", Model + "## 3. Constats\n\n1. a\n2.5 s of the run\n"), new("garanties-4ff7f95", _nothingFound)],
                [("R1", "relecture-4ff7f95")])
            .ShouldBeEmpty();

    [Theory]
    [InlineData("## Constats \n\n1. a\n")]
    [InlineData("## Constats\t\n\n1. a\n")]
    [InlineData("## 10. Constats\n\n1. a\n")]
    public void AFindingsTitle_IsReadWhateverItsNumberAndTrailingBlanks(string title) =>
        AtPullRequest(Route.Risky, [new("relecture-4ff7f95", Model + title), new("garanties-4ff7f95", _nothingFound)], [])
            .ShouldBe(["the finding 1 of relecture-4ff7f95.md has no row in « Constats »: add R1, from relecture-4ff7f95, with its state"]);

    [Fact]
    public void AThirdLevelFindingsTitle_IsNoFindingsSection() =>
        AtPullRequest(Route.Risky, [new("relecture-4ff7f95", Model + "### Constats\n\n1. a\n"), new("garanties-4ff7f95", _nothingFound)], [])
            .ShouldBe(["the report relecture-4ff7f95.md has no section « Constats »: the skill `review-ticket` gives its form"]);

    [Fact]
    public void TwoRowsOfTheBriefWithOneNumber_StopThePullRequest() =>
        AtPullRequest(Route.Risky, [new("relecture-4ff7f95", _nothingFound), new("garanties-4ff7f95", _nothingFound)], [("3", ""), ("R1", "a"), ("3", "")])
            .ShouldBe(["2 rows of « Constats » are numbered 3: number each finding once"]);

    [Fact]
    public void AReviewWithoutItsFindingsSection_StopsThePullRequest() =>
        AtPullRequest(Route.Risky, [new("relecture-4ff7f95", Model + "1. x\n"), new("garanties-4ff7f95", _nothingFound)], [])
            .ShouldBe(["the report relecture-4ff7f95.md has no section « Constats »: the skill `review-ticket` gives its form"]);
}
