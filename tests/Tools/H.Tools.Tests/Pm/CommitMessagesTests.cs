using Haversack.Tools.Pm;
using Shouldly;
using Xunit;

namespace Haversack.Tools.Tests.Pm;

/// <summary>The form of a commit that <c>CONTRIBUTING.md</c> gives, and the tool that may not sign as an author.</summary>
public sealed class CommitMessagesTests
{
    [Theory]
    [InlineData("feat(spaces): create a campaign from its name\n\nBody.\n\nAssisted-by: Tool:model")]
    [InlineData("docs: say it")]
    [InlineData("fix(api)!: drop it")]
    [InlineData("fix: pair on it\n\nCo-authored-by: Ada Lovelace <ada@example.org>")]
    [InlineData("fix: pair on it\n\nCo-authored-by: Claude Martin <claude.martin@example.org>")]
    [InlineData("build(api): renew the client\n\nThe client is generated with Kiota.")]
    [InlineData("Revert \"feat(spaces): create a campaign from its name\"\n\nThis reverts commit abc1234.")]
    public void TheFormOfContributing_Passes(string message) => CommitMessages.Problems([message]).ShouldBeEmpty();

    [Theory]
    [InlineData("Add spaces", "does not follow")]
    [InlineData("feat(spaces): add them.", "does not follow")]
    [InlineData("feat: xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx", "does not follow")]
    [InlineData("fix: it\n\nCo-Authored-By: Claude <noreply@anthropic.com>", "names an AI tool")]
    [InlineData("fix: it\n\nCo-authored-by: Copilot <175728472+Copilot@users.noreply.github.com>", "names an AI tool")]
    [InlineData("fix: it\n\nGenerated with [Claude Code](https://claude.com/claude-code)", "names an AI tool")]
    [InlineData("fix: it\n\nGenerated with Claude Code", "names an AI tool")]
    public void AWrongSubject_AndAToolSignature_AreNamed(string message, string expected) =>
        CommitMessages.Problems([message]).ShouldHaveSingleItem().ShouldContain(expected);

    [Fact]
    public void ASubjectOfSeventyTwoCharacters_Passes() =>
        CommitMessages.Problems(["feat: " + new string('x', 66)]).ShouldBeEmpty();
}
