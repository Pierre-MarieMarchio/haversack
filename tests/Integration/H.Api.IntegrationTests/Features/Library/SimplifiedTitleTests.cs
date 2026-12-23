using Haversack.Api.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace Haversack.Api.IntegrationTests.Features.Library;

public sealed class SimplifiedTitleTests(ApiFixture fixture) : IntegrationTestBase(fixture)
{
    // The same examples as docs/features/recherche/domaine.md.
    public static TheoryData<string, string> Examples => new()
    {
        { "For\u00EAt", "foret" },
        { "Fore\u0302t", "foret" },
        { "\u0152uvre du C\u0153ur", "oeuvre du coeur" },
        { "\u00C6ther \u00E6", "aether ae" },
        { "\u00D8re f\u00F8r", "ore for" },
        { "Stra\u00DFe STRA\u1E9EE", "strasse strasse" },
        { "\u0141\u00F3d\u017A \u0142uk", "lodz luk" },
        { "\u0110ur\u0111evac", "durdevac" },
        { "\u00D0 \u00F3\u00F0inn", "d odinn" },
        { "\u00DE\u00F3r \u00FE", "thor th" },
        { "\u0126a\u0127", "hah" },
        { "\u0166a\u0167", "tat" },
        { "D\u0130YARBAKIR", "diyarbakir" },
        { "Diyarbak\u0131r", "diyarbakir" },
        { "ΟΔΥΣΣΕΎΣ", "οδυσσευσ" },
        { "Οδυσσεύς", "οδυσσευσ" },
        { "L\u2019auberge", "l'auberge" },
        { "\u2018Varek\u2019", "'varek'" },
        { "10\u00A0%", "10 %" },
        { "10\u202F%", "10 %" },
        { " \u00A0Alpha\u202F ", "alpha" },
        { "\u2116 3", "no 3" },
        { "a\u0300\u036Fb", "ab" },
        { "a\u1AB0\u1AFFb", "ab" },
        { "a\u1DC0\u1DFFb", "ab" },
        { "a\u20D0\u20FFb", "ab" },
        { "a\uFE20\uFE2Fb", "ab" },
        { "Dra\u00ADkon", "drakon" },
        { "Dra\u200B\u200Fkon", "drakon" },
        { "Dra\u202A\u202Ekon", "drakon" },
        { "Dra\u2060kon", "drakon" },
        { "Dra\u2066\u2069kon", "drakon" },
        { "Dra\uFE00\uFE0Fkon", "drakon" },
        { "\uFEFFDrakon", "drakon" },
        { "\u0401\u043B\u043A\u0430", "елка" },
        { "\u0439", "и" },
        { "\u0643\u064E\u062A\u064E\u0628\u064E", "\u0643\u064E\u062A\u064E\u0628\u064E" },
        { "\u05D3\u05B8\u05D2", "\u05D3\u05B8\u05D2" },
        { "\u304C", "\u304B\u3099" },
        { "\u304B", "\u304B" },
        { "\u0301", "" },
        { "\u00A8", "" },
        { "\u00AD", "" },
        { "\u200B", "" },
    };

    [Theory]
    [MemberData(nameof(Examples))]
    public async Task ATitle_IsSimplifiedForComparison(string title, string expected)
    {
        var simplified = await Database.QueryAsync(
            $"SELECT library.simplify_title('{title.Replace("'", "''", StringComparison.Ordinal)}')",
            TestToken);

        simplified.ShouldBe([expected]);
    }
}
