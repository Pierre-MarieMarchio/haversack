using System.Text.Json;
using System.Text.RegularExpressions;
using Haversack.Architecture.Tests.Fixtures;
using Shouldly;
using Xunit;

namespace Haversack.Architecture.Tests.Rules;

/// <summary>
/// Holds the layout of the web workspace that <c>docs/architecture/front.md</c> states. ESLint reads one file at a
/// time, so what depends on the neighbours of a file is read here. Paths are relative to <c>src/Web</c>.
/// </summary>
public sealed partial class FrontLayoutTests
{
    private const int _sourceFilesPerFolder = 8;

    private const string _page = "docs/architecture/front.md, under « Les dossiers »";

    private static readonly string[] _apps = ["apps/App/", "apps/Landing/"];

    private static readonly string[] _appsAndUi = [.. _apps, "packages/ui/"];

    private static readonly Dictionary<string, Zone> _zones = new(StringComparer.Ordinal)
    {
        ["core"] = new(HoldsFlatFiles: false, ["stores", "ports", "guards", "services", "rules", "models", "online", "local"]),
        ["shared"] = new(HoldsFlatFiles: true, ["components", "directives", "services", "stores", "ports", "rules", "models"]),
        ["features"] = new(HoldsFlatFiles: false, ["components", "directives", "stores", "ports", "rules", "models", "online", "local"]),
        ["pages"] = new(HoldsFlatFiles: true, ["components"]),
    };

    private static readonly Dictionary<string, string> _suffixes = new(StringComparer.Ordinal)
    {
        ["stores"] = "store",
        ["ports"] = "port",
        ["guards"] = "guard",
        ["rules"] = "rules",
        ["models"] = "model",
    };

    private static string Workspace => Path.Combine(ProjectReferenceGraph.RepositoryRoot, "src", "Web");

    [Fact]
    public void AComponent_SitsInAFolderOfItsName_AloneAndUnderNoOther() =>
        MisplacedComponents(ReadTheFront(SourceOfTheFront(), _appsAndUi)).ShouldBeEmpty(
            "Give each component its own file in a folder of its name, next to the others, never under one and in no role "
            + $"folder but components, as in <zone>/<subject>/components/<name>/<name>.ts: {_page}.");

    [Fact]
    public void TheFolders_UnderSrcApp_AreZonesSubjectsAndRoles() =>
        FilesOutOfPlace(ReadTheFront(UnderSrcApp(), _apps)).ShouldBeEmpty(
            "Move each file under <zone>/<subject>/<role>/, the zone being core, shared, features or pages and the role one "
            + "its zone allows; only a small brick of shared and a screen of pages keep files beside their folders, and src/app "
            + $"itself keeps app.* and development.routes.ts: {_page}.");

    [Fact]
    public void AFile_UnderASuffixedFolder_CarriesItsSuffix() =>
        FilesWithoutTheirSuffix(ReadTheFront(UnderSrcApp(), _apps)).ShouldBeEmpty(
            "Name each file after the role folder it sits in, as <name>.store.ts, <name>.port.ts, <name>.guard.ts, "
            + $"<name>.rules.ts or <name>.model.ts, or move it to the folder of what it is: {_page}.");

    [Fact]
    public void AFolder_HoldsEightSourceFilesAtMost() =>
        CrowdedFolders(ReadTheFront(SourceOfTheFront(), _appsAndUi)).ShouldBeEmpty(
            $"A folder holds {_sourceFilesPerFolder} source files at most, specs aside: move some into a sub-folder "
            + $"per topic: {_page}.");

    [Fact]
    public void AnApp_HasNoIndex() =>
        Indexes(ReadTheFront(InAnApp(), _apps)).ShouldBeEmpty(
            $"An app has no index.ts: import each file by its own name, and remove the index: {_page}.");

    [Fact]
    public void AGeneratedGuard_IsNamedWithADot() =>
        WorkspacesNamingGuardsOtherwise(ReadTheFront(AngularWorkspace(), _apps)).ShouldBeEmpty(
            "ng generate would write <name>-guard.ts: set typeSeparator to \".\" for @schematics/angular:guard under "
            + $"the schematics of the project, so that it writes <name>.guard.ts: {_page}.");

    [Fact]
    public void TheTableOfThePage_AllowsInEachZoneTheRolesTheRuleAllows()
    {
        string page = File.ReadAllText(Path.Combine(ProjectReferenceGraph.RepositoryRoot, "docs", "architecture", "front.md"));

        Described(ReadZoneTable(page)).ShouldBe(
            Described(_zones.Select(zone => (zone.Key, zone.Value.Roles))),
            $"The table of the zones and this rule give each zone the same role folders: change the one that is wrong, {_page}.");
    }

    [Fact]
    public void TheComponentRule_RefusesAComponentThatSharesAFileOrAFolder()
    {
        const string component = "@Component({ selector: 'app-x', template: '' })\nexport class X {}\n";
        SourceFile[] tree =
        [
            new("apps/App/src/app/app.ts", component),
            new("apps/App/src/app/pages/home/home.ts", component),
            new("apps/App/src/app/pages/home/components/hero/hero.ts", component),
            new("apps/App/src/app/pages/home/components/hero/title/title.ts", component),
            new("apps/App/src/app/features/library/components/list/list.ts", component),
            new("apps/App/src/app/features/library/components/list/list.spec.ts", component + component),
            new("apps/App/src/app/features/library/components/list/row/row.ts", component),
            new("apps/App/src/app/features/library/components/app/app.ts", component),
            new("apps/App/src/app/features/library/components/app/menu/menu.ts", component),
            new("apps/App/src/app/pages/home/components/hero/components/title/title.ts", component),
            new("apps/App/src/app/pages/home/components/topic/card/card.ts", component),
            new("apps/App/src/app/pages/profile/components/card/card.ts", component),
            new("apps/App/src/app/pages/profile/components/card/components/chip/chip.ts", component),
            new("apps/App/src/app/shared/signed-frame/frame.ts", component),
            new("apps/App/src/app/shared/frame/frame.ts", component),
            new("apps/App/src/app/core/session/services/badge/badge.ts", component),
            new("apps/App/src/app/features/library/stores/badge/badge.ts", component),
            new("packages/ui/src/field/field-control.ts", component),
            new("packages/ui/src/pair/pair.ts", component + component),
        ];

        MisplacedComponents(tree).ShouldBe(
            [
                "apps/App/src/app/pages/home/components/hero/title/title.ts",
                "apps/App/src/app/features/library/components/list/row/row.ts",
                "apps/App/src/app/features/library/components/app/menu/menu.ts",
                "apps/App/src/app/pages/home/components/hero/components/title/title.ts",
                "apps/App/src/app/pages/home/components/topic/card/card.ts",
                "apps/App/src/app/pages/profile/components/card/components/chip/chip.ts",
                "apps/App/src/app/shared/signed-frame/frame.ts",
                "apps/App/src/app/core/session/services/badge/badge.ts",
                "apps/App/src/app/features/library/stores/badge/badge.ts",
                "packages/ui/src/field/field-control.ts",
                "packages/ui/src/pair/pair.ts",
            ],
            ignoreOrder: true);
    }

    [Fact]
    public void TheFolderRule_RefusesWhatNoZoneHolds() =>
        FilesOutOfPlace(FilesAt(
            "apps/App/src/app/app.routes.ts",
            "apps/App/src/app/app.config.server.ts",
            "apps/App/src/app/app.html",
            "apps/App/src/app/development.routes.ts",
            "apps/App/src/app/library.store.ts",
            "apps/App/src/app/signed-in.guard.ts",
            "apps/App/src/dev/ui-page/ui-page.ts",
            "apps/App/src/app/utils/dates.ts",
            "apps/App/src/app/utils/dates/format.ts",
            "apps/App/src/app/data/library/stores/x.store.ts",
            "apps/App/src/app/core/x.ts",
            "apps/App/src/app/core/session/session.store.ts",
            "apps/App/src/app/core/session/components/badge/badge.ts",
            "apps/App/src/app/core/session/online/fake/fake-session.ts",
            "apps/App/src/app/features/library/library.store.ts",
            "apps/App/src/app/features/library/helpers/format.ts",
            "apps/App/src/app/features/library/stores/search/results.store.ts",
            "apps/App/src/app/shared/frame/frame.ts",
            "apps/App/src/app/shared/list/components/list/list.ts",
            "apps/App/src/app/pages/home/home.ts")).ShouldBe(
            [
                "apps/App/src/app/library.store.ts",
                "apps/App/src/app/signed-in.guard.ts",
                "apps/App/src/app/utils/dates.ts",
                "apps/App/src/app/utils/dates/format.ts",
                "apps/App/src/app/data/library/stores/x.store.ts",
                "apps/App/src/app/core/x.ts",
                "apps/App/src/app/core/session/session.store.ts",
                "apps/App/src/app/core/session/components/badge/badge.ts",
                "apps/App/src/app/features/library/library.store.ts",
                "apps/App/src/app/features/library/helpers/format.ts",
            ],
            ignoreOrder: true);

    [Theory]
    [InlineData("core", new[] { "components", "directives", "utils" })]
    [InlineData("shared", new[] { "guards", "online", "local", "utils" })]
    [InlineData("features", new[] { "guards", "services", "utils" })]
    [InlineData("pages", new[] { "directives", "stores", "ports", "guards", "services", "rules", "models", "online", "local", "utils" })]
    public void TheFolderRule_RefusesTheRolesAZoneDoesNotAllow(string zone, string[] refused)
    {
        string[] roles = ["components", "directives", "stores", "ports", "guards", "services", "rules", "models", "online", "local", "utils"];
        string Under(string role) => $"apps/App/src/app/{zone}/x/{role}/x.ts";

        FilesOutOfPlace(FilesAt(roles.Select(Under))).ShouldBe(refused.Select(Under), ignoreOrder: true);
    }

    [Fact]
    public void TheSuffixRule_RefusesAFileThatDoesNotSayItsRole() =>
        FilesWithoutTheirSuffix(FilesAt(
            "apps/App/src/app/core/session/stores/session.ts",
            "apps/App/src/app/core/session/stores/session.store.ts",
            "apps/App/src/app/core/session/stores/session.store.spec.ts",
            "apps/App/src/app/core/session/ports/session-port.ts",
            "apps/App/src/app/core/session/ports/session.port.ts",
            "apps/App/src/app/core/session/guards/signed-in-guard.ts",
            "apps/App/src/app/core/session/guards/signed-in.guard.ts",
            "apps/App/src/app/features/library/rules/deletion.ts",
            "apps/App/src/app/features/library/rules/deletion.rules.ts",
            "apps/App/src/app/features/library/models/book.ts",
            "apps/App/src/app/features/library/models/book.model.ts",
            "apps/App/src/app/features/library/stores/search/results.ts",
            "apps/App/src/app/features/library/directives/focus.ts",
            "apps/App/src/app/features/rules/components/dice/dice.ts")).ShouldBe(
            [
                "apps/App/src/app/core/session/stores/session.ts",
                "apps/App/src/app/core/session/ports/session-port.ts",
                "apps/App/src/app/core/session/guards/signed-in-guard.ts",
                "apps/App/src/app/features/library/rules/deletion.ts",
                "apps/App/src/app/features/library/models/book.ts",
                "apps/App/src/app/features/library/stores/search/results.ts",
            ],
            ignoreOrder: true);

    [Fact]
    public void TheSizeRule_CountsSourceFilesAndNotTheirSpecs()
    {
        string[] tree =
        [
            .. Enumerable.Range(1, 9).Select(number => $"apps/App/src/app/features/library/stores/s{number}.store.ts"),
            .. Enumerable.Range(1, 8).Select(number => $"apps/App/src/app/features/search/stores/s{number}.store.ts"),
            .. Enumerable.Range(1, 8).Select(number => $"apps/App/src/app/features/search/stores/s{number}.store.spec.ts"),
            .. Enumerable.Range(1, 9).Select(number => $"packages/ui/src/menu/m{number}.ts"),
        ];

        CrowdedFolders(FilesAt(tree)).ShouldBe(["apps/App/src/app/features/library/stores", "packages/ui/src/menu"], ignoreOrder: true);
    }

    [Fact]
    public void TheIndexRule_RefusesAnIndexInAnAppOnly()
    {
        string[] inApps =
        [
            "apps/App/src/app/features/library/index.ts",
            "apps/App/src/app/core/index.ts",
            "apps/Landing/src/index.ts",
        ];

        Indexes(FilesAt([.. inApps, "packages/ui/src/index.ts"])).ShouldBe(inApps, ignoreOrder: true);
    }

    [Fact]
    public void TheGuardRule_RefusesAWorkspaceWithoutTheSeparator()
    {
        const string dotted = """{ "schematics": { "@schematics/angular:guard": { "typeSeparator": "." } } }""";
        SourceFile[] tree =
        [
            new("apps/Empty/angular.json", """{ "projects": { "app": { "schematics": {} } } }"""),
            new("apps/Bare/angular.json", """{ "projects": { "app": {} } }"""),
            new(
                "apps/Dashed/angular.json",
                """{ "projects": { "app": { "schematics": { "@schematics/angular:guard": { "typeSeparator": "-" } } } } }"""),
            new("apps/Half/angular.json", $$"""{ "projects": { "app": {{dotted}}, "other": {} } }"""),
            new("apps/Dotted/angular.json", $$"""{ "projects": { "app": {{dotted}} } }"""),
            new("apps/Commented/angular.json", $$"""{ /* a comment */ "projects": { "app": {{dotted}}, }, }"""),
        ];

        WorkspacesNamingGuardsOtherwise(tree).ShouldBe(
            ["apps/Empty/angular.json", "apps/Bare/angular.json", "apps/Dashed/angular.json", "apps/Half/angular.json"],
            ignoreOrder: true);
    }

    private static SourceFile[] FilesAt(params IEnumerable<string> paths) => [.. paths.Select(path => new SourceFile(path, string.Empty))];

    private static SourceFile[] ReadTheFront(Regex concerned, string[] expectedRoots)
    {
        string[] projects = [.. Directory.EnumerateDirectories(Path.Combine(Workspace, "apps")), Path.Combine(Workspace, "packages", "ui")];
        SourceFile[] read =
        [
            .. projects.Select(project => Path.Combine(project, "src"))
                .Where(Directory.Exists)
                .SelectMany(sources => Directory.EnumerateFiles(sources, "*", SearchOption.AllDirectories))
                .Concat(projects.SelectMany(project => Directory.EnumerateFiles(project, "angular.json")))
                .Select(file => (file, path: RepositoryTree.Relative(Workspace, file)))
                .Where(found => concerned.IsMatch(found.path))
                .Select(found => new SourceFile(found.path, File.ReadAllText(found.file))),
        ];

        foreach (string root in expectedRoots)
        {
            read.ShouldContain(
                file => file.Path.StartsWith(root, StringComparison.Ordinal),
                $"No file of src/Web/{root} was read, and a rule that reads nothing passes for the wrong reason.");
        }

        return read;
    }

    private static (string Zone, string[] Roles)[] ReadZoneTable(string page)
    {
        string[] lines = [.. page.ReplaceLineEndings("\n").Split('\n')];
        int header = Array.FindIndex(lines, line => line.StartsWith('|') && Cells(line) is ["Zone", .., "Dossiers de rôle permis", _]);
        header.ShouldBeGreaterThanOrEqualTo(0, "docs/architecture/front.md has no table of the zones with the column Dossiers de rôle permis.");

        // The row of the ui package opens with words: it is not a zone of an app.
        return [.. lines.Skip(header + 2).TakeWhile(line => line.StartsWith('|')).Select(Cells)
            .Where(cells => cells[0].StartsWith('`'))
            .Select(cells => (cells[0].Trim('`'), BacktickedName().Matches(cells[^2]).Select(name => name.Groups["name"].Value).ToArray()))];
    }

    private static string[] Cells(string row) => [.. row.Trim().Trim('|').Split('|').Select(cell => cell.Trim())];

    private static string[] Described(IEnumerable<(string Zone, string[] Roles)> zones) =>
        [.. zones.Select(zone => $"{zone.Zone}: {string.Join(", ", zone.Roles.Order(StringComparer.Ordinal))}").Order(StringComparer.Ordinal)];

    private static IEnumerable<string> MisplacedComponents(IEnumerable<SourceFile> files)
    {
        Dictionary<string, int> components = files
            .Where(file => SourceOfTheFront().IsMatch(file.Path))
            .Select(file => (file.Path, Count: ComponentDecorator().Count(file.Content)))
            .Where(file => file.Count > 0)
            .ToDictionary(file => file.Path, file => file.Count, StringComparer.Ordinal);

        return components
            .Where(component => component.Value > 1
                || !IsInAFolderOfItsName(component.Key)
                || IsInARoleFolderOtherThanComponents(component.Key)
                || components.Keys.Any(other => IsNestedUnder(component.Key, other)))
            .Select(component => component.Key);
    }

    private static bool IsInAFolderOfItsName(string path) =>
        FolderOf(path).EndsWith($"/{Path.GetFileNameWithoutExtension(path)}", StringComparison.Ordinal);

    private static bool IsNestedUnder(string component, string other) =>
        FolderOf(component).StartsWith($"{FolderOf(other)}/", StringComparison.Ordinal)
        && !RootComponent().IsMatch(other)
        && !(Screen().IsMatch(other) && FolderOf(FolderOf(component)) == $"{FolderOf(other)}/components");

    private static bool IsInARoleFolderOtherThanComponents(string path) =>
        UnderSrcApp().Match(path) is { Success: true } match
        && match.Groups["inside"].Value.Split('/') is [_, _, var role, _, ..]
        && role != "components";

    private static string FolderOf(string path) => path[..path.LastIndexOf('/')];

    private static IEnumerable<string> FilesOutOfPlace(IEnumerable<SourceFile> files) =>
        files.Select(file => file.Path)
            .Where(path => UnderSrcApp().Match(path) is { Success: true } match && !HasAPlace(match.Groups["inside"].Value.Split('/')));

    private static bool HasAPlace(string[] parts) => parts switch
    {
        [var name] => name.StartsWith("app.", StringComparison.Ordinal) || name == "development.routes.ts",
        [var zone, _, _] => _zones.TryGetValue(zone, out Zone? held) && held.HoldsFlatFiles,
        [var zone, _, var role, ..] => _zones.TryGetValue(zone, out Zone? held) && held.Roles.Contains(role),
        _ => false,
    };

    private static IEnumerable<string> FilesWithoutTheirSuffix(IEnumerable<SourceFile> files) =>
        files.Select(file => file.Path)
            .Where(path => UnderSrcApp().Match(path) is { Success: true } match && LacksItsSuffix(match.Groups["inside"].Value.Split('/')));

    // The role folder is the third part: a subject may bear the name of one, as features/rules would.
    private static bool LacksItsSuffix(string[] parts) =>
        parts is [_, _, var role, .., var name]
        && name.EndsWith(".ts", StringComparison.Ordinal)
        && _suffixes.TryGetValue(role, out string? suffix)
        && !name.EndsWith($".{suffix}.ts", StringComparison.Ordinal)
        && !name.EndsWith($".{suffix}.spec.ts", StringComparison.Ordinal);

    private static IEnumerable<string> CrowdedFolders(IEnumerable<SourceFile> files) =>
        files.Where(file => SourceOfTheFront().IsMatch(file.Path))
            .GroupBy(file => FolderOf(file.Path), StringComparer.Ordinal)
            .Where(folder => folder.Count() > _sourceFilesPerFolder)
            .Select(folder => folder.Key);

    private static IEnumerable<string> Indexes(IEnumerable<SourceFile> files) =>
        files.Select(file => file.Path)
            .Where(path => InAnApp().IsMatch(path) && path.EndsWith("/index.ts", StringComparison.Ordinal));

    private static IEnumerable<string> WorkspacesNamingGuardsOtherwise(IEnumerable<SourceFile> files) =>
        files.Where(file => AngularWorkspace().IsMatch(file.Path) && !NamesGuardsWithADot(file.Content))
            .Select(file => file.Path);

    private static bool NamesGuardsWithADot(string angularJson)
    {
        using JsonDocument document = JsonDocument.Parse(angularJson, CommentedJson.Options);

        return document.RootElement.GetProperty("projects").EnumerateObject().All(project =>
            project.Value.TryGetProperty("schematics", out JsonElement schematics)
            && schematics.TryGetProperty("@schematics/angular:guard", out JsonElement guard)
            && guard.TryGetProperty("typeSeparator", out JsonElement separator)
            && separator.GetString() == ".");
    }

    [GeneratedRegex(@"^(?:apps/[^/]+|packages/ui)/src/.+(?<!\.spec)\.ts$")]
    private static partial Regex SourceOfTheFront();

    [GeneratedRegex(@"^apps/[^/]+/src/")]
    private static partial Regex InAnApp();

    [GeneratedRegex(@"^apps/[^/]+/src/app/(?<inside>.+)$")]
    private static partial Regex UnderSrcApp();

    [GeneratedRegex(@"^apps/[^/]+/angular\.json$")]
    private static partial Regex AngularWorkspace();

    [GeneratedRegex(@"^apps/[^/]+/src/app/app\.ts$")]
    private static partial Regex RootComponent();

    [GeneratedRegex(@"^apps/[^/]+/src/app/pages/[^/]+/[^/]+\.ts$")]
    private static partial Regex Screen();

    [GeneratedRegex(@"^\s*@Component\s*\(", RegexOptions.Multiline)]
    private static partial Regex ComponentDecorator();

    [GeneratedRegex(@"`(?<name>\w+)`")]
    private static partial Regex BacktickedName();

    private sealed record SourceFile(string Path, string Content);

    private sealed record Zone(bool HoldsFlatFiles, string[] Roles);
}
