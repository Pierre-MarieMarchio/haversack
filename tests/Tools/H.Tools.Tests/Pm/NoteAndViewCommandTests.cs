using Haversack.Tools.Pm;
using Shouldly;
using Xunit;
using static Haversack.Tools.Tests.Pm.Tickets;

namespace Haversack.Tools.Tests.Pm;

/// <summary><c>note</c> publishes a status update; <c>view</c> points the current view at an epic.</summary>
public sealed class NoteAndViewCommandTests : IDisposable
{
    private const string _publish = "gh api graphql createProjectV2StatusUpdate";
    private const string _filter = "gh api graphql updateProjectV2View";

    private readonly Workspace _pm = new();

    public NoteAndViewCommandTests() => _pm.Shell
        .On(_publish, """{"data":{}}""")
        .On(_filter, """{"data":{}}""")
        .Holding(Make(1), Make(2) with { Epic = 2, EpicTitle = "Epic 2 — « B »" });

    public void Dispose() => _pm.Dispose();

    [Fact]
    public void ANote_IsShown_ThenPublished()
    {
        var body = _pm.Write("note.md", "Fait : T1.\n");

        _pm.Run("note", "--state", "AT_RISK", "--body-file", body).ShouldBe(new Answer(Exit.Done, "AT_RISK\n\nFait : T1.\n\nPublished on the board.\n", ""));
        _pm.Shell.Calls.ShouldBe([BoardFixture.Items, BoardFixture.Issues, _publish]);
        _pm.Shell.InputOf(_publish).ShouldContain("""{"p":"board","b":"Fait : T1.\n","s":"AT_RISK"}""".Replace("\n", "\\n", StringComparison.Ordinal));
    }

    [Fact]
    public void ANoteDryRun_PublishesNothing()
    {
        var body = _pm.Write("note.md", "Fait : T1.");

        _pm.Run("note", "--state", "ON_TRACK", "--body-file", body, "--dry-run").ShouldBe(new Answer(Exit.Done, "ON_TRACK\n\nFait : T1.\n", ""));
        _pm.Shell.Calls.ShouldNotContain(_publish);
    }

    [Fact]
    public void ANoteWithoutItsBodyFile_IsRefused()
    {
        var missing = Path.Combine(_pm.Root, "missing.md");

        var answer = _pm.Run("note", "--state", "ON_TRACK", "--body-file", missing);

        answer.Code.ShouldBe(Exit.Refused);
        answer.Error.ShouldStartWith($"pm: {missing} cannot be read: ");
        _pm.Shell.Calls.ShouldNotContain(_publish);
    }

    [Fact]
    public void AView_FiltersOnTheEpicsMilestone()
    {
        _pm.Run("view", "2").ShouldBe(new Answer(Exit.Done, "En ce moment -> Epic 2 — « B »\n", ""));
        _pm.Shell.Calls.ShouldBe([BoardFixture.Items, BoardFixture.Issues, _filter]);
        _pm.Shell.InputOf(_filter).ShouldContain($$"""{"v":"{{BoardFixture.CurrentView}}","f":"milestone:\u0022Epic 2 \u2014 \u00AB B \u00BB\u0022"}""");
    }

    [Fact]
    public void AViewDryRun_ChangesNothing()
    {
        _pm.Run("view", "1", "--dry-run").ShouldBe(new Answer(Exit.Done, "En ce moment -> Epic 1 — A\n", ""));
        _pm.Shell.Calls.ShouldNotContain(_filter);
    }

    [Fact]
    public void AViewOfAnEpicWithoutTicket_IsRefused()
    {
        _pm.Run("view", "3").ShouldBe(new Answer(Exit.Refused, "", "pm: epic 3 does not exist.\n"));
        _pm.Shell.Calls.ShouldNotContain(_filter);
    }

    [Fact]
    public void ABoardWithoutTheCurrentView_IsRefused()
    {
        var shell = new FakeShell()
            .On(BoardFixture.Items, BoardFixture.ItemsAnswer([Make(1)]).Replace(BoardFixture.CurrentView, "gone", StringComparison.Ordinal).Replace("En ce moment", "Ailleurs", StringComparison.Ordinal))
            .On(BoardFixture.Issues, BoardFixture.IssuesAnswer([Make(1)]));
        using var pm = new Workspace(shell);

        pm.Run("view", "1").ShouldBe(new Answer(Exit.Refused, "", "pm: no view En ce moment.\n"));
    }
}
