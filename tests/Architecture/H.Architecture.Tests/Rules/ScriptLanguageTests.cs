using Haversack.Architecture.Tests.Fixtures;
using Shouldly;
using Xunit;

namespace Haversack.Architecture.Tests.Rules;

/// <summary>The scripts of this project are in C#, as the page on build and CI says: no Python file, skills included.</summary>
public sealed class ScriptLanguageTests
{
    private const string _skill = ".claude/skills/pm/SKILL.md";

    [Fact]
    public void TheRepository_HoldsNoPythonFile()
    {
        string root = ProjectReferenceGraph.RepositoryRoot;
        var files = RepositoryTree.SourceFiles(root, "*")
            .Concat(RepositoryTree.SourceFiles(Path.Combine(root, ".claude"), "*"))
            .Select(RepositoryTree.Relative)
            .ToList();

        files.ShouldContain(_skill, "The walk no longer reaches the skills, which the shared walk leaves out, so this rule would pass for the wrong reason.");
        files.Where(file => file.EndsWith(".py", StringComparison.OrdinalIgnoreCase))
            .ShouldBeEmpty("A script of this project is a C# command under tools/, as docs/guides/build-et-ci.md says.");
    }
}
