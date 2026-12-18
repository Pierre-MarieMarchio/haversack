using System.Diagnostics;
using System.Runtime.Versioning;
using Shouldly;
using Xunit;

namespace Haversack.Tools.Tests;

/// <summary>
/// What <c>.claude/hooks/check-change.sh</c> hands to Claude Code when a turn ends: the exit code 2, which gives its
/// error stream to the agent and keeps the turn open, only when check-change answers the code that holds a turn.
/// </summary>
/// <remarks>
/// A fake <c>dotnet</c>, first on the path, stands for the project tool: it says where it ran and with which
/// arguments, then exits with the code each test gives it. Whether Claude Code really hands the output back is only
/// seen in a session. The hook is a POSIX shell script, and Claude Code on Windows is not tried.
/// </remarks>
[UnsupportedOSPlatform("windows")]
public sealed class StopHookTests : IDisposable
{
    private const string _said = "check-change said this";

    private static readonly string _hook = Path.Combine(LocateRoot(), ".claude", "hooks", "check-change.sh");

    private readonly string _fakes;
    private readonly string _project;

    public StopHookTests()
    {
        _fakes = Directory.CreateTempSubdirectory("stop-hook-bin-").FullName;
        _project = Directory.CreateTempSubdirectory("stop-hook-project-").FullName;
        var dotnet = Path.Combine(_fakes, "dotnet");
        File.WriteAllText(dotnet, $"#!/bin/sh\necho \"{_said} in $(pwd) for: $*\"\nexit \"$FAKE_EXIT\"\n");
        File.SetUnixFileMode(dotnet, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    }

    public void Dispose()
    {
        Directory.Delete(_fakes, recursive: true);
        Directory.Delete(_project, recursive: true);
    }

    [Fact]
    public async Task AGreenOrAJudgedChange_EndsTheTurnSilently()
    {
        var (code, output, error) = await RunHook(checkChangeExit: 0);

        code.ShouldBe(0);
        output.ShouldBeEmpty();
        error.ShouldBeEmpty();
    }

    [Fact]
    public async Task ARedNotSaidYet_IsHandedToTheAgent()
    {
        var (code, output, error) = await RunHook(checkChangeExit: 3);

        code.ShouldBe(2, error);
        output.ShouldBeEmpty();
        error.ShouldContain($"{_said} in {_project} for: cleanarch check-change --unattended", Case.Sensitive);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(127)]
    public async Task AnyOtherFailure_IsShownWithoutHoldingTheTurn(int checkChangeExit)
    {
        var (code, _, error) = await RunHook(checkChangeExit);

        code.ShouldBe(1, error);
        error.ShouldContain(_said, Case.Sensitive);
    }

    private async Task<(int Code, string Output, string Error)> RunHook(int checkChangeExit)
    {
        var start = new ProcessStartInfo("sh")
        {
            ArgumentList = { _hook },
            WorkingDirectory = Path.GetTempPath(),
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        start.Environment["PATH"] = $"{_fakes}{Path.PathSeparator}{Environment.GetEnvironmentVariable("PATH")}";
        start.Environment["CLAUDE_PROJECT_DIR"] = _project;
        start.Environment["FAKE_EXIT"] = checkChangeExit.ToString(System.Globalization.CultureInfo.InvariantCulture);

        var cancellation = TestContext.Current.CancellationToken;
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync(cancellation);
        var error = process.StandardError.ReadToEndAsync(cancellation);
        await Task.WhenAll(output, error);
        await process.WaitForExitAsync(cancellation);
        return (process.ExitCode, await output, await error);
    }

    private static string LocateRoot()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, ".claude", "hooks", "check-change.sh")))
            {
                return folder.FullName;
            }
        }

        throw new InvalidOperationException("No folder above the tests holds .claude/hooks/check-change.sh.");
    }
}
