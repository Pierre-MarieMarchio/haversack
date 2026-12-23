using System.Reflection;
using Haversack.Architecture.Tests.Composition.Probes.Shapes.Counter.Ports.CounterQueries;
using Haversack.Architecture.Tests.Composition.Probes.Shapes.Counter.Services;
using Haversack.Architecture.Tests.Composition.Probes.Shapes.Lookup.Services;
using Haversack.Architecture.Tests.Composition.Probes.Shapes.Lookup.UseCases;
using Haversack.Architecture.Tests.Fixtures;
using NetArchTest.Rules;
using Shouldly;
using Xunit;

namespace Haversack.Architecture.Tests.Rules;

public sealed class FeatureIsolationTests
{
    private const string _applicationFeatures = "Haversack.Application.Features";
    private const string _applicationCoreFeatures = "Haversack.Application.Core.Features";
    private const string _persistenceFeatures = "Haversack.Infrastructure.Persistence.Features";
    private const string _domainFeatures = "Haversack.Domain.Features";
    private const string _authApplicationFeatures = "Haversack.Application.Auth.Features";
    private const string _authInfrastructureFeatures = "Haversack.Infrastructure.Auth.Features";
    private const string _authApplicationCommon = "Haversack.Application.Auth.Common";
    private const int _authFeaturesAtLeast = 2;
    private const int _businessFeaturesAtLeast = 0;

    private const string _portsSegment = "Ports";

    private const string _eventsSegment = "Events";

    private const string _probeShapes = "Haversack.Architecture.Tests.Composition.Probes.Shapes";

    [Fact]
    public void AFeatureOfTheApplicationProject_ReachesAnotherOnlyThroughItsPortsAndEvents()
    {
        var offenders = Violations(
            ArchitectureAssemblies.Application,
            _applicationFeatures,
            FeaturesIn(ArchitectureAssemblies.Application, _applicationFeatures),
            ForeignInternals,
            _businessFeaturesAtLeast);

        offenders.ShouldBeEmpty(Because("application"));
    }

    [Fact]
    public void AFeatureOfThePersistenceProject_ReachesAnotherOnlyThroughItsPortsAndEvents()
    {
        var offenders = Violations(
            ArchitectureAssemblies.Persistence,
            _persistenceFeatures,
            FeaturesIn(ArchitectureAssemblies.Persistence, _persistenceFeatures),
            ForeignInternals,
            _businessFeaturesAtLeast);

        offenders.ShouldBeEmpty(Because("persistence"));
    }

    [Fact]
    public void AFeatureOfTheAuthApplicationProject_ReachesAnotherOnlyThroughItsPorts()
    {
        var offenders = Violations(
            ArchitectureAssemblies.ApplicationAuth,
            _authApplicationFeatures,
            AuthFeatures(),
            ForeignAuthInternals,
            _authFeaturesAtLeast);

        offenders.ShouldBeEmpty(Because("authentication application"));
    }

    [Fact]
    public void AFeatureOfTheAuthInfrastructureProject_ReachesAnotherOnlyThroughItsPorts()
    {
        var offenders = Violations(
            ArchitectureAssemblies.IdentityInfrastructure,
            _authInfrastructureFeatures,
            AuthFeatures(),
            ForeignAuthInternals,
            _authFeaturesAtLeast);

        offenders.ShouldBeEmpty(Because("authentication infrastructure"));
    }

    [Fact]
    public void TheAuthApplicationCommonFolder_ReachesAFeatureOnlyThroughItsPorts()
    {
        var subjects = Types.InAssembly(ArchitectureAssemblies.ApplicationAuth)
            .That()
            .ResideInNamespaceStartingWith($"{_authApplicationCommon}.");

        RuleAssertions.RequireTypes(subjects, $"a type under '{_authApplicationCommon}'");

        string[] forbidden = [.. AuthFeatures().SelectMany(ForeignAuthInternals)];

        var offenders = subjects
            .ShouldNot()
            .HaveDependencyOnAny(forbidden)
            .GetResult()
            .FailingTypeNames ?? [];

        offenders.ShouldBeEmpty(
            "Common/ of the authentication application holds the rules the auth features share, and "
            + "it sees a feature the way another feature does: through its Ports and nothing else. A "
            + "Common type that names a feature's use cases, model or errors is a back door around the "
            + "isolation of the features that call it.");
    }

    [Fact]
    public void EveryFeature_IsASubjectInBothProjects()
    {
        var domain = FeaturesIn(ArchitectureAssemblies.Domain, _domainFeatures);
        var application = FeaturesIn(ArchitectureAssemblies.Application, _applicationFeatures);
        var persistence = FeaturesIn(ArchitectureAssemblies.Persistence, _persistenceFeatures);

        domain.Count.ShouldBeGreaterThanOrEqualTo(
            1,
            "Fewer features were found in the domain project than this template holds, so the rules "
            + "in this class would be read over a population that is not the real one.");

        application
            .Except(persistence, StringComparer.Ordinal)
            .Intersect(domain, StringComparer.Ordinal)
            .ShouldBeEmpty("A feature of the domain has no persistence folder, so it is not a subject.");

        persistence
            .Except(application, StringComparer.Ordinal)
            .Except(FeaturesIn(ArchitectureAssemblies.ApplicationCore, _applicationCoreFeatures), StringComparer.Ordinal)
            .ShouldBeEmpty(
                "A feature has persistence code but no application folder, neither in the application project nor "
                + "in the application core, so it is not a subject.");

        domain
            .Except(application, StringComparer.Ordinal)
            .ShouldBeEmpty("A feature of the domain is absent from the application project, so it is not a subject.");
    }

    [Fact]
    public void AFeatureWithoutADomainFolder_IsAServiceOverPorts()
    {
        var withoutDomain = FeaturesIn(ArchitectureAssemblies.Application, _applicationFeatures)
            .Except(FeaturesIn(ArchitectureAssemblies.Domain, _domainFeatures), StringComparer.Ordinal);
        var stored = FeaturesIn(ArchitectureAssemblies.Persistence, _persistenceFeatures);

        string[] offenders =
        [
            .. withoutDomain.SelectMany(feature => DefectsWithoutADomain(
                _applicationFeatures,
                feature,
                [.. ArchitectureAssemblies.Application.GetTypes().Where(type =>
                    type.Namespace?.StartsWith($"{_applicationFeatures}.{feature}.", StringComparison.Ordinal) == true)],
                stored.Contains(feature, StringComparer.Ordinal))),
        ];

        offenders.ShouldBeEmpty(
            "A feature may omit its domain folder only while it is a service over ports: no rules protect a "
            + "state, so there is no aggregate to hold and no use case to split the service into. It reads and "
            + "writes its own storage through ports it declares, or, storing nothing, it reads another "
            + "feature through that feature's Queries port.");
    }

    [Fact]
    public void TheRuleOnFeaturesWithoutADomain_IsSensitive_AndRefusesEachShapeItForbids()
    {
        Type[] storingNothing = [typeof(LookupService)];
        Type[] storingItsOwn = [typeof(CounterService), typeof(ICounterQueries)];

        DefectsWithoutADomain(_probeShapes, "Lookup", storingNothing, isStored: false).ShouldBeEmpty();
        DefectsWithoutADomain(_probeShapes, "Counter", storingItsOwn, isStored: true).ShouldBeEmpty();

        DefectsWithoutADomain(_probeShapes, "Counter", storingItsOwn, isStored: false)
            .ShouldBe(["Counter: has no domain folder, stores nothing and takes no Queries port of another feature"]);
        DefectsWithoutADomain(_probeShapes, "Lookup", [typeof(StoreReaderService)], isStored: false)
            .ShouldBe(["Lookup: has no domain folder, stores nothing and takes no Queries port of another feature"]);
        DefectsWithoutADomain(_probeShapes, "Lookup", storingNothing, isStored: true)
            .ShouldBe(["Lookup: has no domain folder and declares no Store or Queries port for its storage"]);
        DefectsWithoutADomain(_probeShapes, "Lookup", [.. storingNothing, typeof(LookupHandler)], isStored: false)
            .ShouldBe(["Lookup: has no domain folder and still declares use cases; one use case per operation is the rich shape"]);
        DefectsWithoutADomain(_probeShapes, "Lookup", [typeof(LookupHandler)], isStored: false)
            .ShouldContain("Lookup: has no domain folder and no Services/, so nothing offers its operations");
    }

    [Fact]
    public void TheRule_IsSensitive_AndDetectsAFeatureReachingIntoItsOwnNamespaces()
    {
        string feature = FeaturesIn(ArchitectureAssemblies.Persistence, _persistenceFeatures)[0];
        string[] own = NamespacesOf(ArchitectureAssemblies.Persistence, $"{_persistenceFeatures}.{feature}")
            .ToArray();

        var subjects = Types.InAssembly(ArchitectureAssemblies.Persistence)
            .That()
            .ResideInNamespaceStartingWith($"{_persistenceFeatures}.{feature}.");

        RuleAssertions.RequireTypes(subjects, $"a type under '{_persistenceFeatures}.{feature}'");

        subjects
            .ShouldNot()
            .HaveDependencyOnAny(own)
            .GetResult()
            .ShouldDetectAViolation(
                $"The '{feature}' persistence types name their own records and configurations, so "
                + "forbidding those namespaces to them must fail. It did not, which means the "
                + "dependency matching is inert.");
    }

    private static IEnumerable<string> DefectsWithoutADomain(
        string featuresNamespace,
        string feature,
        IReadOnlyList<Type> types,
        bool isStored)
    {
        bool Holds(string segment) =>
            types.Any(type => type.Namespace!.Split('.').Contains(segment, StringComparer.Ordinal));

        if (!Holds("Services"))
        {
            yield return $"{feature}: has no domain folder and no Services/, so nothing offers its operations";
        }

        if (Holds("UseCases"))
        {
            yield return $"{feature}: has no domain folder and still declares use cases; one use case per operation is the rich shape";
        }

        if (isStored && !DeclaresAStoragePort(types))
        {
            yield return $"{feature}: has no domain folder and declares no Store or Queries port for its storage";
        }

        if (!isStored && !TakesTheQueriesOfAnotherFeature(featuresNamespace, feature, types))
        {
            yield return $"{feature}: has no domain folder, stores nothing and takes no Queries port of another feature";
        }
    }

    private static bool DeclaresAStoragePort(IEnumerable<Type> types) =>
        types.Any(type => type is { IsInterface: true, IsPublic: true }
            && (type.Name.EndsWith("Store", StringComparison.Ordinal)
                || type.Name.EndsWith("Queries", StringComparison.Ordinal))
            && IsSurface(type.Namespace!, _portsSegment));

    private static bool TakesTheQueriesOfAnotherFeature(
        string featuresNamespace,
        string feature,
        IEnumerable<Type> types) =>
        types
            .SelectMany(type => type.GetConstructors())
            .SelectMany(constructor => constructor.GetParameters())
            .Select(parameter => parameter.ParameterType)
            .Any(port => port.IsInterface
                && port.Name.EndsWith("Queries", StringComparison.Ordinal)
                && port.Namespace!.StartsWith(featuresNamespace + ".", StringComparison.Ordinal)
                && !port.Namespace.StartsWith($"{featuresNamespace}.{feature}.", StringComparison.Ordinal)
                && IsSurface(port.Namespace, _portsSegment));

    private static List<string> Violations(
        Assembly assembly,
        string featuresNamespace,
        List<string> features,
        Func<string, IEnumerable<string>> foreignInternals,
        int featuresAtLeast)
    {
        RuleAssertions.RequireTypes(assembly);

        features.Count.ShouldBeGreaterThanOrEqualTo(
            featuresAtLeast,
            $"Fewer than {featuresAtLeast} features were found under '{featuresNamespace}', so the rule "
            + "would pass over a population that is not the real one.");

        List<string> offenders = [];

        foreach (string subject in FeaturesIn(assembly, featuresNamespace))
        {
            var subjects = Types.InAssembly(assembly)
                .That()
                .ResideInNamespaceStartingWith($"{featuresNamespace}.{subject}.");

            RuleAssertions.RequireTypes(subjects, $"a type under '{featuresNamespace}.{subject}'");

            string[] forbidden = [.. features
                .Where(other => !string.Equals(other, subject, StringComparison.Ordinal))
                .SelectMany(foreignInternals)];

            forbidden.Length.ShouldBeGreaterThanOrEqualTo(
                featuresAtLeast - 1,
                $"Too few forbidden namespaces were computed for '{subject}', so its rule would check nothing.");

            var result = subjects
                .ShouldNot()
                .HaveDependencyOnAny(forbidden)
                .GetResult();

            offenders.AddRange((result.FailingTypeNames ?? [])
                .Select(type => $"{subject}: {type}"));
        }

        offenders.Sort(StringComparer.Ordinal);

        return offenders;
    }

    private static IEnumerable<string> ForeignInternals(string feature) =>
        NamespacesOf(ArchitectureAssemblies.Persistence, $"{_persistenceFeatures}.{feature}")
            .Concat(NamespacesOf(ArchitectureAssemblies.Application, $"{_applicationFeatures}.{feature}")
                .Where(ns => !IsSurface(ns, _portsSegment)))
            .Concat(NamespacesOf(ArchitectureAssemblies.Domain, $"{_domainFeatures}.{feature}")
                .Where(ns => !IsSurface(ns, _eventsSegment)));

    private static IEnumerable<string> ForeignAuthInternals(string feature) =>
        NamespacesOf(ArchitectureAssemblies.IdentityInfrastructure, $"{_authInfrastructureFeatures}.{feature}")
            .Concat(NamespacesOf(ArchitectureAssemblies.ApplicationAuth, $"{_authApplicationFeatures}.{feature}")
                .Where(ns => !IsSurface(ns, _portsSegment)));

    private static List<string> AuthFeatures() =>
        [.. FeaturesIn(ArchitectureAssemblies.ApplicationAuth, _authApplicationFeatures)
            .Union(FeaturesIn(ArchitectureAssemblies.IdentityInfrastructure, _authInfrastructureFeatures), StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)];

    private static bool IsSurface(string ns, string segment) =>
        ns.Split('.').Contains(segment, StringComparer.Ordinal);

    private static List<string> FeaturesIn(Assembly assembly, string featuresNamespace)
    {
        string prefix = featuresNamespace + ".";

        return [.. NamespacesOf(assembly, featuresNamespace)
            .Select(ns => ns[prefix.Length..].Split('.')[0])
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)];
    }

    private static IEnumerable<string> NamespacesOf(Assembly assembly, string root) =>
        assembly.GetTypes()
            .Select(type => type.Namespace)
            .OfType<string>()
            .Where(ns => ns.StartsWith(root + ".", StringComparison.Ordinal)
                || string.Equals(ns, root, StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal);

    private static string Because(string project) =>
        $"A type of one feature in the {project} project names a type of another feature that is not "
        + "that feature's public application port (Application/Features/<F>/Ports) or one of its "
        + "domain events (Domain/Features/<F>/Events). Features meet through those two surfaces and "
        + "nothing else — not through records, EF configurations, DbSets, DTOs, services or use "
        + "cases — so that any of them can be extracted without editing the others. Ask for what "
        + "is needed through a narrow port the owning feature declares.";
}
