using System.Diagnostics;
using Haversack.Tools.Pm;
using Shouldly;
using Xunit;

namespace Haversack.Tools.Tests.Pm;

/// <summary>
/// The real entry file, <c>tools/pm.cs</c>, compiled and run as <c>dotnet cleanarch pm</c> runs it: the other tests
/// compile its logic into this assembly, and only this one proves the single-file app builds and answers.
/// </summary>
public sealed class PmCommandTests
{
    private static readonly string _root = LocateRoot();

    [Fact]
    public async Task Help_NamesEachCommand_AndExitsZero()
    {
        var (code, said) = await Pm("--help");

        code.ShouldBe(Exit.Done, said);
        foreach (var command in Commands.All)
        {
            said.ShouldContain($"  {command.Name}  ");
        }
    }

    [Fact]
    public async Task AnUnknownCommand_ExitsTwo()
    {
        var (code, said) = await Pm("frobnicate");

        code.ShouldBe(Exit.WrongUsage, said);
        said.ShouldContain("invalid command: 'frobnicate'");
    }

    private static async Task<(int Code, string Said)> Pm(params string[] arguments)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = _root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var argument in (string[])["run", Path.Combine(_root, "tools", "pm.cs"), "--", .. arguments])
        {
            start.ArgumentList.Add(argument);
        }

        var cancellation = TestContext.Current.CancellationToken;
        using var process = Process.Start(start)!;
        var said = process.StandardOutput.ReadToEndAsync(cancellation);
        var error = process.StandardError.ReadToEndAsync(cancellation);
        await Task.WhenAll(said, error);
        await process.WaitForExitAsync(cancellation);
        return (process.ExitCode, await said + await error);
    }

    private static string LocateRoot()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "tools", "pm.cs")))
            {
                return folder.FullName;
            }
        }

        throw new InvalidOperationException("No folder above the tests holds tools/pm.cs.");
    }
}
