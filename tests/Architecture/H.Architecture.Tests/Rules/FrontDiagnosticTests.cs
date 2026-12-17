using System.Text.Json;
using System.Text.RegularExpressions;
using Haversack.Architecture.Tests.Fixtures;
using Shouldly;
using Xunit;

namespace Haversack.Architecture.Tests.Rules;

/// <summary>
/// <c>SilencedDiagnosticTests</c> reads the .NET tree only: this holds the same rule for the web workspace,
/// where a diagnostic is lowered in a compiler option or silenced in a comment.
/// </summary>
public sealed partial class FrontDiagnosticTests
{
    private static readonly JsonDocumentOptions _commentedJson = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    private static readonly string[] _sourcePatterns = ["*.ts", "*.js", "*.mjs", "*.html", "*.css"];

    private static string Workspace => Path.Combine(ProjectReferenceGraph.RepositoryRoot, "src", "Web");

    [Fact]
    public void AnAngularProject_MakesEveryTemplateDiagnosticAnError()
    {
        string[] lenient =
        [
            .. RepositoryTree.SourceFiles(Workspace, "tsconfig.json")
                .Where(file => !ReportsTemplateDiagnosticsAsErrors(File.ReadAllText(file)))
                .Select(RepositoryTree.Relative),
        ];

        lenient.ShouldBeEmpty(
            "The Angular compiler only warns about a template mistake such as a signal that is never read, and a "
            + "build with warnings passes. Set angularCompilerOptions.extendedDiagnostics.defaultCategory to \"error\", "
            + "and lower no entry of its checks.");
    }

    [Fact]
    public void TheFront_SilencesNoDiagnosticAndSkipsNoTest()
    {
        string[] silences =
        [
            .. _sourcePatterns
                .SelectMany(pattern => RepositoryTree.SourceFiles(Workspace, pattern, "generated", ".angular"))
                .SelectMany(file => File.ReadLines(file)
                    .Select((line, index) => (line, number: index + 1))
                    .Where(read => Silence().IsMatch(read.line))
                    .Select(read => $"{RepositoryTree.Relative(file)}:{read.number}")),
        ];

        silences.ShouldBeEmpty(
            "A diagnostic of the front is fixed, not silenced, and a test is not skipped: fix the code, or ask. "
            + "docs/guides/build-et-ci.md says so under « La barrière ».");
    }

    [Fact]
    public void TheRules_ReadEveryFormAndLeaveTheRestAlone()
    {
        Silence().IsMatch("// eslint-disable-next-line @typescript-eslint/no-explicit-any").ShouldBeTrue();
        Silence().IsMatch("/* stylelint-disable */").ShouldBeTrue();
        Silence().IsMatch("  // @ts-expect-error the type is wrong").ShouldBeTrue();
        Silence().IsMatch("// @ts-ignore").ShouldBeTrue();
        Silence().IsMatch("  it.skip('saves', () => {});").ShouldBeTrue();
        Silence().IsMatch("describe.only('the store', () => {});").ShouldBeTrue();
        Silence().IsMatch("  xit('saves', () => {});").ShouldBeTrue();
        Silence().IsMatch("  it('skips nothing', () => {});").ShouldBeFalse();
        Silence().IsMatch("const exit = submit('x');").ShouldBeFalse();

        ReportsTemplateDiagnosticsAsErrors(
            """{ /* a comment */ "angularCompilerOptions": { "extendedDiagnostics": { "defaultCategory": "error" } } }""").ShouldBeTrue();
        ReportsTemplateDiagnosticsAsErrors("""{ "angularCompilerOptions": { "strictTemplates": true } }""").ShouldBeFalse();
        ReportsTemplateDiagnosticsAsErrors(
            """{ "angularCompilerOptions": { "extendedDiagnostics": { "defaultCategory": "warning" } } }""").ShouldBeFalse();
        ReportsTemplateDiagnosticsAsErrors(
            """{ "angularCompilerOptions": { "extendedDiagnostics": { "defaultCategory": "error", "checks": { "invalidBananaInBox": "suppress" } } } }""")
            .ShouldBeFalse("One check lowered below error is one template diagnostic that no longer stops the build.");
        ReportsTemplateDiagnosticsAsErrors("""{ "compilerOptions": { "strict": true } }""").ShouldBeTrue("A project without Angular has no template.");
    }

    private static bool ReportsTemplateDiagnosticsAsErrors(string tsconfig)
    {
        using JsonDocument document = JsonDocument.Parse(tsconfig, _commentedJson);

        if (!document.RootElement.TryGetProperty("angularCompilerOptions", out JsonElement angular))
        {
            return true;
        }

        return angular.TryGetProperty("extendedDiagnostics", out JsonElement diagnostics)
            && diagnostics.TryGetProperty("defaultCategory", out JsonElement category)
            && category.GetString() == "error"
            && (!diagnostics.TryGetProperty("checks", out JsonElement checks)
                || checks.EnumerateObject().All(check => check.Value.GetString() == "error"));
    }

    [GeneratedRegex(
        @"eslint-disable|stylelint-disable|@ts-(?:ignore|expect-error|nocheck)\b|\b(?:describe|it|test)\.(?:skip|only|todo)\b|(?<![\w.])x(?:it|describe)\(")]
    private static partial Regex Silence();
}
