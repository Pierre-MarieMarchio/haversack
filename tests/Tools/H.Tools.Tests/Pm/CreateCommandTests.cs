using Haversack.Tools.Pm;
using Shouldly;
using Xunit;
using static Haversack.Tools.Tests.Pm.Tickets;

namespace Haversack.Tools.Tests.Pm;

/// <summary><c>create</c>: the number it gives, then the issue, its blockers, its card and its fields, in that order.</summary>
public sealed class CreateCommandTests : IDisposable
{
    private const string _create = "gh issue create -R Pierre-MarieMarchio/haversack --title T4 — Écrire « x » --body-file - --milestone Epic 1 — A --label story --label hors-code";
    private const string _made = "gh api repos/Pierre-MarieMarchio/haversack/issues/40";
    private const string _blocker = "gh api repos/Pierre-MarieMarchio/haversack/issues/10";
    private const string _blockedBy = "gh api repos/Pierre-MarieMarchio/haversack/issues/40/dependencies/blocked_by -X POST --input -";
    private const string _addToBoard = "gh api graphql addProjectV2ItemById";
    private const string _setField = "gh api graphql updateProjectV2ItemFieldValue";

    private const string _plan = """
        T4 — Écrire « x »
        - Epic 1 — A
        - labels: story, hors-code
        - priority: Should
        - blocked by: T2 — Faire (#10)

        Le corps é.


        """;

    private readonly Workspace _pm = new();
    private readonly string _body;

    public CreateCommandTests()
    {
        _body = _pm.Write("body.md", "Le corps é.\n");
        _pm.Shell
            .On(_create, "https://github.com/Pierre-MarieMarchio/haversack/issues/40")
            .On(_made, """{"number":40,"id":4040,"node_id":"I_40","html_url":"https://github.com/Pierre-MarieMarchio/haversack/issues/40"}""")
            .On(_blocker, """{"number":10,"id":1010,"node_id":"I_10"}""")
            .On(_blockedBy, "{}")
            .On(_addToBoard, """{"data":{"addProjectV2ItemById":{"item":{"id":"card-40"}}}}""")
            .On(_setField, """{"data":{}}""");
    }

    public void Dispose() => _pm.Dispose();

    [Fact]
    public void ADryRun_ShowsTheTicket_WithTheNextNumber_AndWritesNothing()
    {
        _pm.Shell.Holding(Make(1), Make(2), Make(3) with { Open = false, Status = "Done" });

        _pm.Run(Create("--dry-run")).ShouldBe(new Answer(Exit.Done, _plan, ""));
        _pm.Shell.Calls.ShouldBe([BoardFixture.Items, BoardFixture.Issues]);
    }

    [Fact]
    public void ACreation_MakesTheIssue_ThenItsBlockers_ThenItsCard()
    {
        _pm.Shell.Holding(Make(1), Make(2), Make(3));

        _pm.Run(Create()).ShouldBe(new Answer(Exit.Done, _plan + "Created: https://github.com/Pierre-MarieMarchio/haversack/issues/40\n", ""));
        _pm.Shell.Calls.ShouldBe([BoardFixture.Items, BoardFixture.Issues, _create, _made, _blocker, _blockedBy, _addToBoard, _setField, _setField]);
        _pm.Shell.InputOf(_create).ShouldBe("Le corps é.\n");
        _pm.Shell.InputOf(_blockedBy).ShouldBe("""{"issue_id":1010}""");
        _pm.Shell.InputOf(_addToBoard).ShouldContain("""{"p":"board","c":"I_40"}""");
        _pm.Shell.Inputs[^2]!.ShouldContain("\"i\":\"card-40\"," + BoardFixture.Sent("Status", "Backlog"));
        _pm.Shell.Inputs[^1]!.ShouldContain("\"i\":\"card-40\"," + BoardFixture.Sent("Priorité", "Should"));
    }

    [Fact]
    public void AnEpicWithoutTicket_IsRefused()
    {
        _pm.Shell.Holding(Make(1), Make(2));

        ShouldRefuse(_pm.Run(Create("--epic", "9")), "epic 9 has no ticket to find it by.");
    }

    [Fact]
    public void ABlockerThatDoesNotExist_IsRefused()
    {
        _pm.Shell.Holding(Make(1));

        ShouldRefuse(_pm.Run(Create()), "T2 does not exist.");
    }

    [Fact]
    public void ABodyFileThatCannotBeRead_IsRefused()
    {
        _pm.Shell.Holding(Make(1), Make(2));
        var missing = Path.Combine(_pm.Root, "missing.md");

        _pm.Run(Create("--body-file", missing)).Error.ShouldStartWith($"pm: {missing} cannot be read: ");
        _pm.Shell.Calls.ShouldBe([BoardFixture.Items, BoardFixture.Issues]);
    }

    [Fact]
    public void ABoardWithoutANumberedTicket_IsRefused()
    {
        _pm.Shell.Holding(Make(1) with { T = null, Title = "Faire" });

        ShouldRefuse(_pm.Run(Create("--blocked-by", "9")), "no ticket has a number to follow: a title reads « T<n> — … ».");
    }

    /// <summary>The arguments of a creation; one given again replaces the default, since an option keeps its last value.</summary>
    private string[] Create(params string[] more)
    {
        var blocker = more.Contains("--blocked-by") ? [] : new[] { "--blocked-by", "T2" };
        return
        [
            "create", "--title", "Écrire « x »", "--type", "story", "--epic", "1", "--priority", "Should",
            "--body-file", _body, "--label", "hors-code", .. blocker, .. more,
        ];
    }

    private void ShouldRefuse(Answer answer, string refusal)
    {
        answer.ShouldBe(new Answer(Exit.Refused, "", $"pm: {refusal}\n"));
        _pm.Shell.Calls.ShouldBe([BoardFixture.Items, BoardFixture.Issues]);
    }
}
