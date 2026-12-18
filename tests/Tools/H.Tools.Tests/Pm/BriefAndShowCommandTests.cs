using Haversack.Tools.Pm;
using Shouldly;
using Xunit;
using static Haversack.Tools.Tests.Pm.Tickets;

namespace Haversack.Tools.Tests.Pm;

/// <summary><c>brief</c> writes the skeleton of a started ticket's brief once, on its branch; <c>show</c> prints a ticket.</summary>
public sealed class BriefAndShowCommandTests : IDisposable
{
    private const string _branch = "git branch --show-current";
    private const string _head = "git rev-parse --short HEAD";
    private const string _brief = "docs/plans/T1/brief.md";

    private static readonly Ticket _ticket = InProgress(1) with { Body = "## Critères d'acceptation\n\n- [ ] Un nom seul suffit.\n" };

    private readonly Workspace _pm = new();

    public BriefAndShowCommandTests() => _pm.Shell.On(_head, "abc1234").Holding(_ticket);

    public void Dispose() => _pm.Dispose();

    [Fact]
    public void TheBrief_IsWrittenOnTheTicketsBranch_WithTheDayAndTheCommit()
    {
        _pm.Shell.On(_branch, "feat/T1-sign-in");

        _pm.Run("brief", "T1").ShouldBe(new Answer(
            Exit.Done,
            "Written: docs/plans/T1/brief.md, which git ignores. Fill it as docs/guides/travailler-avec-des-agents.md says, then run `dotnet cleanarch pm gate code`.\n",
            ""));
        File.ReadAllText(Path.Combine(_pm.Root, _brief))
            .ShouldBe(Brief.Skeleton(_ticket, "feat/T1-sign-in", "abc1234", DateOnly.FromDateTime(Workspace.Now.Date)));
        _pm.Shell.Calls.ShouldBe([BoardFixture.Items, BoardFixture.Issues, Workspace.CommonDir, _branch, _head]);
    }

    [Fact]
    public void AnExistingBrief_IsNeverWrittenOver()
    {
        _pm.Write(_brief, "Le journal.");

        _pm.Run("brief", "T1").ShouldBe(new Answer(Exit.Refused, "", "pm: docs/plans/T1/brief.md exists already: it is the memory of this work, so edit it.\n"));
        File.ReadAllText(Path.Combine(_pm.Root, _brief)).ShouldBe("Le journal.");
    }

    [Theory]
    [InlineData("develop", "the branch develop")]
    [InlineData("feat/T12-other", "the branch feat/T12-other")]
    [InlineData("", "the branch in hand")]
    public void AnotherBranch_IsRefused(string branch, string named)
    {
        _pm.Shell.On(_branch, branch);

        _pm.Run("brief", "T1").ShouldBe(new Answer(Exit.Refused, "", $"pm: {named} is not the one of T1 — Faire (#9): run start first.\n"));
        File.Exists(Path.Combine(_pm.Root, _brief)).ShouldBeFalse();
    }

    [Fact]
    public void Show_PrintsTheTicket_AsGitHubHoldsIt() =>
        _pm.Run("show", "t1").ShouldBe(new Answer(
            Exit.Done,
            "T1 — Faire (#9)\nhttps://github.com/o/r/issues/9\nIn progress, story, Epic 1 — A\n\n## Critères d'acceptation\n\n- [ ] Un nom seul suffit.\n\n",
            ""));

    [Fact]
    public void Show_SaysWhatATicketOffTheBoardLacks()
    {
        var shell = new FakeShell().Holding(Make(1) with { Status = null, Card = null, Labels = [], Epic = null, EpicTitle = null, Open = false });
        using var pm = new Workspace(shell);

        pm.Run("show", "T1").Out.ShouldStartWith("T1 — Faire (#9)\nhttps://github.com/o/r/issues/9\nclosed, no label, no epic\n\n");
    }
}
