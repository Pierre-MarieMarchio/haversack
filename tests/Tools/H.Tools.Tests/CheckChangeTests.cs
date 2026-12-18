using System.Diagnostics;
using System.Text.RegularExpressions;
using Shouldly;
using Xunit;

namespace Haversack.Tools.Tests;

/// <summary>
/// What <c>dotnet cleanarch check-change</c> decides: which checks a change calls for, when two runs judge the same
/// change, and on which exit code the tool that called it holds a turn.
/// </summary>
/// <remarks>
/// <c>tools/check-change.cs</c> is a single-file app, which no project can reference: these tests run it for real, in
/// a repository of their own. That repository has no project tool, so every check it starts is red, which is all a
/// test needs to follow the count and the exit codes. What a green leaves behind is not tested here.
/// </remarks>
public sealed partial class CheckChangeTests : IAsyncLifetime
{
    private const int _hold = 3;
    private const int _red = 1;
    private const int _green = 0;
    private const string _fix = "Fix the cause";
    private const string _stop = "Do not try another fix";

    private const string _docs = "dotnet cleanarch docs-index --check";
    private const string _skill = "python3 -m unittest discover -s .claude/skills/pm/scripts";
    private const string _tools = "dotnet test --project tests/Tools/H.Tools.Tests/Haversack.Tools.Tests.csproj";
    private const string _check = "dotnet cleanarch check";
    private const string _migrations = "dotnet cleanarch migrations add --check";
    private const string _openapi = "dotnet cleanarch openapi --check";
    private const string _web = "pnpm check";

    private static readonly string _root = LocateRoot();

    private readonly string _above;
    private readonly string _folder;

    public CheckChangeTests()
    {
        // The SDK is chosen from the folder a command runs in: the same global.json, above the repository, picks the same one.
        _above = Directory.CreateTempSubdirectory("check-change-").FullName;
        File.Copy(Path.Combine(_root, "global.json"), Path.Combine(_above, "global.json"));
        _folder = Path.Combine(_above, "repository");
        Directory.CreateDirectory(_folder);
    }

    public async ValueTask InitializeAsync()
    {
        await Git("init", "--quiet", "--initial-branch", "feat/T1-first");
        Write(".gitignore", "artifacts/\n");
        Write("README.md", "The start.\n");
        Write(".claude/skills/gone/scripts/gone.py", "");
        await Commit("start");
    }

    public ValueTask DisposeAsync()
    {
        Directory.Delete(_above, recursive: true);
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task ARed_IsHeldThreeStatesInARow_ThenLetGo()
    {
        string[] advice = [_fix, _fix, _stop];
        for (var state = 0; state < advice.Length; state++)
        {
            Write("README.md", $"State {state}.\n");
            ShouldAnswer(_hold, advice[state], await AtTurnEnd());
        }

        Write("README.md", "A fourth state, against the advice.\n");
        ShouldAnswer(_red, _stop, await AtTurnEnd());
    }

    [Fact]
    public async Task ATurnThatEndsOnARedAlreadySaid_IsLetGo_AndStartsTheCountAgain()
    {
        for (var state = 0; state < 3; state++)
        {
            Write("README.md", $"State {state}.\n");
            await AtTurnEnd();
        }

        (await AtTurnEnd()).ShouldBe((_green, ""));
        Write("README.md", "The try the owner asked for.\n");
        ShouldAnswer(_hold, _fix, await AtTurnEnd());
    }

    [Fact]
    public async Task ARunByHand_AnswersRed_AndCountsOnceTheStateItJudgesAgain()
    {
        Write("README.md", "Changed.\n");
        for (var run = 0; run < 3; run++)
        {
            ShouldAnswer(_red, _fix, await Check());
        }
    }

    [Fact]
    public async Task AnotherBranch_StartsFromNothing()
    {
        Write("README.md", "Changed.\n");
        ShouldAnswer(_hold, _fix, await AtTurnEnd());
        await Git("switch", "--quiet", "--create", "feat/T2-second");
        ShouldAnswer(_hold, _fix, await AtTurnEnd());
    }

    [Fact]
    public async Task AChangeTakenBack_IsForgotten()
    {
        ShouldAnswer(_green, "nothing to check", await AtTurnEnd());
        Write("README.md", "Changed.\n");
        ShouldAnswer(_hold, _fix, await AtTurnEnd());
        Write("README.md", "The start.\n");
        ShouldAnswer(_green, "nothing to check", await AtTurnEnd());
        Write("README.md", "Changed.\n");
        ShouldAnswer(_hold, _fix, await AtTurnEnd());
    }

    [Fact]
    public async Task TheSameFilesOnAnotherBase_AreJudgedAgain()
    {
        Write("README.md", "Changed.\n");
        ShouldAnswer(_hold, _fix, await AtTurnEnd());
        Write("README.md", "The start.\n");
        Write("NOTES.md", "What develop received meanwhile.\n");
        await Commit("move the base");
        Write("README.md", "Changed.\n");
        ShouldAnswer(_hold, _fix, await AtTurnEnd());
    }

    [Theory]
    [InlineData(new[] { "README.md" }, new[] { _check })]
    [InlineData(new[] { "src/Web/packages/api-client/src/generated/schema.ts" }, new[] { _check, _openapi, _web })]
    [InlineData(
        new[]
        {
            "docs/guides/tester.md", ".claude/skills/pm/SKILL.md", ".claude/skills/pm/scripts/pm.py",
            ".claude/skills/review-ticket/SKILL.md", "src/Presentation/H.Api/Files/FilesController.cs",
            "src/Web/apps/App/src/main.ts", "tools/check-change.cs",
        },
        new[] { _docs, _skill, _tools, _check, _migrations, _openapi, _web })]
    [InlineData(new[] { "tests/Tools/H.Tools.Tests/CheckChangeTests.cs" }, new[] { _tools, _check })]
    public async Task AChange_CallsForTheChecksOfWhatItTouches(string[] changed, string[] expected) =>
        (await ChecksStarted(changed)).Checks.ShouldBe(expected);

    [Fact]
    public async Task ASkillThatTheChangeDeletes_HasNoTestToRun()
    {
        Directory.Delete(Path.Combine(_folder, ".claude/skills/gone"), recursive: true);
        (await ChecksStarted([])).Checks.ShouldBe([_check]);
    }

    [Theory]
    [InlineData("README.md", false)]
    [InlineData("tests/Domain/H.Domain.UnitTests/Files/StoredFileTests.cs", false)]
    [InlineData("src/Application/H.Application/Files/RenameStoredFile.cs", true)]
    [InlineData("tests/Integration/H.Api.IntegrationTests/Files/StoredFileOwnershipTests.cs", true)]
    public async Task AChangeThatReachesTestsWhichNeedDocker_IsToldTheyDidNotRun(string changed, bool told) =>
        (await ChecksStarted([changed])).ToldNotRun.ShouldBe(told);

    /// <summary>The checks that a run by hand starts for these changed files, then whether it says it left tests out.</summary>
    private async Task<(List<string> Checks, bool ToldNotRun)> ChecksStarted(string[] changed)
    {
        foreach (var path in changed)
        {
            Write(path, "changed\n");
        }

        var (code, said) = await Check();
        code.ShouldBe(_red, said);
        return (
            [.. StartedCheck().Matches(said).Select(match => match.Groups[1].Value)],
            said.Contains("not run: the tests under tests/Integration", StringComparison.Ordinal));
    }

    private Task<(int Code, string Said)> AtTurnEnd() => Check("--unattended");

    private Task<(int Code, string Said)> Check(params string[] arguments) =>
        Run("dotnet", ["run", Path.Combine(_root, "tools", "check-change.cs"), "--", .. arguments]);

    private static void ShouldAnswer(int expectedCode, string expectedText, (int Code, string Said) answer)
    {
        answer.Code.ShouldBe(expectedCode, answer.Said);
        answer.Said.ShouldContain(expectedText, Case.Sensitive, answer.Said);
    }

    private async Task Git(params string[] arguments)
    {
        string[] identity = ["-c", "user.name=Test", "-c", "user.email=test@example.org", "-c", "commit.gpgsign=false"];
        var (code, said) = await Run("git", [.. identity, .. arguments]);
        code.ShouldBe(0, said);
    }

    /// <summary>Commits everything and makes it what origin/develop holds.</summary>
    private async Task Commit(string subject)
    {
        await Git("add", "--all");
        await Git("commit", "--quiet", "--message", subject);
        await Git("update-ref", "refs/remotes/origin/develop", "HEAD");
    }

    private void Write(string path, string text)
    {
        var file = Path.Combine(_folder, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }

    private async Task<(int Code, string Said)> Run(string program, string[] arguments)
    {
        var start = new ProcessStartInfo(program)
        {
            WorkingDirectory = _folder,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        var cancellation = TestContext.Current.CancellationToken;
        using var process = Process.Start(start)!;
        var said = process.StandardOutput.ReadToEndAsync(cancellation);
        var error = process.StandardError.ReadToEndAsync(cancellation);
        await Task.WhenAll(said, error);
        await process.WaitForExitAsync(cancellation);
        return (process.ExitCode, await said);
    }

    private static string LocateRoot()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "tools", "check-change.cs")))
            {
                return folder.FullName;
            }
        }

        throw new InvalidOperationException("No folder above the tests holds tools/check-change.cs.");
    }

    [GeneratedRegex(@"^(?:ok  |RED ) (.+?) \(", RegexOptions.Multiline)]
    private static partial Regex StartedCheck();
}
