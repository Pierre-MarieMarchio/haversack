using Haversack.Tools.Pm;
using Shouldly;
using Xunit;
using static Haversack.Tools.Tests.Pm.Tickets;

namespace Haversack.Tools.Tests.Pm;

/// <summary><c>set</c>: each field given, in the order Status, Priorité, Taille, and Ready only for a ready ticket.</summary>
public sealed class SetCommandTests : IDisposable
{
    private const string _setField = "gh api graphql updateProjectV2ItemFieldValue";

    private readonly Workspace _pm = new();

    public SetCommandTests() => _pm.Shell.On(_setField, """{"data":{}}""");

    public void Dispose() => _pm.Dispose();

    [Fact]
    public void EachFieldGiven_IsSaid_ThenWritten_InTheOrderOfTheBoard()
    {
        _pm.Shell.Holding(Make(1));

        _pm.Run("set", "T1", "--size", "M", "--priority", "Could", "--status", "Ready").ShouldBe(new Answer(Exit.Done, """
            T1 — Faire (#9): Status -> Ready
            T1 — Faire (#9): Priorité -> Could
            T1 — Faire (#9): Taille -> M

            """, ""));
        _pm.Shell.Calls.Skip(2).ShouldBe([_setField, _setField, _setField]);
        _pm.Shell.Inputs[2]!.ShouldContain(BoardFixture.Sent("Status", "Ready"));
        _pm.Shell.Inputs[3]!.ShouldContain(BoardFixture.Sent("Priorité", "Could"));
        _pm.Shell.Inputs[4]!.ShouldContain(BoardFixture.Sent("Taille", "M"));
    }

    [Fact]
    public void ADryRun_SaysEachField_AndWritesNothing()
    {
        _pm.Shell.Holding(Make(1));

        _pm.Run("set", "T1", "--status", "Backlog", "--dry-run").ShouldBe(new Answer(Exit.Done, "T1 — Faire (#9): Status -> Backlog\n", ""));
        _pm.Shell.Calls.ShouldBe([BoardFixture.Items, BoardFixture.Issues]);
    }

    [Fact]
    public void Ready_IsRefusedToATicketThatIsNot_WithEveryReason()
    {
        _pm.Shell.Holding(Make(1) with { Body = "- [ ] one", Blockers = [10] }, Make(2));

        _pm.Run("set", "T1", "--status", "Ready", "--size", "L").ShouldBe(new Answer(Exit.Refused, "", """
            pm: T1 — Faire (#9) is not ready:
            - it has 1 acceptance criteria, not two to five
            - it has no « But »
            - it is an L: cut it
            - it is blocked by T2 (#10)

            """));
        _pm.Shell.Calls.ShouldBe([BoardFixture.Items, BoardFixture.Issues]);
    }

    [Fact]
    public void TheSizeGiven_CountsForReady()
    {
        _pm.Shell.Holding(Make(1));

        _pm.Run("set", "T1", "--status", "Ready", "--dry-run").Code.ShouldBe(Exit.Refused);
        _pm.Run("set", "T1", "--status", "Ready", "--size", "S", "--dry-run").Code.ShouldBe(Exit.Done);
    }

    [Theory]
    [InlineData("--priority", "Must")]
    [InlineData("--size", "S")]
    public void ATicketOffTheBoard_IsRefused_BeforeAnythingIsWritten(string option, string value)
    {
        _pm.Shell.Holding(Make(1) with { Card = null, Status = null });

        _pm.Run("set", "T1", option, value).ShouldBe(new Answer(Exit.Refused, "", "pm: T1 — Faire (#9) is not on the board.\n"));
        _pm.Shell.Calls.ShouldBe([BoardFixture.Items, BoardFixture.Issues]);
    }
}
