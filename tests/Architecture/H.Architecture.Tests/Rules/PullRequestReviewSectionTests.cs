using Haversack.Architecture.Tests.Fixtures;
using Shouldly;
using Xunit;

namespace Haversack.Architecture.Tests.Rules;

/// <summary>
/// The brief of a ticket is deleted after the merge: the pull request is where its design, its departures from the
/// written one and the findings of its review remain, so the template must keep asking for them.
/// </summary>
public sealed class PullRequestReviewSectionTests
{
    [Fact]
    public void ThePullRequestTemplate_AsksForTheDesignAndForWhatTheReviewFound()
    {
        string text = File.ReadAllText(Path.Combine(ProjectReferenceGraph.RepositoryRoot, ".github", "pull_request_template.md"));

        text.ShouldContain("## Design and review", Case.Sensitive, "The template no longer asks where each rule lives and what was left out.");
        text.ShouldContain("- Departures from the written design and deferrals", Case.Sensitive, "The template no longer asks what departs from the written design or waits for another ticket, which the brief takes with it.");
        text.ShouldContain("- Reviewed by:", Case.Sensitive, "The template no longer asks who reviewed the change.");
        text.ShouldContain("- Findings, each with its state:", Case.Sensitive, "The template no longer asks what each finding became.");
    }
}
