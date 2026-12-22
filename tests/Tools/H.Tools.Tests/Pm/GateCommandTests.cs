using Haversack.Tools.Pm;
using Shouldly;
using Xunit;

namespace Haversack.Tools.Tests.Pm;

/// <summary>
/// <c>gate code</c> and <c>gate pr</c>: each refusal the method page gives, read from the brief and from git alone. The
/// fake shell answers no <c>gh</c> call, so any call to GitHub fails the test.
/// </summary>
public sealed class GateCommandTests : IDisposable
{
    private const string _branch = "git branch --show-current";
    private const string _commits = "git rev-list origin/develop..HEAD";
    private const string _log = "git log --no-merges --format=%B%x00 origin/develop..HEAD";
    private const string _read = "4ff7f95a0c1d2e3f4a5b6c7d8e9f0a1b2c3d4e5f";
    private const string _after = "8e224ca00112233445566778899aabbccddeeff0";
    private const string _brief = "docs/plans/T3/brief.md";

    private const string _noFinding = RequiredReportsTests.Model + "## Constats\n\nAucun constat.\n";

    private readonly Workspace _pm = new();

    public GateCommandTests() => _pm.Shell
        .On(_branch, "feat/T3-create-campaign")
        .On(_commits, $"{_after}\n{_read}")
        .On(_log, "feat(spaces): create a campaign\n\nAssisted-by: Tool:model\0docs: say it\0");

    public void Dispose() => _pm.Dispose();

    private void WriteFramed(string brief)
    {
        _pm.Write(_brief, brief);
        _pm.Write("docs/plans/T3/second-regard.md", _noFinding);
        _pm.Write("docs/plans/T3/mesures.md", _noFinding);
    }

    private void WriteDelivered(string brief, string commit)
    {
        _pm.Write(_brief, brief);
        _pm.Write($"docs/plans/T3/garanties-{commit[..7]}.md", _noFinding);
        _pm.Write($"docs/plans/T3/relecture-{commit[..7]}.md", _noFinding);
    }

    [Fact]
    public void AnApprovedFraming_PassesTheCodeGate_OfTheTicketItsBranchNames()
    {
        WriteFramed(BriefTests.Framed());

        _pm.Run("gate", "code").ShouldBe(new Answer(Exit.Done, "T3: nothing stands before the code gate.\n", ""));
        _pm.Shell.Calls.ShouldBe([_branch, Workspace.CommonDir]);
    }

    [Fact]
    public void FromAWorktree_TheBriefOfTheMainTreeIsRead()
    {
        var main = Directory.CreateTempSubdirectory("pm-main-").FullName;
        try
        {
            using var worktree = new Workspace(new FakeShell().On(Workspace.CommonDir, Path.Combine(main, ".git")).On(_branch, "feat/T3-create-campaign"));
            worktree.Write(_brief, "A copy left in the worktree.");
            Directory.CreateDirectory(Path.Combine(main, "docs", "plans", "T3"));
            File.WriteAllText(Path.Combine(main, _brief), BriefTests.Framed());
            File.WriteAllText(Path.Combine(main, "docs/plans/T3/second-regard.md"), _noFinding);
            File.WriteAllText(Path.Combine(main, "docs/plans/T3/mesures.md"), _noFinding);

            worktree.Run("gate", "code").ShouldBe(new Answer(Exit.Done, "T3: nothing stands before the code gate.\n", ""));
        }
        finally
        {
            Directory.Delete(main, recursive: true);
        }
    }

    [Fact]
    public void AnOpenQuestion_IsRefusedAtTheCodeGate()
    {
        WriteFramed(BriefTests.Framed().Replace("confirmée : regles.md", "ouverte", StringComparison.Ordinal));

        _pm.Run("gate", "code", "T3").ShouldBe(new Answer(Exit.Problems, "- the assumption or question « 1 » is ouverte: it needs confirmée or décidée or démentie\n", ""));
        _pm.Shell.Calls.ShouldBe([Workspace.CommonDir]);
    }

    [Fact]
    public void ADesignStillToWrite_IsRefusedAtTheCodeGate()
    {
        WriteFramed(BriefTests.Framed().Replace("## Conception\n\nÉcrit.", "## Conception\n\nÀ écrire.", StringComparison.Ordinal));

        _pm.Run("gate", "code", "T3").Out.ShouldBe("- the section « Conception » is still to write\n");
    }

    [Fact]
    public void AFramingWithoutApproval_IsRefusedAtTheCodeGate()
    {
        WriteFramed(BriefTests.Framed().Replace("2026-12-18", "en attente", StringComparison.Ordinal));

        var answer = _pm.Run("gate", "code", "T3");

        answer.Code.ShouldBe(Exit.Problems);
        answer.Out.ShouldBe("- the owner has not approved the framing: no date, as 2026-12-18, after « Cadrage approuvé le »\n");
    }

    [Fact]
    public void AnUndatedDeviationFromTheExistingDesign_IsRefusedAtTheCodeGate()
    {
        WriteFramed(BriefTests.WithPlannedElement(BriefTests.Framed(), "écart"));

        _pm.Run("gate", "code", "T3").ShouldBe(new Answer(
            Exit.Problems,
            "- the planned element « Le membre OWNER » is écart: it lacks the date the owner decided it\n",
            ""));
    }

    [Fact]
    public void AnUndatedDeviationFromTheExistingDesign_IsRefusedAtThePullRequestGate()
    {
        var corrected = BriefTests.Delivered().Replace("| ouvert |", "| corrigé |", StringComparison.Ordinal);
        WriteDelivered(BriefTests.WithPlannedElement(corrected, "écart"), _after);

        _pm.Run("gate", "pr", "T3").ShouldBe(new Answer(
            Exit.Problems,
            "The review read 8e224ca: 0 commit(s) of this branch came after it.\n"
            + "- the planned element « Le membre OWNER » is écart: it lacks the date the owner decided it\n",
            ""));
    }

    [Fact]
    public void AMissingBrief_IsRefused_AndSaysWhichCommandWritesIt()
    {
        var answer = _pm.Run("gate", "code", "t3");

        answer.Code.ShouldBe(Exit.Problems);
        answer.Out.ShouldBe(
            "- docs/plans/T3/brief.md does not exist: `dotnet cleanarch pm brief T3` writes its skeleton. Only a small fix has none, "
            + "and its pull request is gated with `dotnet cleanarch pm gate pr --small-fix`\n");
    }

    [Fact]
    public void AnUnansweredReviewRemark_IsRefusedAtThePullRequestGate()
    {
        WriteDelivered(BriefTests.Delivered(), _read);

        _pm.Run("gate", "pr").ShouldBe(new Answer(
            Exit.Problems,
            "The review read 4ff7f95: 1 commit(s) of this branch came after it.\n- the finding « 1 » is ouvert: it needs corrigé or écarté or ticket\n",
            ""));
        _pm.Shell.Calls.ShouldBe([_branch, Workspace.CommonDir, _commits, _log]);
    }

    [Fact]
    public void ADeliveredBrief_WithItsReview_PassesThePullRequestGate()
    {
        WriteDelivered(BriefTests.Delivered().Replace("| ouvert |", "| corrigé |", StringComparison.Ordinal), _after);

        _pm.Run("gate", "pr", "T3").ShouldBe(new Answer(
            Exit.Done,
            "The review read 8e224ca: 0 commit(s) of this branch came after it.\nT3: nothing stands before the pr gate.\n",
            ""));
    }

    [Fact]
    public void AFindingOfTheReviewNeverCopiedIntoTheBrief_IsRefusedAtThePullRequestGate()
    {
        _pm.Write(_brief, BriefTests.Delivered().Replace("| ouvert |", "| corrigé |", StringComparison.Ordinal));
        _pm.Write($"docs/plans/T3/garanties-{_after[..7]}.md", _noFinding);
        _pm.Write($"docs/plans/T3/relecture-{_after[..7]}.md", RequiredReportsTests.Model + "## 3. Constats\n\n1. `A.cs:3`, wrong.\n");

        _pm.Run("gate", "pr", "T3").Out.ShouldBe(
            "The review read 8e224ca: 0 commit(s) of this branch came after it.\n"
            + "- the finding 1 of relecture-8e224ca.md has no row in « Constats »: add R1, from relecture-8e224ca, with its state\n");
    }

    [Fact]
    public void ATicketWithoutReview_IsRefusedAtThePullRequestGate()
    {
        _pm.Write(_brief, BriefTests.Delivered().Replace("| ouvert |", "| corrigé |", StringComparison.Ordinal));
        _pm.Write($"docs/plans/T3/garanties-{_after[..7]}.md", _noFinding);

        _pm.Run("gate", "pr", "T3").Out.ShouldBe(
            "- no report is named relecture-<short sha>.md after a commit of this branch: the agent `reviewer` writes it, through the skill `review-ticket`\n");
    }

    [Fact]
    public void ATicketWithoutGuarantees_IsRefusedAtThePullRequestGate()
    {
        _pm.Write(_brief, BriefTests.Delivered().Replace("| ouvert |", "| corrigé |", StringComparison.Ordinal));
        _pm.Write($"docs/plans/T3/relecture-{_after[..7]}.md", _noFinding);

        _pm.Run("gate", "pr", "T3").Out.ShouldContain(
            "- no report is named garanties-<short sha>.md after a commit of this branch: the agent `garanties` writes it, through the skill `check-guarantees`\n");
    }

    [Fact]
    public void AMutationOfTheGuaranteesNeverCopiedIntoTheBrief_IsRefusedAtThePullRequestGate()
    {
        WriteDelivered(BriefTests.Delivered().Replace("| ouvert |", "| corrigé |", StringComparison.Ordinal), _after);
        _pm.Write($"docs/plans/T3/garanties-{_after[..7]}.md", RequiredReportsTests.Model + "## Constats\n\n1. `A.cs:3`, survives.\n");

        _pm.Run("gate", "pr", "T3").Out.ShouldContain(
            "- the finding 1 of garanties-8e224ca.md has no row in « Constats »: add G1, from garanties-8e224ca, with its state\n");
    }

    [Fact]
    public void AReportWithoutItsModelLine_IsRefusedAtThePullRequestGate()
    {
        WriteDelivered(BriefTests.Delivered().Replace("| ouvert |", "| corrigé |", StringComparison.Ordinal), _after);
        _pm.Write($"docs/plans/T3/relecture-{_after[..7]}.md", "## Constats\n\nAucun constat.\n");

        _pm.Run("gate", "pr", "T3").Out.ShouldContain("- the report relecture-8e224ca.md does not start with « Modèle, effort : <model id> (déclaré : <model>), <effort> »");
    }

    [Fact]
    public void ARiskyTicketWithoutItsSecondLook_IsRefusedAtTheCodeGate()
    {
        _pm.Write(_brief, BriefTests.Framed());
        _pm.Write("docs/plans/T3/mesures.md", _noFinding);

        _pm.Run("gate", "code", "T3").ShouldBe(new Answer(
            Exit.Problems,
            "- no report is named second-regard.md: the agent `second-regard` writes it, through the skill `second-look`\n",
            ""));
    }

    [Fact]
    public void ARiskyTicketWithoutItsMeasures_IsRefusedAtTheCodeGate()
    {
        _pm.Write(_brief, BriefTests.Framed());
        _pm.Write("docs/plans/T3/second-regard.md", _noFinding);

        _pm.Run("gate", "code", "T3").Out.ShouldBe(
            "- no report is named mesures.md: the agent `mesureur` writes it, through the skill `measure-facts`\n");
    }

    [Fact]
    public void APointOfTheSecondLookNeverCopiedIntoTheBrief_IsRefusedAtTheCodeGate()
    {
        WriteFramed(BriefTests.Framed());
        _pm.Write("docs/plans/T3/second-regard.md", RequiredReportsTests.Model + "## Constats\n\n1. `brief.md`, no test planned.\n");

        _pm.Run("gate", "code", "T3").Out.ShouldBe(
            "- the finding 1 of second-regard.md has no row in « Constats »: add S1, from second-regard, with its state\n");

        WriteFramed(BriefTests.Framed().Replace("| 1 | Une requête par espace | relecture | ouvert |", "| S1 | Aucun test | second-regard | corrigé |", StringComparison.Ordinal));
        _pm.Write("docs/plans/T3/second-regard.md", RequiredReportsTests.Model + "## Constats\n\n1. `brief.md`, no test planned.\n");

        _pm.Run("gate", "code", "T3").Out.ShouldBe("T3: nothing stands before the code gate.\n");
    }

    [Fact]
    public void AReportWithoutItsModelLine_IsRefusedAtTheCodeGate()
    {
        WriteFramed(BriefTests.Framed());
        _pm.Write("docs/plans/T3/mesures.md", "Aucun fait ne change le plan.\n");

        _pm.Run("gate", "code", "T3").Out.ShouldBe(
            "- the report mesures.md does not start with « Modèle, effort : <model id> (déclaré : <model>), <effort> »: the skill `measure-facts` gives its first line\n");
    }

    [Theory]
    [InlineData(GateCommand.Code)]
    [InlineData(GateCommand.PullRequest)]
    public void ASmallFixRoute_OwesNoReport_AtEitherGate(string step)
    {
        _pm.Write(_brief, BriefTests.Delivered().Replace("ticket risqué : accès", "petit correctif : cause connue", StringComparison.Ordinal).Replace("| ouvert |", "| corrigé |", StringComparison.Ordinal));

        _pm.Run("gate", step, "T3").Out.ShouldBe(
            step == GateCommand.Code
                ? "T3: nothing stands before the code gate.\n"
                : "T3: nothing stands before the pr gate.\n");
    }

    [Fact]
    public void ACommitThatBreaksTheForm_IsRefusedAtThePullRequestGate()
    {
        var shell = new FakeShell().On(_log, "Add spaces\0fix: it\n\nCo-Authored-By: Claude <noreply@anthropic.com>\0");
        using var pm = new Workspace(shell);

        pm.Run("gate", "pr", "T3", "--small-fix").ShouldBe(new Answer(
            Exit.Problems,
            "- the commit « Add spaces » does not follow <type>(<scope>): <summary>, 72 characters at most\n"
            + "- the commit « fix: it » names an AI tool as an author: remove the line\n",
            ""));
    }

    [Fact]
    public void ASmallFix_HasNoBriefToGate_ButItsCommitsAreRead()
    {
        _pm.Run("gate", "pr", "T3", "--small-fix").ShouldBe(new Answer(Exit.Done, "T3: nothing stands before the pr gate.\n", ""));
        _pm.Shell.Calls.ShouldBe([Workspace.CommonDir, _log]);
    }

    [Fact]
    public void ASmallFix_WhoseTicketHasABrief_IsRefused_WhateverTheBriefSays()
    {
        _pm.Write(_brief, BriefTests.Delivered().Replace("| ouvert |", "| corrigé |", StringComparison.Ordinal));

        _pm.Run("gate", "pr", "T3", "--small-fix").ShouldBe(new Answer(
            Exit.Refused,
            "",
            "pm: T3 has a brief, docs/plans/T3/brief.md, so it is not a small fix: gate its pull request without --small-fix, or remove the brief.\n"));
    }

    [Fact]
    public void ASmallFix_HasNoCodeGate()
    {
        var answer = _pm.Run("gate", "code", "T3", "--small-fix");

        answer.Code.ShouldBe(Exit.WrongUsage);
        answer.Error.ShouldContain("--small-fix goes with pr");
    }

    [Theory]
    [InlineData("develop")]
    [InlineData("")]
    public void ABranchThatNamesNoTicket_IsRefused_UnlessTheTicketIsNamed(string branch)
    {
        var shell = new FakeShell().On(_branch, branch);
        using var pm = new Workspace(shell);

        pm.Run("gate", "code").ShouldBe(new Answer(Exit.Refused, "", "pm: no ticket: name it, as in `dotnet cleanarch pm gate code T12`, or stand on its branch.\n"));
    }

    [Theory]
    [InlineData(new[] { "gate" }, "the following arguments are required: step")]
    [InlineData(new[] { "gate", "push" }, "argument step: invalid choice: 'push' (choose from code, pr)")]
    public void AStepThatIsNoneOfTheTwo_ExitsTwo(string[] arguments, string error)
    {
        var answer = _pm.Run(arguments);

        answer.Code.ShouldBe(Exit.WrongUsage);
        answer.Error.ShouldContain(error);
        answer.Error.ShouldContain("usage: dotnet cleanarch pm gate {code,pr} [ticket] [--small-fix]");
    }
}
