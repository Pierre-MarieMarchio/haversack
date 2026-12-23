using System.Text.Json;
using Haversack.Application.Features.Library.Model.Policies;
using Haversack.Domain.Features.Library.Model.ValueObjects;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Library.Model.Policies;

public sealed class TextBlockPolicyTests
{
    private static readonly Dictionary<string, string> _accepted = ExamplesUnder("accepted");

    private static readonly Dictionary<string, string> _refused = ExamplesUnder("refused");

    public static TheoryData<string> AcceptedExamples => new(_accepted.Keys);

    public static TheoryData<string> RefusedExamples => new(_refused.Keys);

    [Theory]
    [MemberData(nameof(AcceptedExamples))]
    public void AnAcceptedExample_IsAccepted(string name) => Accepts(_accepted[name]).ShouldBeTrue();

    [Theory]
    [MemberData(nameof(RefusedExamples))]
    public void ARefusedExample_IsRefused(string name) => Accepts(_refused[name]).ShouldBeFalse();

    // A JavaScript object keeps one value per key: this case cannot be shared with the front.
    [Theory]
    [InlineData("""[{"type":"paragraph","type":"paragraph"}]""")]
    [InlineData("""[{"type":"heading","attrs":{"level":1,"level":2}}]""")]
    [InlineData("""[{"type":"paragraph","content":[{"type":"text","text":"Alpha","text":"Beta"}]}]""")]
    [InlineData("""[{"type":"paragraph","content":[{"type":"text","text":"Alpha","marks":[{"type":"bold","type":"bold"}]}]}]""")]
    public void AKeyWrittenTwice_IsRefused(string content) => Accepts(content).ShouldBeFalse();

    [Theory]
    [InlineData("""[{"type":"paragraph","content":[{"type":"text","text":"a\u0000b"}]}]""")]
    [InlineData("""[{"type":"paragraph","content":[{"type":"text","text":"a\ud800b"}]}]""")]
    [InlineData("""[{"type":"paragraph","content":[{"type":"text","text":"a\udc00b"}]}]""")]
    [InlineData("""[{"type":"paragraph\ud800"}]""")]
    [InlineData("""[{"type":"paragraph","a\ud800":1}]""")]
    [InlineData("""[{"type":"paragraph","content":[{"type":"text","text":"Alpha","marks":[{"type":"\ud800"}]}]}]""")]
    public void ACharacterTheDatabaseCannotKeep_IsRefused(string content) => Accepts(content).ShouldBeFalse();

    private static bool Accepts(string content) => TextBlockPolicy.Accepts(new BlockContent(content));

    private static Dictionary<string, string> ExamplesUnder(string verdict)
    {
        using var examples = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "document-contents.json")));

        return examples.RootElement.GetProperty(verdict)
            .EnumerateArray()
            .ToDictionary(
                example => example.GetProperty("name").GetString()!,
                example => example.GetProperty("content").GetRawText(),
                StringComparer.Ordinal);
    }
}
