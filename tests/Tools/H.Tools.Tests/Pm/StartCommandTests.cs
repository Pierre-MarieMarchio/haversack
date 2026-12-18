using Haversack.Tools.Pm;
using Shouldly;
using Xunit;
using static Haversack.Tools.Tests.Pm.Tickets;

namespace Haversack.Tools.Tests.Pm;

/// <summary><c>start</c>: what it checks before writing, then the branch, the assignee and the column, in that order.</summary>
public sealed class StartCommandTests : IDisposable
{
    private const string _status = "git status --porcelain";
    private const string _branches = "git branch --list feat/T1-sign-in";
    private const string _switchTo = "git switch feat/T1-sign-in";
    private const string _fetch = "git fetch origin develop";
    private const string _switch = "git switch --no-track -c feat/T1-sign-in origin/develop";
    private const string _assign = "gh issue edit 9 -R Pierre-MarieMarchio/haversack --add-assignee @me";
    private const string _setField = "gh api graphql updateProjectV2ItemFieldValue";

    private const string _plan = "T1 — Faire (#9)\n- branch: feat/T1-sign-in\n- assigned to: you\n- column: In progress\n";

    private readonly Workspace _pm = new();

    public StartCommandTests() => _pm.Shell
        .On(_status, "")
        .On(_branches, "")
        .On(_fetch, "")
        .On(_switch, "")
        .On(_assign, "https://github.com/o/r/issues/9")
        .On(_setField, """{"data":{}}""");

    public void Dispose() => _pm.Dispose();

    [Fact]
    public void ADryRun_ShowsThePlan_AndWritesNothing()
    {
        _pm.Shell.Holding(Ready(1));

        _pm.Run("start", "T1", "sign-in", "--dry-run").ShouldBe(new Answer(Exit.Done, _plan, ""));
        _pm.Shell.Calls.ShouldBe([BoardFixture.Items, BoardFixture.Issues, _status, _branches]);
    }

    [Fact]
    public void AStart_MakesTheBranch_ThenAssigns_ThenMovesTheCard()
    {
        _pm.Shell.Holding(Ready(1));

        _pm.Run("start", "T1", "sign-in").ShouldBe(new Answer(Exit.Done, _plan + "Started. The pull request closes it with: Closes #9\n"
            + "Next, before any production code: frame it. `dotnet cleanarch pm brief T1` writes the skeleton; a small fix needs none.\n", ""));
        _pm.Shell.Calls.ShouldBe([BoardFixture.Items, BoardFixture.Issues, _status, _branches, _fetch, _switch, _assign, _setField]);
        _pm.Shell.InputOf(_setField).ShouldContain("{\"p\":\"board\",\"i\":\"card-1\"," + BoardFixture.Sent("Status", "In progress"));
    }

    [Fact]
    public void ATaskWithoutCode_HasNoBranch()
    {
        _pm.Shell.Holding(Ready(1).WithoutCode());

        var said = _pm.Run("start", "T1").Out;

        said.ShouldStartWith("T1 — Faire (#9)\n- branch: none, a task without code\n");
        said.ShouldNotContain("pm brief");
        _pm.Shell.Calls.ShouldBe([BoardFixture.Items, BoardFixture.Issues, _assign, _setField]);
    }

    [Theory]
    [InlineData("bug", null, "fix/T1-sign-in")]
    [InlineData("story", "build", "build/T1-sign-in")]
    [InlineData("task", "test", "test/T1-sign-in")]
    public void TheBranch_TakesItsTypeFromTheLabel_UnlessTypeIsGiven(string label, string? type, string branch)
    {
        _pm.Shell.On($"git branch --list {branch}", "").Holding(Ready(1) with { Labels = [label] });

        _pm.Run(["start", "T1", "sign-in", .. type is null ? [] : new[] { "--type", type }, "--dry-run"]).Out
            .ShouldContain($"- branch: {branch}\n");
    }

    [Theory]
    [InlineData(new[] { "start", "1x" }, "1x is no ticket number: write T12.")]
    [InlineData(new[] { "start", "T2" }, "T2 does not exist.")]
    [InlineData(new[] { "start", "T1", "Sign-In" }, "give one to four lowercase words without accents, such as sign-in.")]
    [InlineData(new[] { "start", "T1", "a-b-c-d-e" }, "give one to four lowercase words without accents, such as sign-in.")]
    [InlineData(new[] { "start", "T1" }, "give one to four lowercase words without accents, such as sign-in.")]
    public void AWrongReference_OrWrongWords_AreRefused(string[] arguments, string refusal)
    {
        _pm.Shell.Holding(Ready(1));

        ShouldRefuse(_pm.Run(arguments), refusal);
        _pm.Shell.Calls.ShouldBe([BoardFixture.Items, BoardFixture.Issues]);
    }

    [Fact]
    public void ATicketThatCannotStart_IsRefused_WithEveryReason()
    {
        _pm.Shell.Holding(Make(1), InProgress(2), InProgress(3), InProgress(4));

        ShouldRefuse(
            _pm.Run("start", "T1", "sign-in"),
            "T1 — Faire (#9) cannot start:\n- it is in Backlog, not in Ready\n- it has no size\n"
            + "- it waits for T2 — Faire (#10), T3 — Faire (#11), T4 — Faire (#12), already started: 3 with code at most");
    }

    [Fact]
    public void ATask_NeedsAType()
    {
        _pm.Shell.Holding(Ready(1) with { Labels = ["task"] });

        ShouldRefuse(_pm.Run("start", "T1", "sign-in"), "a task needs --type, such as test, docs or build.");
    }

    [Fact]
    public void ATicketWithoutATypeLabel_IsRefused()
    {
        _pm.Shell.Holding(Ready(1) with { Labels = ["documentation"] });

        ShouldRefuse(_pm.Run("start", "T1", "sign-in"), "T1 — Faire (#9) has 0 types: one of story, task or bug.");
    }

    [Fact]
    public void AWorkingTreeWithChanges_IsRefused_EvenForADryRun()
    {
        var shell = new FakeShell().On(_status, " M README.md").Holding(Ready(1));
        using var pm = new Workspace(shell);

        ShouldRefuse(pm.Run("start", "T1", "sign-in", "--dry-run"), "the working tree holds changes: commit or stash them first.");
    }

    [Fact]
    public void AFailedStep_StopsTheStart_AndUndoesNothing()
    {
        var shell = new FakeShell()
            .On(_status, "")
            .On(_branches, "")
            .On(_fetch, "")
            .Failing(_switch, "git switch --no-track -c feat/T1-sign-in failed: fatal: not a valid object name")
            .Holding(Ready(1));
        using var pm = new Workspace(shell);

        var answer = pm.Run("start", "T1", "sign-in");

        ShouldRefuse(answer with { Out = "" }, "git switch --no-track -c feat/T1-sign-in failed: fatal: not a valid object name\n"
            + "- done: nothing\n- left: the branch feat/T1-sign-in, the assignee, the column In progress; run start again to finish");
        shell.Calls.ShouldBe([BoardFixture.Items, BoardFixture.Issues, _status, _branches, _fetch, _switch]);
    }

    [Fact]
    public void ARestart_AfterTheBranchWasMade_SwitchesToIt_ThenFinishes()
    {
        var shell = new FakeShell()
            .On(_status, "")
            .On(_branches, "  feat/T1-sign-in")
            .On(_switchTo, "")
            .On(_assign, "https://github.com/o/r/issues/9")
            .On(_setField, """{"data":{}}""")
            .Holding(Ready(1));
        using var pm = new Workspace(shell);

        pm.Run("start", "T1", "sign-in").Out.ShouldStartWith("T1 — Faire (#9)\n- branch: feat/T1-sign-in, already made: switch to it\n- assigned to: you\n");
        shell.Calls.ShouldBe([BoardFixture.Items, BoardFixture.Issues, _status, _branches, _switchTo, _assign, _setField]);
    }

    [Theory]
    [InlineData("* feat/T1-sign-in")]
    [InlineData("+ feat/T1-sign-in")]
    public void ARestart_OnTheBranchItMade_OrBesideItsWorktree_LeavesTheBranchAsItIs(string listed)
    {
        var shell = new FakeShell()
            .On(_status, "")
            .On(_branches, listed)
            .On(_assign, "https://github.com/o/r/issues/9")
            .On(_setField, """{"data":{}}""")
            .Holding(Ready(1));
        using var pm = new Workspace(shell);

        pm.Run("start", "T1", "sign-in").Code.ShouldBe(Exit.Done);
        shell.Calls.ShouldBe([BoardFixture.Items, BoardFixture.Issues, _status, _branches, _assign, _setField]);
    }

    [Fact]
    public void ARestart_AfterTheAssignee_OnlyMovesTheCard()
    {
        var shell = new FakeShell()
            .On(_status, "")
            .On(_branches, "* feat/T1-sign-in")
            .On(_setField, """{"data":{}}""")
            .Holding(Ready(1) with { Assigned = true });
        using var pm = new Workspace(shell);

        pm.Run("start", "T1", "sign-in").Out.ShouldStartWith(
            "T1 — Faire (#9)\n- branch: feat/T1-sign-in, already done\n- assigned to: already done\n- column: In progress\n");
        shell.Calls.ShouldBe([BoardFixture.Items, BoardFixture.Issues, _status, _branches, _setField]);
    }

    [Fact]
    public void AFailureAtTheAssignee_SaysTheBranchIsMade_AndWhatIsLeft()
    {
        var shell = new FakeShell()
            .On(_status, "")
            .On(_branches, "")
            .On(_fetch, "")
            .On(_switch, "")
            .Failing(_assign, "gh issue edit 9 -R failed: HTTP 403")
            .Holding(Ready(1));
        using var pm = new Workspace(shell);

        ShouldRefuse(pm.Run("start", "T1", "sign-in") with { Out = "" }, "gh issue edit 9 -R failed: HTTP 403\n"
            + "- done: the branch feat/T1-sign-in\n- left: the assignee, the column In progress; run start again to finish");
    }

    [Fact]
    public void AFailureAtTheColumn_SaysEveryOtherStepIsDone()
    {
        var shell = new FakeShell()
            .On(_status, "")
            .On(_branches, "* feat/T1-sign-in")
            .Failing(_setField, "gh api graphql failed: HTTP 502")
            .Holding(Ready(1) with { Assigned = true });
        using var pm = new Workspace(shell);

        ShouldRefuse(pm.Run("start", "T1", "sign-in") with { Out = "" }, "gh api graphql failed: HTTP 502\n"
            + "- done: the branch feat/T1-sign-in, the assignee\n- left: the column In progress; run start again to finish");
    }

    private static void ShouldRefuse(Answer answer, string refusal) => answer.ShouldBe(new Answer(Exit.Refused, "", $"pm: {refusal}\n"));
}
