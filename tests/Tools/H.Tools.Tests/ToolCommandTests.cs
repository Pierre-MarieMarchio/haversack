using Shouldly;
using Xunit;

namespace Haversack.Tools.Tests;

/// <summary>
/// A single-file app turns native AOT on by default, which brings <c>Microsoft.DotNet.ILCompiler</c> into its restore;
/// the audit refuses the version that the SDKs from the floor of <c>global.json</c> bring, so a command of
/// <c>tools/</c> that keeps AOT stops compiling there. These commands run through <c>dotnet run</c> and are never
/// published, so AOT gives them nothing.
/// </summary>
public sealed class ToolCommandTests
{
    private const string _aotOff = "#:property PublishAot=false";

    [Fact]
    public void EachCommand_TurnsNativeAotOff()
    {
        string[] commands = Directory.GetFiles(Path.Combine(Repository.Root, "tools"), "*.cs");

        commands.ShouldNotBeEmpty("tools/ holds the project's own commands; finding none means this rule reads the wrong folder.");

        string[] keepingAot = [.. commands
            .Where(command => !Directives(command).Contains(_aotOff, StringComparer.Ordinal))
            .Select(Path.GetFileName)
            .Order(StringComparer.Ordinal)!];

        keepingAot.ShouldBeEmpty(
            $"Write `{_aotOff}` among the directives at the top of each command: with AOT on, the oldest SDK that "
            + "global.json accepts refuses to restore it, as docs/guides/build-et-ci.md says.");
    }

    private static IEnumerable<string> Directives(string command) =>
        File.ReadLines(command)
            .Select(line => line.TrimStart('\uFEFF').Trim())
            .TakeWhile(line => line.StartsWith("#!", StringComparison.Ordinal) || line.StartsWith("#:", StringComparison.Ordinal));
}
