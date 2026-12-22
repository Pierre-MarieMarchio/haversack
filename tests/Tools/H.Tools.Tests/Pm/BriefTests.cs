using Haversack.Tools.Pm;
using Shouldly;
using Xunit;
using static Haversack.Tools.Tests.Pm.Tickets;

namespace Haversack.Tools.Tests.Pm;

/// <summary>The brief of a ticket: the skeleton <c>pm brief</c> writes, and what each gate finds missing in it.</summary>
public sealed class BriefTests
{
    private const string _body =
        "## But\n\nX\n\n- [ ] not a criterion\n\n## Critères d'acceptation\n\nScénarios : US-02-01.\n\n"
        + "- [ ] Un nom seul suffit.\n- [x] Une autre personne reçoit `404` | comme pour rien.\n\n## À faire\n\n- [ ] a task\n";

    private const string _plannedTable = "| Prévu | Dans ce ticket | État |\n|---|---|---|";
    private const string _pagesRead = "Écrit : les pages lues, ou ce qui a été cherché sans rien trouver.";

    private static readonly Ticket _ticket = Make(3) with { Number = 11, Title = "T3 — Créer une campagne", Body = _body };

    private static readonly string _fresh = Skeleton(_ticket);

    [Fact]
    public void TheSkeleton_CarriesEachCriterionOfTheTicket_AndNothingElse()
    {
        _fresh.ShouldContain("|---|---|---|---|\n| Un nom seul suffit. | | | à faire |\n| Une autre personne reçoit `404` / comme pour rien. | | | à faire |\n\n## Constats");
        _fresh.ShouldNotContain("not a criterion");
        _fresh.ShouldNotContain("a task");
    }

    [Fact]
    public void TheSkeleton_NamesTheTicket_TheBranch_AndTheCommit()
    {
        _fresh.ShouldStartWith("# T3 — Créer une campagne : cadrage\n\n- Ticket : #11\n- Branche : feat/T3-create-campaign\n- Commit de départ : abc1234, le 2026-12-17\n");
        _fresh.ShouldEndWith("## Journal\n");
    }

    [Fact]
    public void TheSkeleton_AsksForTheExistingDesign_RightAfterTheGoal() =>
        _fresh.ShouldContain(
            "qu'il est fini.\n\n## Conception existante\n\nÀ écrire : les pages lues, ou ce qui a été cherché sans rien trouver.\n\n"
            + _plannedTable + "\n\n## Faits vérifiés");

    [Fact]
    public void ATicketMadeWithTheIssueForm_KeepsItsCriteria() =>
        Brief.Acceptance(_body.Replace("## ", "### ", StringComparison.Ordinal)).ShouldBe(Brief.Acceptance(_body));

    [Fact]
    public void ATicketWrittenInABrowser_KeepsOneRowPerCriterion() =>
        Skeleton(_ticket with { Body = _body.Replace("\n", "\r\n", StringComparison.Ordinal) }).ShouldBe(_fresh);

    [Theory]
    [InlineData("feat/T3-create-campaign", 3)]
    [InlineData("fix/T12-sign-in", 12)]
    [InlineData("develop", null)]
    [InlineData("feat/create-T3", null)]
    public void ABranch_NamesItsTicket(string branch, int? t) => Brief.TicketOf(branch).ShouldBe(t);

    [Fact]
    public void AFreshSkeleton_StandsBeforeTheCodeGate_ForEachMissingPart()
    {
        var found = string.Join('\n', new Brief(_fresh).FramingProblems());

        found.ShouldContain("« But, dedans, dehors » is still to write");
        found.ShouldContain("« Conception » is still to write");
        found.ShouldContain("the route is not chosen");
        found.ShouldContain("« Un nom seul suffit. » has no proof planned");
        found.ShouldContain("the owner has not approved the framing");
    }

    [Fact]
    public void AWrittenAndApprovedFraming_Passes() => new Brief(Framed()).FramingProblems().ShouldBeEmpty();

    [Theory]
    [InlineData("ouverte")]
    [InlineData("")]
    public void AnOpenQuestion_OrOneWithoutAState_StopsTheCode(string state) =>
        new Brief(Framed().Replace("confirmée : regles.md", state, StringComparison.Ordinal)).FramingProblems()
            .ShouldBe([$"the assumption or question « 1 » is {(state.Length > 0 ? state : "without a state")}: it needs confirmée or décidée or démentie"]);

    [Fact]
    public void AnUnwrittenDesign_StopsTheCode() =>
        new Brief(Framed().Replace("## Conception\n\nÉcrit.", "## Conception\n\nÀ écrire.", StringComparison.Ordinal)).FramingProblems()
            .ShouldBe(["the section « Conception » is still to write"]);

    [Fact]
    public void ADesignThatQuotesThePlaceholder_IsWritten() =>
        new Brief(Framed().Replace("## Conception\n\nÉcrit.", "## Conception\n\nLe refus d'une conception « À écrire » a son test.", StringComparison.Ordinal))
            .FramingProblems().ShouldBeEmpty();

    [Fact]
    public void AFramingTheOwnerHasNotApproved_StopsTheCode() =>
        new Brief(Framed().Replace("Cadrage approuvé le : 2026-12-18", "Cadrage approuvé le : en attente", StringComparison.Ordinal)).FramingProblems()
            .ShouldBe(["the owner has not approved the framing: no date, as 2026-12-18, after « Cadrage approuvé le »"]);

    [Fact]
    public void ARefutedAssumption_WithItsSource_Passes() =>
        new Brief(Framed().Replace("confirmée : regles.md", "démentie : regles.md", StringComparison.Ordinal)).FramingProblems().ShouldBeEmpty();

    [Fact]
    public void ADecidedQuestion_Passes_AndNoRowIsAskedForATableLeftEmpty()
    {
        new Brief(Framed().Replace("confirmée : regles.md", "Décidée le 2026-12-18", StringComparison.Ordinal)).FramingProblems().ShouldBeEmpty();
        new Brief(_fresh
            .Replace(Brief.ToWrite, "Écrit", StringComparison.Ordinal)
            .Replace("à choisir (", "ticket simple (", StringComparison.Ordinal)
            .Replace("en attente", "2026-12-18", StringComparison.Ordinal)
            .Replace("| | | à faire |", "| | test | à faire |", StringComparison.Ordinal)).FramingProblems().ShouldBeEmpty();
    }

    [Fact]
    public void ABriefWithoutAnyCriterion_StopsTheCode() =>
        new Brief(Framed(Skeleton(_ticket with { Body = "## But\n\nX\n" }))).FramingProblems()
            .ShouldBe(["the section « Critères et preuves » holds no criterion: copy those of the ticket"]);

    [Fact]
    public void ARouteThatIsNoneOfTheThree_StopsTheCode() =>
        new Brief(Framed().Replace("ticket risqué : accès", "normal", StringComparison.Ordinal)).FramingProblems()
            .ShouldBe(["the route is not chosen: petit correctif, ticket simple or ticket risqué, with the reason"]);

    [Theory]
    [InlineData("petit correctif : cause connue", nameof(Route.SmallFix))]
    [InlineData("Ticket simple, comme Tags", nameof(Route.Simple))]
    [InlineData("ticket risqué : accès", nameof(Route.Risky))]
    public void TheRoute_IsReadFromItsLine(string line, string route) =>
        new Brief(Framed().Replace("ticket risqué : accès", line, StringComparison.Ordinal)).ChosenRoute.ToString().ShouldBe(route);

    [Theory]
    [InlineData("confirmée", "it lacks the source that confirms it")]
    [InlineData("démentie", "it lacks the source that refutes it")]
    [InlineData("décidée", "it lacks the date the owner decided it")]
    [InlineData("décidée le 18 décembre", "it lacks the date the owner decided it")]
    [InlineData("confirmée ?", "it needs confirmée or décidée or démentie")]
    [InlineData("tranchée", "it needs confirmée or décidée or démentie")]
    public void ASettledAssumption_NamesItsSource_OrItsDate(string state, string lack) =>
        new Brief(Framed().Replace("confirmée : regles.md", state, StringComparison.Ordinal)).FramingProblems()
            .ShouldHaveSingleItem().ShouldEndWith(lack);

    [Fact]
    public void ARemovedSection_IsNamed() =>
        new Brief(Framed().Replace("## Journal", "", StringComparison.Ordinal)).FramingProblems().ShouldContain("the section « Journal » is missing");

    [Fact]
    public void ABriefWithoutTheExistingDesign_StopsTheCode() =>
        new Brief(Framed().Replace("## Conception existante", "", StringComparison.Ordinal)).FramingProblems()
            .ShouldBe(["the section « Conception existante » is missing"]);

    [Fact]
    public void AnExistingDesignStillToWrite_IsRefusedOnce() =>
        new Brief(Framed().Replace(_pagesRead, "À écrire : les pages lues.", StringComparison.Ordinal)).FramingProblems()
            .ShouldBe(["the section « Conception existante » is still to write"]);

    [Theory]
    [InlineData("", "")]
    [InlineData("", "\n| Le membre OWNER | créé avec l'espace | suivi |")]
    [InlineData("### Pages lues", "")]
    [InlineData("   ", "")]
    public void AnExistingDesignWithoutASentence_StopsTheCode(string left, string rows) =>
        new Brief(Framed()
                .Replace(_pagesRead, left, StringComparison.Ordinal)
                .Replace(_plannedTable, _plannedTable + rows, StringComparison.Ordinal))
            .FramingProblems()
            .ShouldBe(["the section « Conception existante » holds no sentence: name the pages read, or what was searched for and not found"]);

    [Fact]
    public void ASentenceThatStartsWithATicketNumber_Passes() =>
        new Brief(Framed().Replace(_pagesRead, "#11 ne cite aucune page", StringComparison.Ordinal)).FramingProblems().ShouldBeEmpty();

    [Fact]
    public void ASentenceWithoutAnyTable_Passes() =>
        new Brief(Framed().Replace(_plannedTable, "", StringComparison.Ordinal)).FramingProblems().ShouldBeEmpty();

    [Theory]
    [InlineData("reporté", "it lacks the number of the ticket it is deferred to")]
    [InlineData("écart", "it lacks the date the owner decided it")]
    [InlineData("reporté à plus tard", "it lacks the number of the ticket it is deferred to")]
    [InlineData("écart, voulu par le propriétaire", "it lacks the date the owner decided it")]
    [InlineData("écart, voir #79", "it lacks the date the owner decided it")]
    [InlineData("", "it needs suivi or reporté or écart")]
    [InlineData("prévu", "it needs suivi or reporté or écart")]
    [InlineData("suivi ?", "it needs suivi or reporté or écart")]
    [InlineData("écarté le 2026-12-18", "it needs suivi or reporté or écart")]
    public void AnUnsettledPlannedElement_StopsTheCode(string state, string lack) =>
        new Brief(WithPlannedElement(Framed(), state)).FramingProblems()
            .ShouldHaveSingleItem().ShouldBe($"the planned element « Le membre OWNER » is {(state.Length > 0 ? state : "without a state")}: {lack}");

    [Theory]
    [InlineData("suivi")]
    [InlineData("suivi, sous ce nom")]
    [InlineData("reporté : #79")]
    [InlineData("écart, décidé le 2026-12-18")]
    public void EachSettledPlannedElement_Passes(string state) =>
        new Brief(WithPlannedElement(Framed(), state)).FramingProblems().ShouldBeEmpty();

    [Fact]
    public void ABriefTypedWithWindowsLineEnds_ReadsTheSame() =>
        new Brief(Framed().Replace("\n", "\r\n", StringComparison.Ordinal)).FramingProblems().ShouldBeEmpty();

    [Fact]
    public void AnUnprovedCriterion_AndAnOpenFinding_StopThePullRequest() =>
        new Brief(Framed()).DeliveryProblems().ShouldBe(
        [
            "the criterion « Un nom seul suffit. » is à faire: it needs prouvé or reporté",
            "the criterion « Une autre personne reçoit `404` / comme pour rien. » is à faire: it needs prouvé or reporté",
            "the finding « 1 » is ouvert: it needs corrigé or écarté or ticket",
        ]);

    [Theory]
    [InlineData("corrigé ?", "it needs corrigé or écarté or ticket")]
    [InlineData("écarté", "it lacks the proof or the reason")]
    [InlineData("ticket", "it lacks the number of the ticket it became")]
    [InlineData("ticket à créer", "it lacks the number of the ticket it became")]
    public void AFindingWithoutWhatTheGuideAsksOfIt_StopsThePullRequest(string state, string lack) =>
        new Brief(Delivered().Replace("| ouvert |", $"| {state} |", StringComparison.Ordinal)).DeliveryProblems()
            .ShouldHaveSingleItem().ShouldEndWith(lack);

    [Fact]
    public void ACriterionDeferredWithoutItsTicket_StopsThePullRequest() =>
        new Brief(Delivered().Replace("| reporté : #79 |", "| reporté |", StringComparison.Ordinal).Replace("| ouvert |", "| corrigé |", StringComparison.Ordinal))
            .DeliveryProblems().ShouldHaveSingleItem().ShouldEndWith("it lacks the number of the ticket it is deferred to");

    [Theory]
    [InlineData("corrigé")]
    [InlineData("corrigé, commit abc1234")]
    [InlineData("écarté : mesuré, 3 ms")]
    [InlineData("ticket #120")]
    [InlineData("ticket T85")]
    public void EachSettledState_Passes(string state) =>
        new Brief(Delivered().Replace("| ouvert |", $"| {state} |", StringComparison.Ordinal)).DeliveryProblems().ShouldBeEmpty();

    internal static string WithPlannedElement(string brief, string state) =>
        brief.Replace(_plannedTable, $"{_plannedTable}\n| Le membre OWNER | créé avec l'espace | {state} |", StringComparison.Ordinal);

    private static string Skeleton(Ticket one) => Brief.Skeleton(one, "feat/T3-create-campaign", "abc1234", new DateOnly(2026, 12, 17));

    /// <summary>The skeleton once the framing is written and approved, with one assumption and one finding.</summary>
    internal static string Framed(string? text = null) => (text ?? _fresh)
        .Replace(Brief.ToWrite, "Écrit", StringComparison.Ordinal)
        .Replace("à choisir (petit correctif, ticket simple ou ticket risqué), avec la raison", "ticket risqué : accès", StringComparison.Ordinal)
        .Replace("Cadrage approuvé le : en attente", "Cadrage approuvé le : 2026-12-18", StringComparison.Ordinal)
        .Replace("| | | à faire |", "| 1 | `SpacesTests` | à faire |", StringComparison.Ordinal)
        .Replace(
            "| N° | Hypothèse ou question | Si elle est fausse | État |\n|---|---|---|---|",
            "| N° | Hypothèse ou question | Si elle est fausse | État |\n|---|---|---|---|\n| 1 | Le tri suit R-SPA-46 | Le tableau de bord change | confirmée : regles.md |",
            StringComparison.Ordinal)
        .Replace(
            "| N° | Constat | Venu de | État |\n|---|---|---|---|",
            "| N° | Constat | Venu de | État |\n|---|---|---|---|\n| 1 | Une requête par espace | relecture | ouvert |",
            StringComparison.Ordinal);

    /// <summary>The framed brief with its criteria proved or deferred, and its finding still open.</summary>
    internal static string Delivered()
    {
        var framed = Framed();
        var first = framed.IndexOf("| à faire |", StringComparison.Ordinal);
        return (framed[..first] + "| prouvé |" + framed[(first + "| à faire |".Length)..]).Replace("| à faire |", "| reporté : #79 |", StringComparison.Ordinal);
    }
}
