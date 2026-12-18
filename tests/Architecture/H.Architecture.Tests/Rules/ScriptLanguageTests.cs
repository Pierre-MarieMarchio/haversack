using System.Diagnostics;
using Haversack.Architecture.Tests.Fixtures;
using Shouldly;
using Xunit;

namespace Haversack.Architecture.Tests.Rules;

/// <summary>
/// The scripts of this project are in C#, as the page on build and CI says: no Python file, skills included. The rule
/// reads what git tracks, so that a local virtual environment or a draft left untracked does not fail it.
/// </summary>
public sealed class ScriptLanguageTests
{
    private const string _skill = ".claude/skills/pm/SKILL.md";

    [Fact]
    public void TheRepository_TracksNoPythonFile()
    {
        var files = TrackedFiles();

        files.ShouldContain(_skill, "git listed no skill, so this rule would pass for the wrong reason.");
        files.Where(file => file.EndsWith(".py", StringComparison.OrdinalIgnoreCase))
            .ShouldBeEmpty("A script of this project is a C# command under tools/, as docs/guides/build-et-ci.md says.");
    }

    private static List<string> TrackedFiles()
    {
        var start = new ProcessStartInfo("git", ["ls-files", "-z"])
        {
            WorkingDirectory = ProjectReferenceGraph.RepositoryRoot,
            RedirectStandardOutput = true,
        };
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        process.ExitCode.ShouldBe(0, "git ls-files failed in the repository root.");
        return [.. output.Split('\0', StringSplitOptions.RemoveEmptyEntries)];
    }
}
