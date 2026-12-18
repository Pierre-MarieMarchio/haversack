using Haversack.Tools.Pm;
using Shouldly;
using Xunit;
using static Haversack.Tools.Tests.Pm.Tickets;

namespace Haversack.Tools.Tests.Pm;

/// <summary>How <c>dotnet cleanarch pm</c> reads its arguments, and the exit code of each way to get them wrong.</summary>
public sealed class CliTests : IDisposable
{
    private const int _wrongUsage = 2;

    private readonly Workspace _pm = new();

    public void Dispose() => _pm.Dispose();

    [Fact]
    public void TheCommands_AreTheEightOfTheScriptItReplaced() =>
        Commands.All.Select(command => command.Name).ShouldBe(["check", "next", "status", "start", "create", "set", "note", "view"]);

    [Fact]
    public void Help_NamesEachCommand_AndExitsZero()
    {
        var answer = _pm.Run("--help");

        answer.Code.ShouldBe(0);
        foreach (var command in Commands.All)
        {
            answer.Out.ShouldContain($"  {command.Name}  ");
            answer.Out.ShouldContain(command.Summary);
        }
    }

    [Fact]
    public void ACommandsHelp_GivesItsUsage_AndCallsNothing()
    {
        var answer = _pm.Run("start", "--help");

        answer.ShouldBe(new Answer(0, "usage: dotnet cleanarch pm start ticket [words] [--type TYPE] [--dry-run]\n", ""));
        _pm.Shell.Calls.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(new string[0], "the following arguments are required: command")]
    [InlineData(new[] { "frobnicate" }, "invalid command: 'frobnicate'")]
    [InlineData(new[] { "status", "--day", "3" }, "unrecognized argument: --day")]
    [InlineData(new[] { "start", "T1", "--dry" }, "unrecognized argument: --dry")]
    [InlineData(new[] { "start", "T1", "words", "more" }, "unrecognized argument: more")]
    [InlineData(new[] { "start" }, "the following arguments are required: ticket")]
    [InlineData(new[] { "status", "--days", "many" }, "argument --days: invalid int value: 'many'")]
    [InlineData(new[] { "status", "--days" }, "argument --days: expected one argument")]
    [InlineData(new[] { "set", "T1", "--size", "XL" }, "argument --size: invalid choice: 'XL' (choose from S, M, L)")]
    [InlineData(new[] { "set", "T1", "--dry-run=yes" }, "argument --dry-run: takes no value")]
    [InlineData(new[] { "note", "--state", "ON_TRACK" }, "the following arguments are required: --body-file")]
    [InlineData(new[] { "view", "one" }, "argument epic: invalid int value: 'one'")]
    public void WrongArguments_ExitTwo_AndCallNothing(string[] arguments, string error)
    {
        var answer = _pm.Run(arguments);

        answer.Code.ShouldBe(_wrongUsage);
        answer.Error.ShouldContain(error);
        _pm.Shell.Calls.ShouldBeEmpty();
    }

    [Fact]
    public void AValue_IsTakenAfterTheOptionOrAfterAnEqualSign()
    {
        _pm.Shell.Holding(Make(1));

        _pm.Run("set", "T1", "--size=M", "--priority", "Could", "--dry-run").Out
            .ShouldBe("T1 — Faire (#9): Priorité -> Could\nT1 — Faire (#9): Taille -> M\n");
    }

    [Fact]
    public void AnOptionGivenTwice_KeepsItsLastValue_UnlessItRepeats()
    {
        var body = _pm.Write("body.md", "B");
        _pm.Shell.Holding(Make(1), Make(2));

        var answer = _pm.Run(
            "create", "--title", "X", "--type", "bug", "--epic", "1", "--priority", "Must", "--priority", "Could",
            "--body-file", body, "--blocked-by", "T1", "--blocked-by", "T2", "--dry-run");

        answer.Out.ShouldContain("- priority: Could\n- blocked by: T1 — Faire (#9), T2 — Faire (#10)\n");
    }
}
