using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Haversack.Architecture.Tests.Fixtures;
using Shouldly;
using Xunit;

namespace Haversack.Architecture.Tests.Rules;

public sealed class CoverageSettingsTests
{
    private static readonly string _path = Path.Combine(
        ProjectReferenceGraph.RepositoryRoot, "coverage.runsettings");

    [Fact]
    public void AnAsyncMethodsBody_IsMeasured()
    {
        Type stateMachine = StateMachineOf(nameof(AwaitsOnce));

        ExcludingAttributes(stateMachine, ExcludePatterns("Attribute")).ShouldBeEmpty(
            "the compiler moves an async method's whole body into a state machine type and marks "
            + "that type with these attributes; excluding one of them drops every async body from "
            + "the coverage report, so a file whose code is all async is never measured at all. "
            + "Remove the attribute's pattern from the Exclude/Attribute list of coverage.runsettings.");
    }

    [Fact]
    public void TheCheck_IsSensitive_AndSeesAnExcludedStateMachineAttribute()
    {
        Type stateMachine = StateMachineOf(nameof(AwaitsOnce));

        ExcludingAttributes(stateMachine, ["^System\\.Runtime\\.CompilerServices\\.CompilerGeneratedAttribute$"])
            .ShouldBe(["System.Runtime.CompilerServices.CompilerGeneratedAttribute"]);
        ExcludingAttributes(stateMachine, ["^Some\\.Other\\.Attribute$"]).ShouldBeEmpty();
        ExcludingAttributes(stateMachine, []).ShouldBeEmpty();

        var settings = XDocument.Parse(
            "<RunSettings><Exclude><Attribute>A</Attribute></Exclude><Include><Attribute>B</Attribute></Include></RunSettings>");

        ExcludePatternsIn(settings, "Attribute").ShouldBe(["A"]);
    }

    [Theory]
    [InlineData("/home/runner/work/_temp/generated/src/Domain/P.Domain/Things/Thing.cs")]
    [InlineData("/srv/Migrations/obj/Generated/checkout/src/Application/P.Application/Features/Things/Thing.cs")]
    [InlineData(@"C:\Users\me\Generated\Migrations\src\Infrastructure\P.Infrastructure.Persistence\Things\ThingStore.cs")]
    public void ASourceOfTheProject_IsMeasured_WhateverTheFoldersItIsCheckedOutUnder(string source)
    {
        ExcludingSources(source, ExcludePatterns("Source")).ShouldBeEmpty(
            "the collector matches a source's full path without case, so a pattern on a bare folder name such as "
            + "Generated, Migrations or obj also matches a folder the project sits in, and leaves every file out of "
            + "the report. Anchor the pattern below the project in the Exclude/Source list of coverage.runsettings.");
    }

    [Theory]
    [InlineData("/home/me/app/src/Presentation/P.Presentation.Client/Generated/Models/LoginRequest.cs")]
    [InlineData("/home/me/app/src/Infrastructure/P.Infrastructure.Auth/Migrations/20261103_InitialCreate.cs")]
    [InlineData("/home/me/app/src/Application/P.Application/obj/Release/net10.0/Mediator.g.cs")]
    [InlineData(@"C:\app\src\Presentation\P.Desktop\obj\Debug\net10.0-windows\App.g.cs")]
    public void TheCodeAToolWrote_IsLeftOut(string source)
    {
        ExcludingSources(source, ExcludePatterns("Source")).ShouldNotBeEmpty(
            "this file is written by a tool, which coverage.runsettings leaves out of the report.");
    }

    [Theory]
    [InlineData("/home/me/.local/share/dotnet/runfile/pm-0a1b2c/bin/debug/pm.dll")]
    [InlineData(@"C:\Users\me\AppData\Local\Temp\dotnet\runfile\check-change-3d4e\bin\debug\check-change.dll")]
    public void ACommandOfTools_IsLeftOut(string module)
    {
        ExcludingModules(module, ExcludePatterns("ModulePath")).ShouldNotBeEmpty(
            "a command under tools/ is a developer tool, not the product: dotnet run builds it under its runfile folder, "
            + "and its logic is measured nowhere but tested inside tests/Tools, so a process test that runs it would "
            + "count its lines as uncovered.");
    }

    [Theory]
    [InlineData("/home/me/dotnet/runfile/src/Presentation/H.Api/bin/Debug/net10.0/Haversack.Api.dll")]
    [InlineData("/home/runner/work/haversack/haversack/tests/Tools/H.Tools.Tests/bin/Debug/net10.0/Haversack.Application.dll")]
    [InlineData(@"C:\app\src\Domain\H.Domain\bin\Release\net10.0\Haversack.Domain.dll")]
    public void AModuleOfTheProduct_IsMeasured(string module)
    {
        ExcludingModules(module, ExcludePatterns("ModulePath")).ShouldBeEmpty(
            "this module ships with the product; only test assemblies and the commands of tools/ are left out.");
    }

    private static string[] ExcludingModules(string module, IEnumerable<string> patterns) =>
        [.. patterns.Where(pattern => Regex.IsMatch(module, pattern, RegexOptions.IgnoreCase, TimeSpan.FromSeconds(5)))];

    private static string[] ExcludingSources(string source, IEnumerable<string> patterns) =>
        [.. patterns.Where(pattern => Regex.IsMatch(source, pattern, RegexOptions.IgnoreCase, TimeSpan.FromSeconds(5)))];

    private static string[] ExcludingAttributes(Type stateMachine, IEnumerable<string> patterns) =>
        [.. stateMachine
            .GetCustomAttributesData()
            .Select(attribute => attribute.AttributeType.FullName ?? attribute.AttributeType.Name)
            .Where(attribute => patterns.Any(pattern => Regex.IsMatch(attribute, pattern, RegexOptions.None, TimeSpan.FromSeconds(5))))];

    private static async Task AwaitsOnce() => await Task.Yield();

    private static Type StateMachineOf(string method) =>
        typeof(CoverageSettingsTests)
            .GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static)!
            .GetCustomAttribute<AsyncStateMachineAttribute>()!
            .StateMachineType;

    private static List<string> ExcludePatterns(string element) => ExcludePatternsIn(XDocument.Load(_path), element);

    private static List<string> ExcludePatternsIn(XDocument document, string element) =>
        [.. document
            .Descendants(element)
            .Where(filter => filter.Parent?.Name.LocalName == "Exclude")
            .Select(filter => filter.Value.Trim())];
}
